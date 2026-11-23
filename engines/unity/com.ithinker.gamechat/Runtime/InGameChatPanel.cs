using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace IThinker.GameChat
{
    /// <summary>Native AI-front presentation. Configure the runtime and context source before opening.</summary>
    public sealed class InGameChatPanel : MonoBehaviour
    {

        [SerializeField] private string applicationId = "";
        private readonly InGameChat chat = new InGameChat();
        private UIDocument document;
        private VisualElement shell, body;
        private ScrollView contentScroll;
        private string renderedScreen;
        private TextField composer;
        private string draft = "", path = "", modelQuery = "";
        private bool started;
        private bool rendering;

        public InGameChat Chat => chat;
        public void Configure(string hostId, Func<AiFrontContext> context, System.Collections.Generic.IReadOnlyList<AIFront.Core.ProviderDescriptor> providers = null, AIFront.Core.IProviderService service = null, string settingsPath = null, string applicationName = null)
        {
            applicationId = string.IsNullOrWhiteSpace(hostId) ? Application.identifier : hostId;
            chat.CaptureContext = context;
            chat.Configure(settingsPath ?? Path.Combine(Application.persistentDataPath, applicationId + "-aifront.json"), providers, service, applicationId, applicationName);
            started = true;
        }
        public void Open()
        {
            if (!started) Configure(applicationId, chat.CaptureContext);
            chat.Open();
        }
        private void Awake()
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("AIFrontTheme");
            document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = settings;
            chat.Changed += Render;
            document.rootVisualElement.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Escape && chat.IsOpen) { chat.Close(); e.StopPropagation(); }
            }, TrickleDown.TrickleDown);
            Render();
        }
        private void Update() { chat.Update(); }
        private void OnEnable()
        {
            if (document == null) return;
            document.enabled = true;
            Render();
        }
        private void OnDisable()
        {
            chat.Close();
            if (document != null) document.enabled = false;
        }
        private void OnDestroy()
        {
            chat.Dispose();
            if (document == null) return;
            Destroy(document.panelSettings);
            Destroy(document);
        }
        private static string Text(JToken token, string key, string fallback = "") => (string)(token as JObject)?[key] ?? fallback;
        private bool Flag(string key) => (bool?)chat.State[key] == true;
        private void Action(string command, string value = null, string field = "text") { chat.Command(command, value, field); }
        private void Render()
        {
            if (document == null || rendering) return;
            rendering = true;
            var root = document.rootVisualElement;
            bool focusComposer = composer != null && (root.focusController.focusedElement == composer || composer.Contains(root.focusController.focusedElement as VisualElement));
            int cursor = composer?.cursorIndex ?? 0;
            var previousScroll = contentScroll?.scrollOffset ?? Vector2.zero;
            root.Clear();
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1;
            root.style.alignItems = Align.FlexEnd;
            root.style.justifyContent = Justify.FlexEnd;
            root.style.paddingTop = 12; root.style.paddingBottom = 12; root.style.paddingLeft = 12; root.style.paddingRight = 12;
            if (!chat.IsOpen)
            {
                var opener = Button("AI-front", Open, "open");
                root.Add(opener);
                opener.Focus();
                rendering = false;
                return;
            }
            shell = new VisualElement { name = "aifront" };
            shell.style.width = new Length(100, LengthUnit.Percent); shell.style.maxWidth = 480;
            shell.style.height = new Length(100, LengthUnit.Percent); shell.style.maxHeight = 680;
            shell.style.backgroundColor = new Color(.09f, .11f, .15f);
            shell.style.color = Color.white;
            shell.style.paddingTop = 12; shell.style.paddingBottom = 12; shell.style.paddingLeft = 12; shell.style.paddingRight = 12;
            root.Add(shell);
            var header = Row(); header.Add(Label("AI-front", 20));
            var close = Button("Close", () => chat.Close(), "close"); close.style.marginLeft = StyleKeyword.Auto; header.Add(close); shell.Add(header);
            if (!chat.IsReady)
            {
                shell.Add(Label(chat.Error ?? "Starting AI-front…"));
                if (chat.Error != null) shell.Add(Button("Try again", Open));
                rendering = false; return;
            }
            var state = chat.State;
            string screen = Text(state, "screen");
            contentScroll = new ScrollView();
            body = contentScroll; body.style.flexGrow = 1; shell.Add(body);
            if (renderedScreen == screen) contentScroll.schedule.Execute(() => contentScroll.scrollOffset = previousScroll);
            renderedScreen = screen;
            if (screen == "providers") Providers();
            else if (screen == "setup") Setup();
            else if (screen == "settings") Settings();
            else if (screen == "chat") Conversation();
            else body.Add(Label("Opening your saved setup…"));
            string error = chat.Error ?? Text(state, "error");
            if (!string.IsNullOrWhiteSpace(error))
            {
                var recovery = new VisualElement { name = "error" }; recovery.style.marginTop = 10; recovery.style.flexShrink = 0;
                recovery.Add(Label(error));
                if (screen == "chat" && Flag("canRetry")) recovery.Add(Button("Retry", () => Action("retry"), "retry"));
                shell.Add(recovery);
            }
            if (screen == "chat") Composer();
            rendering = false;
            if (focusComposer && composer != null) { composer.Focus(); composer.SelectRange(Math.Min(cursor, composer.value.Length), Math.Min(cursor, composer.value.Length)); }
        }
        private void Providers()
        {
            body.Add(Label("Choose your provider", 18));
            body.Add(Label("Use your own account or subscription. Provider eligibility and limits still apply."));
            foreach (var provider in (JArray)chat.State["providers"])
            {
                string id = Text(provider, "id");
                body.Add(Button("●  " + Text(provider, "name"), () => { modelQuery = ""; Action("select", id, "providerId"); }, "provider-" + id));
            }
            if (chat.State["activeProvider"]?.Type == JTokenType.Object) body.Add(Button("Back to chat", () => Action("back")));
        }
        private void Setup()
        {
            var candidate = chat.State["candidate"];
            body.Add(Label(Text(candidate, "name", "Provider setup"), 18));
            body.Add(Label(Text(candidate, "instructions")));
            if (Flag("isChoosingModel")) { Models(); return; }
            if (Text(candidate, "setupKind") == "account")
            {
                bool checking = Flag("isCheckingSetup");
                int connected = 0;
                if (chat.State["accounts"] is JArray accounts)
                    foreach (var account in accounts)
                    {
                        connected++;
                        var id = Text(account, "id"); body.Add(Label(Text(account, "label").Replace(" · ", "\n")));
                        if ((bool?)account["connected"] == true) body.Add(Button("Open chat", () => Action("continue-account", id, "accountId"), enabled: !checking));
                        body.Add(Button("Reconnect", () => Action("sign-in", id, "accountId"), enabled: !checking));
                    }
                if (connected > 0) body.Add(Label("Use another account", 16));
                body.Add(Button(checking ? "Waiting for browser sign-in…" : "Continue with " + Text(candidate, "name"), () => Action("sign-in"), "sign-in", !checking));
                if (checking) body.Add(Button("Cancel sign-in", () => Action("cancel-sign-in"), "cancel-sign-in"));
            }
            else if (Text(chat.State, "candidatePathStatus") != "unavailable")
            {
                path = Text(chat.State, "candidatePath");
                var location = new TextField("Client executable") { value = path, name = "client-path" };
                StyleField(location);
                Action refreshCommands = null;
                var pathSource = Label(Text(chat.State, "candidatePathSource"));
                location.RegisterValueChangedCallback(e =>
                {
                    path = e.newValue;
                    pathSource.text = path == Text(chat.State, "candidatePath") ? Text(chat.State, "candidatePathSource") : "Custom client location (not checked)";
                    refreshCommands?.Invoke();
                });
                body.Add(location);
                body.Add(pathSource);
                body.Add(Button("Find installed client", () => Action("discover")));
                body.Add(Button(Flag("isCheckingSetup") ? "Checking setup…" : "Open chat", () => Action("confirm", path, "path"), "confirm", !Flag("isCheckingSetup")));
                var guide = candidate?["setup"] as JObject;
                var instructions = new Foldout { text = "Install or sign in", value = Text(chat.State, "candidatePathStatus") == "expected" };
                if (Text(guide, "terminalHelp").Length > 0) instructions.Add(Label(Text(guide, "terminalHelp")));
                if (guide?["steps"] is JArray steps)
                    foreach (var step in steps)
                    {
                        instructions.Add(Label(Text(step, "title"), 15)); instructions.Add(Label(Text(step, "text")));
                        if (Text(step, "command").Length > 0)
                        {
                            var command = Label(SetupCommand(guide, step));
                            refreshCommands += () => command.text = SetupCommand(guide, step);
                            instructions.Add(command);
                            instructions.Add(Button("Copy command", () => GUIUtility.systemCopyBuffer = SetupCommand(guide, step)));
                        }
                        var after = Text(step, "afterCommand"); if (after.Length > 0) instructions.Add(Label(after));
                    }
                if (Text(guide, "findPathCommand").Length > 0)
                {
                    instructions.Add(Label("Find the client location (optional)", 15));
                    instructions.Add(Label(Text(guide, "pathHelp")));
                    instructions.Add(Label(Text(guide, "findPathCommand")));
                    instructions.Add(Button("Copy location command", () => GUIUtility.systemCopyBuffer = Text(guide, "findPathCommand")));
                }
                instructions.style.color = Color.white;
                if (guide != null) body.Add(instructions);
            }
            Links(candidate);
            body.Add(Button("Back", () => Action("back"), "back"));
        }
        private void Models()
        {
            body.Add(Label("Choose a model", 18));
            var models = chat.State["models"] as JArray ?? new JArray();
            if (models.Count > 5)
            {
                var search = new TextField("Search models") { value = modelQuery, name = "model-search" };
                StyleField(search);
                search.RegisterValueChangedCallback(e =>
                {
                    modelQuery = e.newValue;
                    int position = search.cursorIndex;
                    Render();
                    var replacement = document.rootVisualElement.Q<TextField>("model-search");
                    replacement?.Focus(); replacement?.SelectRange(position, position);
                }); body.Add(search);
                if (modelQuery.Length > 0) body.Add(Button("Clear search", () => { modelQuery = ""; Render(); }));
            }
            int shown = 0;
            foreach (var model in models)
            {
                string id = Text(model, "id");
                if ((id + " " + Text(model, "displayName") + " " + Text(model, "publisher")).IndexOf(modelQuery, StringComparison.OrdinalIgnoreCase) < 0) continue;
                shown++;
                body.Add(Button(Text(model, "displayName", id), () => Action("choose-model", id, "modelId")));
                foreach (var key in new[] { "publisher", "description", "priceDescription" })
                    if (Text(model, key).Length > 0) body.Add(Label(Text(model, key)));
            }
            body.Add(Label(Flag("isCheckingSetup") && models.Count == 0 ? "Loading models…" : shown == 0 ? "No matching models." : shown + " models"));
            body.Add(Button("Reload models", () => Action("retry-models"), enabled: !Flag("isCheckingSetup")));
            body.Add(Button("Back", () => Action("back"), "back"));
        }
        private void Settings()
        {
            body.Add(Label("Settings", 18));
            body.Add(Label(Text(chat.State["activeProvider"], "name")));
            PlanUsage(chat.State["activeProvider"]);
            if (Text(chat.State, "activeModelId").Length > 0)
            {
                body.Add(Label("Model: " + Text(chat.State, "activeModelId")));
                body.Add(Button("Change model", () => Action("change-model")));
            }
            body.Add(Label("Account / client setup", 16));
            string account = Text(chat.State, "activeAccountLabel"); if (account.Length > 0) body.Add(Label(account.Replace(" · ", "\n")));
            body.Add(Button(Text(chat.State["activeProvider"], "setupKind") == "account" ? "Change account" : "Manage client", () => Action("configure-provider")));
            body.Add(Label("Provider", 16)); body.Add(Button("Choose provider", () => Action("providers")));
            Links(chat.State["activeProvider"]);
            body.Add(Button("Back", () => Action("back"), "back"));
            if (Text(chat.State["activeProvider"], "setupKind") == "account")
            {
                var disconnect = Button("Disconnect account", () => Action("disconnect")); disconnect.style.marginTop = 20; body.Add(disconnect);
            }
        }
        private void Conversation()
        {
            var provider = chat.State["activeProvider"];
            body.Add(Label(Text(provider, "name"), 18));
            PlanUsage(provider);
            string account = Text(chat.State, "activeAccountLabel"); if (account.Length > 0) body.Add(Label(account.Replace(" · ", "\n")));
            string model = Text(chat.State, "activeModelId"); if (model.Length > 0) body.Add(Button(model, () => Action("change-model")));
            body.Add(Button("Settings", () => Action("settings"), "settings"));
            string usage = Text(provider, "usageUrl");
            if (usage.Length > 0) body.Add(Button("Manage usage", () => Action("open-link", usage, "url"), "manage-usage"));
            if (chat.State["messages"] is JArray messages)
                foreach (var message in messages)
                {
                    body.Add(Label(Text(message, "role") == "user" ? "You" : "Assistant", 15));
                    body.Add(Label(Text(message, "plainText", Text(message, "text"))));
                }
            if (Flag("isWaiting")) body.Add(Label("Waiting for your provider…", 14));
        }
        private void Composer()
        {
            draft = Text(chat.State, "draft", draft);
            composer = new TextField { value = draft, multiline = true, name = "composer", maxLength = 8192 };
            StyleField(composer);
            composer.style.minHeight = 60; composer.style.maxHeight = 120; composer.style.marginTop = 10;
            composer.RegisterValueChangedCallback(e => { draft = e.newValue; Action("draft", draft); });
            composer.RegisterCallback<KeyDownEvent>(e =>
            {
                if (!e.shiftKey && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.character == '\n' || e.character == '\r'))
                {
                    if (e.keyCode != KeyCode.None && !Flag("isWaiting")) Send();
                    e.StopImmediatePropagation(); e.PreventDefault();
                }
            }, TrickleDown.TrickleDown);
            shell.Add(composer);
            shell.Add(Flag("isWaiting") ? Button("Stop", () => Action("stop"), "stop") : Button("Send", Send, "send"));
        }
        private void Send() { if (!string.IsNullOrWhiteSpace(draft)) Action("send", draft); }
        private void Links(JToken provider)
        {
            string usage = Text(provider, "usageUrl");
            if ((provider as JObject)?["links"] is JArray links)
                foreach (var link in links)
                {
                    string url = Text(link, "url");
                    if (url != usage) body.Add(Button(Text(link, "label"), () => Action("open-link", url, "url")));
                }
            if (usage.Length > 0) body.Add(Button("Manage usage", () => Action("open-link", usage, "url"), "manage-usage"));
        }
        private void PlanUsage(JToken provider)
        {
            if (Text(provider, "id") == "chatgpt") body.Add(Label("Using ChatGPT plan · Your allowance, credits and app limits apply."));
        }
        private static VisualElement Row() { var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row; row.style.alignItems = Align.Center; return row; }
        private static Label Label(string text, int size = 14)
        {
            var label = new Label(text); label.enableRichText = false; label.style.whiteSpace = WhiteSpace.Normal;
            label.style.fontSize = size; label.style.marginTop = 6; label.style.marginBottom = 6; label.style.flexShrink = 0;
            return label;
        }
        private string SetupCommand(JToken guide, JToken step)
        {
            var arguments = step["executableArguments"] as JArray;
            bool usePath = path != Text(chat.State, "candidatePath") || Text(chat.State, "candidatePathStatus") != "expected";
            return ExecutableCommand(Text(step, "command"), arguments?.Select(a => (string)a).ToArray(), path, Text(guide, "platform"), usePath);
        }
        internal static string ExecutableCommand(string template, string[] arguments, string executable, string platform, bool usePath)
        {
            if (!usePath || arguments == null) return template;
            executable = executable.Trim();
            if (executable.Length >= 2 && ((executable[0] == '\'' && executable[executable.Length - 1] == '\'') || (executable[0] == '"' && executable[executable.Length - 1] == '"')))
                executable = executable.Substring(1, executable.Length - 2);
            bool home = executable.StartsWith("~/", StringComparison.Ordinal) || executable.StartsWith("~\\", StringComparison.Ordinal);
            bool absolute = executable.StartsWith("/", StringComparison.Ordinal) || executable.StartsWith("\\\\", StringComparison.Ordinal) || (executable.Length > 2 && executable[1] == ':' && (executable[2] == '\\' || executable[2] == '/'));
            if (!absolute && !home) return template;
            bool windows = platform == "Windows PowerShell";
            Func<string, string> quote = value => "'" + value.Replace("'", windows ? "''" : "'\\''") + "'";
            string client = quote(executable);
            if (home)
                client = windows ? "($HOME + " + quote(executable.Substring(1)) + ")" : "\"$HOME\"" + quote(executable.Substring(1));
            return string.Join(" ", new[] { (windows ? "& " : "") + client }.Concat(arguments.Select(quote)));
        }
        private static void StyleField(TextField field)
        {
            field.style.color = new Color(.08f, .1f, .14f);
            field.style.flexDirection = FlexDirection.Column;
            field.labelElement.style.color = Color.white;
            field.labelElement.style.minWidth = 0;
            field.labelElement.style.marginBottom = 5;
            var input = field.Q<VisualElement>(className: "unity-base-field__input");
            if (input != null) input.style.width = new Length(100, LengthUnit.Percent);
            field.style.flexShrink = 0;
            field.style.minHeight = 36;
        }
        private static Button Button(string label, Action action, string name = null, bool enabled = true)
        {
            var button = new Button(action) { text = label, name = name };
            button.style.minHeight = 36; button.style.marginTop = 5; button.style.marginBottom = 5;
            button.style.whiteSpace = WhiteSpace.Normal; button.style.flexShrink = 0;
            button.style.backgroundColor = new Color(.18f, .25f, .35f);
            button.style.color = Color.white;
            button.SetEnabled(enabled); return button;
        }
    }
}
