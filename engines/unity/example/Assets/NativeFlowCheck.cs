using System;
using System.Collections;
using System.IO;
using System.Linq;
using IThinker.GameChat;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class NativeFlowCheck : MonoBehaviour
{
    private string output;
    private InGameChatPanel panel;
    private VisualElement Root => panel.GetComponent<UIDocument>().rootVisualElement;
    private IEnumerator Start()
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "--aifront-qa");
        if (index < 0 || index + 1 >= args.Length) yield break;
        output = args[index + 1]; Directory.CreateDirectory(output);
        yield return null;
        panel = FindAnyObjectByType<InGameChatPanel>();
        var stack = new System.Collections.Generic.Stack<IEnumerator>();
        stack.Push(args.Contains("--aifront-consent-query") ? ReconsentQueryJourney() : args.Contains("--aifront-direct-fixture") ? DirectJourney() : args.Contains("--aifront-unavailable") ? UnavailableJourney() : args.Contains("--aifront-cli-fixture") || args.Contains("--aifront-live") ? ClientJourney(args) : Journey());
        while (stack.Count > 0)
        {
            object current;
            try
            {
                var journey = stack.Peek();
                if (!journey.MoveNext()) { stack.Pop(); continue; }
                current = journey.Current;
                if (current is IEnumerator nested) { stack.Push(nested); continue; }
            }
            catch (Exception error) { File.WriteAllText(Path.Combine(output, "result.json"), "{\"passed\":false,\"error\":\"" + error.Message.Replace("\"", "'") + "\"}"); Application.Quit(1); yield break; }
            yield return current;
        }
        string flow = args.Contains("--aifront-consent-query") ? "direct-chatgpt-reconsent-query" : args.Contains("--aifront-direct-fixture") ? "direct-chatgpt-offline-native" : args.Contains("--aifront-live") ? "live-codex-single-send" : args.Contains("--aifront-cli-fixture") ? "native-cli-fixture-send-stop-disable" : args.Contains("--aifront-unavailable") ? "unavailable-target" : "offline-screen-flow";
        File.WriteAllText(Path.Combine(output, "result.json"), "{\"passed\":true,\"flow\":\"" + flow + "\"}");
        Application.Quit();
    }
    private IEnumerator ReconsentQueryJourney()
    {
        var fixture = FindAnyObjectByType<Demo>().Direct;
        Require(fixture != null, "Reconsent query needs the isolated direct fixture");
        var service = fixture.CreateService();
        foreach (bool granted in new[] { false, true })
        {
            var vault = Newtonsoft.Json.Linq.JObject.Parse(fixture.Credentials.Value);
            vault["Profiles"][0]["IdToken"] = "synthetic-identity-hint";
            vault["Profiles"][0]["Scope"] = granted ? "openid chatgpt.tokens.use.direct" : "openid profile email";
            fixture.Credentials.Value = vault.ToString(Newtonsoft.Json.Formatting.None);
            var starting = service.BeginSignInAsync("chatgpt", DirectChatGptFixture.AccountId);
            yield return Wait(() => starting.IsCompleted);
            if (starting.IsFaulted) throw starting.Exception;
            var attempt = starting.Result;
            bool consent = new Uri(attempt.AuthorizationUrl).Query.TrimStart('?').Split('&').Contains("prompt=consent");
            attempt.Cancel();
            yield return Wait(() => attempt.Completion.IsCompleted);
            Require(consent == !granted, "Reconnect did not distinguish declined consent from a granted account");
        }
        Require(fixture.Inferences == 0 && fixture.TokenExchanges == 0, "OAuth query validation contacted the provider");
        File.WriteAllText(Path.Combine(output, "consent-query.json"), "{\"declinedReconnectRequestsConsent\":true,\"grantedReconnectUnchanged\":true,\"inferences\":0,\"tokenExchanges\":0,\"browserLaunches\":0}");
    }
    private IEnumerator Journey()
    {
        Click("open");
        yield return Wait(() => ScreenName == "providers");
        yield return Capture("providers-desktop");
        Click("provider-fixture"); yield return null; Click("confirm");
        yield return Wait(() => ScreenName == "chat");
        Root.Q<TextField>("composer").value = "Where is the lighthouse?"; Click("send");
        yield return Wait(() => !Waiting && panel.Chat.State["messages"].Count() >= 2);
        yield return Capture("chat-desktop");
        Root.Q<TextField>("composer").value = "preserved draft";
        Click("settings"); yield return null;
        yield return Capture("settings-desktop");
        Click("back"); yield return null;
        Require(Root.Q<TextField>("composer").value == "preserved draft", "Draft lost through Settings");
        Root.Q<TextField>("composer").value = "error"; Click("send");
        yield return Wait(() => !Waiting && Root.Q<Button>("retry") != null);
        yield return Capture("error-desktop");
        Click("retry"); yield return Wait(() => Waiting);
        yield return Wait(() => !Waiting && Root.Q<Button>("retry") != null);
        Screen.SetResolution(320, 720, false); yield return new WaitForSeconds(.4f);
        yield return Capture("error-narrow");
        Click("settings"); yield return null;
        Require(Root.Q<VisualElement>("error") == null, "Chat error leaked into Settings");
        yield return Capture("settings-narrow");
        Click("back"); yield return null;
        Root.Q<TextField>("composer").value = "slow"; Click("send");
        yield return Wait(() => Waiting); Click("stop"); yield return Wait(() => !Waiting);
        Click("settings"); yield return null; ClickLabel("Choose provider"); yield return null;
        Click("provider-fixture-account"); yield return null;
        yield return Capture("account-narrow");
        ClickLabel("Open chat"); yield return Wait(() => (bool?)panel.Chat.State["isChoosingModel"] == true);
        Root.Q<TextField>("model-search").value = "model 7"; yield return null;
        yield return Capture("model-search-narrow");
        ClickLabel("Demo model 7"); yield return Wait(() => ScreenName == "chat");
        Require(Root.Query<Button>().ToList().Count(b => b.text == "demo-7") == 1, "Current model control is missing or duplicated");
        yield return Capture("selected-model-narrow");
        Click("close"); yield return null; Require(!panel.Chat.IsOpen, "Close failed");
        Click("open"); yield return Wait(() => ScreenName == "chat");
    }
    private IEnumerator DirectJourney()
    {
        var demo = FindAnyObjectByType<Demo>();
        var fixture = demo.Direct;
        Click("open"); yield return Wait(() => ScreenName == "providers");
        Click("provider-chatgpt"); yield return Wait(() => Root.Query<Button>().ToList().Any(b => b.text == "Open chat"));
        Require(Root.Q<Button>("sign-in").text == "Continue with ChatGPT", "ChatGPT sign-in label missing");
        yield return Capture("direct-account-desktop");
        ClickLabel("Open chat"); yield return Wait(() => ScreenName == "chat");
        Require(fixture.Inferences == 0 && fixture.TokenExchanges == 1, "Saved account reuse failed refresh or sent inference");
        demo.AdvanceCheckpoint();
        Root.Q<TextField>("composer").value = "native success";
        using (var enter = KeyDownEvent.GetPooled('\n', KeyCode.Return, EventModifiers.None))
        {
            enter.target = Root.Q<TextField>("composer").Q<TextElement>();
            Root.Q<TextField>("composer").SendEvent(enter);
        }
        using (var character = KeyDownEvent.GetPooled('\n', KeyCode.None, EventModifiers.None))
        {
            character.target = Root.Q<TextField>("composer").Q<TextElement>();
            Root.Q<TextField>("composer").SendEvent(character);
        }
        yield return Wait(() => !Waiting && panel.Chat.State["messages"].Count() >= 2);
        Require(Root.Q<TextField>("composer").value.Length == 0, "Enter left a newline or stale draft");
        Require(fixture.Inferences == 1 && fixture.Instructions.Contains("\"checkpoint\":2"), "Fresh context or exact inference count failed");
        Require((string)panel.Chat.State["messages"].Last["plainText"] == "Direct native reply", "Direct normalization failed");
        Require(!panel.Chat.State.ToString().Contains("synthetic-access"), "Credential leaked into state");
        yield return Capture("direct-chat-desktop");
        Root.Q<TextField>("composer").value = "preserved direct draft";
        Click("settings"); yield return null;
        Require(Root.Query<Label>().ToList().Any(l => l.text.StartsWith("Using ChatGPT plan")), "Plan usage missing");
        Require(Root.Query<Button>().ToList().Count(b => b.text == "Manage usage") == 1, "Usage control duplicated");
        yield return Capture("direct-settings-desktop");
        Click("back"); yield return null;
        Require(Root.Q<TextField>("composer").value == "preserved direct draft", "Direct draft lost");
        Root.Q<TextField>("composer").value = "interrupted"; Click("send");
        yield return Wait(() => !Waiting && Root.Q<Button>("retry") != null);
        Require(fixture.Inferences == 2, "Interrupted stream retried automatically");
        Root.Q<TextField>("composer").value = "limit"; Click("send");
        yield return Wait(() => !Waiting && fixture.Inferences == 3);
        Require(!panel.Chat.State.ToString().Contains("private diagnostic"), "Raw error leaked");
        Require((string)panel.Chat.State["error"] != "Provider request failed. Check setup or retry.", "Typed usage error was lost");
        yield return Capture("direct-limit-desktop");
        Screen.SetResolution(320, 720, false); yield return new WaitForSeconds(.4f);
        yield return Capture("direct-limit-narrow");
        Click("settings"); yield return null;
        Require(Root.Q<VisualElement>("error") == null, "Chat error leaked into Settings");
        yield return Capture("direct-settings-narrow");
        ClickLabel("Change account"); yield return null;
        yield return Capture("direct-account-narrow");
        ClickLabel("Open chat"); yield return Wait(() => ScreenName == "chat");
        Require(fixture.Inferences == 3, "Account reuse sent inference");
        Root.Q<TextField>("composer").value = "slow"; Click("send");
        yield return Wait(() => fixture.Inferences == 4); Click("stop"); yield return Wait(() => !Waiting && fixture.Cancelled == 1);
        Root.Q<TextField>("composer").value = "slow close"; Click("send");
        yield return Wait(() => fixture.Inferences == 5); Click("close"); yield return Wait(() => fixture.Cancelled == 2);
        Click("open"); yield return Wait(() => ScreenName == "chat");
        Require(fixture.Inferences == 5, "Reopening sent inference");
        Click("settings"); yield return null; ClickLabel("Change account"); yield return null;
        panel.Chat.OpenBrowser = authorization => Application.OpenURL(fixture.Callback(authorization));
        ClickLabel("Reconnect"); yield return Wait(() => ScreenName == "chat");
        Require(fixture.Inferences == 5 && fixture.TokenExchanges == 2, "Native browser sign-in failed token exchange or sent inference");
        Root.Q<TextField>("composer").value = "preserved after disconnect";
        Click("settings"); yield return null; ClickLabel("Disconnect account");
        yield return Wait(() => ScreenName == "providers");
        Require((string)panel.Chat.State["draft"] == "preserved after disconnect", "Disconnect lost the draft");
        Require((string)panel.Chat.State["error"] != null, "Unconfirmed revocation warning missing");
        Click("provider-chatgpt"); yield return Wait(() => Root.Q<Button>("sign-in") != null);
        Require(!Root.Query<Button>().ToList().Any(b => b.text == "Open chat"), "Disconnected account still offered chat");
        Require(fixture.Inferences == 5 && !fixture.Credentials.Value.Contains("synthetic-access"), "Disconnect retained tokens or sent inference");
        yield return Capture("direct-disconnected-narrow");
        var store = new AIFront.Providers.ChatGpt.NativeCredentialStore("synthetic-unity-qa-" + Guid.NewGuid().ToString("N"));
        var storage = CheckProtectedStorage(store);
        yield return Wait(() => storage.IsCompleted);
        if (storage.IsFaulted) throw storage.Exception;
        File.WriteAllText(Path.Combine(output, "direct-counts.json"), "{\"inferences\":" + fixture.Inferences + ",\"cancelled\":" + fixture.Cancelled + ",\"protectedStorage\":true}");
    }
    private static async System.Threading.Tasks.Task CheckProtectedStorage(AIFront.Providers.ChatGpt.NativeCredentialStore store)
    {
        var lease = await store.AcquireAsync();
        try
        {
            await store.WriteAsync("synthetic isolated credential");
            Require(await store.ReadAsync() == "synthetic isolated credential", "Protected store round trip failed");
            await store.WriteAsync("synthetic replacement");
            Require(await store.ReadAsync() == "synthetic replacement", "Protected store replacement failed");
        }
        finally { try { await store.DeleteAsync(); } finally { await lease.DisposeAsync(); } }
    }
    private IEnumerator UnavailableJourney()
    {
        Click("open"); yield return Wait(() => ScreenName == "providers");
        Click("provider-codex"); yield return null;
        Require(Root.Q<TextField>("client-path") == null && Root.Q<Button>("confirm") == null, "Unavailable target offered executable setup");
        Require(Root.Query<Label>().ToList().Any(l => l.text.Contains("supported desktop")), "Unavailable target needs an actionable explanation");
        yield return Capture("unavailable-desktop");
        UnityEngine.Screen.SetResolution(320, 720, false); yield return new WaitForSeconds(.4f);
        yield return Capture("unavailable-narrow");
    }
    private IEnumerator ClientJourney(string[] args)
    {
        Click("open"); yield return Wait(() => ScreenName == "providers");
        Click("provider-codex"); yield return null;
        int fixtureIndex = Array.IndexOf(args, "--aifront-cli-fixture");
        int clientIndex = Array.IndexOf(args, "--aifront-client-path");
        if (fixtureIndex >= 0) Root.Q<TextField>("client-path").value = args[fixtureIndex + 1];
        else if (clientIndex >= 0) Root.Q<TextField>("client-path").value = args[clientIndex + 1];
        yield return Capture("native-client-setup");
        var guide = Root.Q<Foldout>();
        if (guide != null && fixtureIndex >= 0)
        {
            guide.value = true;
            var signIn = Root.Query<Label>().ToList().FirstOrDefault(label => label.text.EndsWith("'login'", StringComparison.Ordinal));
            Require(signIn != null, "Custom client login command was not rendered");
            Root.Q<ScrollView>().ScrollTo(signIn); yield return null;
            yield return Capture("native-client-guide");
            guide.value = false;
        }
        Click("confirm"); yield return Wait(() => ScreenName == "chat");
        if (fixtureIndex < 0) FindAnyObjectByType<Demo>().AdvanceCheckpoint();
        Root.Q<TextField>("composer").value = fixtureIndex >= 0 ? "offline native process check" : "Using supplied host context, reply only with current area and checkpoint.";
        Click("send"); yield return Wait(() => !Waiting && panel.Chat.State["messages"].Count() >= 2);
        Require(panel.Chat.State["error"]?.Type != Newtonsoft.Json.Linq.JTokenType.String, "Client request failed");
        yield return Capture("native-client-chat");
        if (fixtureIndex < 0)
        {
            string answer = (string)panel.Chat.State["messages"].Last["plainText"];
            File.WriteAllText(Path.Combine(output, "synthetic-reply.txt"), answer);
            Require(answer.IndexOf("Harbor", StringComparison.OrdinalIgnoreCase) >= 0 && answer.Contains("2"), "Fresh synthetic checkpoint was not returned");
        }
        if (fixtureIndex >= 0)
        {
            Root.Q<TextField>("composer").value = "slow offline process check"; Click("send");
            yield return Wait(() => Waiting); yield return new WaitForSeconds(.4f);
            Click("stop"); yield return Wait(() => !Waiting);
            Root.Q<TextField>("composer").value = "slow scene-close process check"; Click("send");
            yield return Wait(() => Waiting); yield return new WaitForSeconds(.3f);
            panel.enabled = false; yield return null;
            panel.enabled = true; yield return null;
            Require(!panel.Chat.IsOpen, "Scene disable failed to close AI-front");
        }
    }
    private string ScreenName => (string)panel.Chat.State["screen"];
    private bool Waiting => (bool?)panel.Chat.State["isWaiting"] == true;
    private void Click(string name) { var button = Root.Q<Button>(name); Require(button != null, "Missing button " + name); Submit(button); }
    private void ClickLabel(string label) { var button = Root.Query<Button>().ToList().FirstOrDefault(b => b.text == label); Require(button != null, "Missing button " + label); Submit(button); }
    private static void Submit(Button button) { using (var e = NavigationSubmitEvent.GetPooled()) { e.target = button; button.SendEvent(e); } }
    private static IEnumerator Wait(Func<bool> condition)
    {
        float until = Time.realtimeSinceStartup + 120;
        while (!condition() && Time.realtimeSinceStartup < until) yield return null;
        Require(condition(), "Native journey timed out");
    }
    private IEnumerator Capture(string name)
    {
        yield return new WaitForEndOfFrame();
        foreach (var button in Root.Query<Button>().ToList())
            if (button.worldBound.width > 0) Require(button.worldBound.xMin >= 0 && button.worldBound.xMax <= Screen.width + 1, "Control exceeds viewport: " + button.text);
        ScreenCapture.CaptureScreenshot(Path.Combine(output, name + ".png"));
        yield return null;
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
