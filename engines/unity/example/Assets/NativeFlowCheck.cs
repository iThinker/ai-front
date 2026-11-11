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
        stack.Push(Journey());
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
        File.WriteAllText(Path.Combine(output, "result.json"), "{\"passed\":true,\"flow\":\"native offline setup/context/chat/recovery/settings/models/close\"}");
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
        Click("close"); yield return null; Require(!panel.Chat.IsOpen, "Close failed");
        Click("open"); yield return Wait(() => ScreenName == "chat");
    }
    private string ScreenName => (string)panel.Chat.State["screen"];
    private bool Waiting => (bool?)panel.Chat.State["isWaiting"] == true;
    private void Click(string name) { var button = Root.Q<Button>(name); Require(button != null, "Missing button " + name); Submit(button); }
    private void ClickLabel(string label) { var button = Root.Query<Button>().ToList().FirstOrDefault(b => b.text == label); Require(button != null, "Missing button " + label); Submit(button); }
    private static void Submit(Button button) { using (var e = NavigationSubmitEvent.GetPooled()) { e.target = button; button.SendEvent(e); } }
    private static IEnumerator Wait(Func<bool> condition)
    {
        float until = Time.realtimeSinceStartup + 15;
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
