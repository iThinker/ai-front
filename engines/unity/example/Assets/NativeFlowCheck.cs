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
        stack.Push(args.Contains("--aifront-unavailable") ? UnavailableJourney() : args.Contains("--aifront-cli-fixture") || args.Contains("--aifront-live") ? ClientJourney(args) : Journey());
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
        string flow = args.Contains("--aifront-live") ? "live-codex-single-send" : args.Contains("--aifront-cli-fixture") ? "native-cli-fixture-send-stop-disable" : args.Contains("--aifront-unavailable") ? "unavailable-target" : "offline-screen-flow";
        File.WriteAllText(Path.Combine(output, "result.json"), "{\"passed\":true,\"flow\":\"" + flow + "\"}");
        Application.Quit();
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
