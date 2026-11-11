using System.Text.Json;
using AIFront.Core;

static class PortableConformanceChecks
{
    public static async Task RunAsync()
    {
        using var document = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "aifront-scenarios.json")));
        foreach (var scenario in document.RootElement.GetProperty("normalization").EnumerateArray())
        {
            var message = AssistantContentNormalizer.Normalize(scenario.GetProperty("input").GetString()!,
                scenario.GetProperty("userMessage").GetString()!, scenario.GetProperty("format").GetString()!);
            if (message is null || message.Text != scenario.GetProperty("expectedText").GetString() || message.PlainText != scenario.GetProperty("expectedPlainText").GetString())
                throw new Exception("Portable normalization scenario failed: " + scenario.GetProperty("id").GetString() + "; actual fallback: " + message?.PlainText);
        }
        foreach (var scenario in document.RootElement.GetProperty("context").EnumerateArray())
        {
            var context = new Context
            {
                Json = scenario.GetProperty("json").GetString()!,
                Guidance = scenario.TryGetProperty("guidanceRepeat", out var repeat) ? new string('x', repeat.GetInt32()) : scenario.GetProperty("guidance").GetString()!
            };
            var service = new Service();
            var provider = new ProviderDescriptor("fixture", "Fixture", "fixture", "", []);
            var vm = new AiFrontViewModel([provider], new Store(), context, service);
            await vm.OpenAsync();
            vm.SelectProvider(provider.Id);
            await vm.ConfirmSetupAsync("fixture");
            await vm.SendAsync("Validate fresh context");
            if ((service.Session.Calls == 1) != scenario.GetProperty("accepted").GetBoolean())
                throw new Exception("Portable context scenario failed: " + scenario.GetProperty("id").GetString());
            vm.Close();
        }
    }
}
