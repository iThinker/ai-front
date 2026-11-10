using AIFront.Core;

static class ContentChecks
{
    public static async Task RunAsync()
    {
        static void Check(bool value, string message) { if (!value) throw new Exception(message); }
        static ChatMessage Normalize(string text, string request = "What app am I using?", string format = "markdown") =>
            AssistantContentNormalizer.Normalize(text, request, format)!;
        const string wrapper = "{\"response\":\"You’re using the AI-front test app.\"}";
        Check(Normalize(wrapper).Text == "You’re using the AI-front test app.", "observed conversational wrapper extraction");
        foreach (var data in new[] { wrapper, "{\"response\":\"value\",\"count\":2}", "[\"first\",\"second\"]", "{\"arbitrary\":\"keep me\"}", "{\"response\":\"a\",\"response\":\"b\"}" })
        {
            Check(Normalize(data, format: "json").Text == data, "explicit JSON content preservation");
            Check(Normalize(data, format: "plain_text").PlainText == data, "plain content preservation");
        }
        Check(Normalize(wrapper, "Return JSON with a response field").Text == wrapper, "explicit user JSON hint preservation");
        foreach (var data in new[] { "{\"response\":\"value\",\"count\":2}", "[\"first\",\"second\"]", "{\"response\":[\"data\"]}", "{\"response\":\"a\",\"response\":\"b\"}" })
            Check(Normalize(data).Text == data, "arbitrary JSON is not a conversational envelope");
        Check(Normalize("{\"arbitrary\":\"keep me\"}").Format == "plain_text", "unrecognized data is literal");
        Check(AssistantContentNormalizer.Normalize("{\"response\":\"partial", "hello", completed: false) == null, "incomplete envelope buffered");
        Check(AssistantContentNormalizer.Normalize(wrapper, "hello", completed: false) == null, "structured response waits for terminal before classification");
        const string incomplete = "{\"response\":\"partial";
        Check(Normalize(incomplete).PlainText == incomplete, "completed incomplete data is preserved");
        const string code = "{\"response\":\"literal <tag> *_value_*\"}";
        var fenced = Normalize("```json\n" + code + "\n```");
        Check(fenced.Format == "markdown" && fenced.PlainText == code, "fenced JSON code content intact");
        const string html = "<script>alert('x')</script><img src=\"https://example.com/track\" onerror=\"alert(1)\">";
        Check(Normalize(html).PlainText == html, "HTML remains literal text");
        var markdown = Normalize("# Heading\n\n**bold** and `a * b`\n\n3. third\n4. fourth\n\n[guide](https://example.com/guide) ![diagram](https://example.com/track)\n\n| A | B |\n| - | - |\n| one | two |\n\n$x_{n+1} = x_n * 2$");
        Check(markdown.PlainText.Contains("Heading\n") && markdown.PlainText.Contains("bold and a * b") && markdown.PlainText.Contains("3. third") && markdown.PlainText.Contains("4. fourth"), "Markdown readable without syntax");
        Check(markdown.PlainText.Contains("guide (https://example.com/guide)") && markdown.PlainText.Contains("diagram") && !markdown.PlainText.Contains("https://example.com/track"), "plain links retain destination and images use alt only");
        Check(markdown.PlainText.Contains("A | B") && markdown.PlainText.Contains("one | two") && markdown.PlainText.Contains("x_{n+1} = x_n * 2"), "table boundaries and math retained");
        try { Normalize(new string('x', AssistantContentNormalizer.MaximumBytes + 1)); throw new Exception("oversize accepted"); }
        catch (ArgumentException) { }

        var provider = new ProviderDescriptor("demo", "Demo", "demo", "", []);
        var service = new Service();
        var vm = new AiFrontViewModel([provider], new Store(), new Context(), service);
        await vm.OpenAsync();
        vm.SelectProvider("demo");
        await vm.ConfirmSetupAsync("path");
        service.Session.Slow = true;
        service.Session.Finish = new();
        var pending = vm.SendAsync("What app am I using?");
        var callback = service.Session.Callback!;
        var id = service.Session.Id!;
        callback(new(id, "delta", "{\"response\":\"You’re using "));
        Check(vm.State.IsWaiting && vm.State.Messages.Count == 1, "stream does not expose envelope prefix");
        callback(new(id, "completed", "the AI-front test app.\"}"));
        Check(vm.State.Messages[^1].PlainText == "You’re using the AI-front test app." && !vm.State.IsWaiting, "stream completes normalized");
        callback(new(id, "completed", "stale"));
        service.Session.Finish.SetResult();
        await pending;
        service.Session.Slow = false;
        await vm.SendAsync("next");
        Check(service.Session.Last!.History.Single().Assistant == "You’re using the AI-front test app.", "history uses normalized answer exactly once");
        service.Session.Slow = true;
        service.Session.Finish = new();
        pending = vm.SendAsync("structured request", "json");
        callback = service.Session.Callback!;
        id = service.Session.Id!;
        callback(new(id, "completed", wrapper));
        Check(vm.State.Messages[^1].Text == wrapper && vm.State.Messages[^1].Format == "plain_text", "host structured output policy survives stream boundary");
        service.Session.Finish.SetResult();
        await pending;
        service.Session.Finish = new();
        pending = vm.SendAsync("oversized");
        callback = service.Session.Callback!;
        id = service.Session.Id!;
        callback(new(id, "delta", "{\"response\":\"" + new string('x', AssistantContentNormalizer.MaximumBytes)));
        Check(vm.State.CanRetry && !vm.State.IsWaiting && service.Session.Cancels == 1, "hidden structured stream still enforces bounds and cancellation");
        callback(new(id, "completed", "late"));
        service.Session.Finish.SetResult();
        await pending;
        service.Session.Slow = false;
        await vm.SendAsync("after oversized");
        Check(service.Session.Last!.History.All(turn => turn.User != "oversized") && vm.State.Messages[^1].Text == "answer", "failed stream excluded and normalization state reset");
        vm.Close();
    }
}
