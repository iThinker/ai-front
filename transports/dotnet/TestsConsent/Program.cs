using GameChat.Cli;

var json = "{\"health\":1,\"items\":[\"sword\"]}";
var guidance = "Help";
var controller = new ShowcaseController(new OfflineFixture(), () => new ContextSnapshot(json, guidance));
controller.Open(); controller.Preview();
var approved = controller.PreviewFingerprint!;
if (!controller.Approve()) throw new Exception("Initial approval failed");
controller.Close(); controller.Open();
json = "{\"items\":[\"pickaxe\"],\"health\":2}";
controller.Preview();
if (!controller.RestoreConsent(approved)) throw new Exception("Equivalent scope did not restore");
controller.Close(); controller.Open();
json = "{\"health\":2,\"items\":[\"pickaxe\"],\"mana\":3}";
controller.Preview();
if (controller.RestoreConsent(approved)) throw new Exception("Expanded scope restored");
json = "{\"health\":2,\"items\":[\"pickaxe\"]}"; guidance = "Changed";
controller.Preview();
if (controller.RestoreConsent(approved)) throw new Exception("Changed guidance restored");
Console.WriteLine("Consent fingerprint checks passed.");

var captures = 0;
var state = "{\"health\":1}";
var failCapture = false;
var session = new RecordingSession();
var automatic = new ShowcaseController(session, () => {
    captures++;
    if (failCapture) throw new Exception();
    return new ContextSnapshot(state, "Help");
}, automaticContext: true);
automatic.Open();
if (captures != 1 || session.Requests.Count != 0) throw new Exception("Open must capture without sending");
state = "{\"health\":2,\"mana\":3}";
if (!automatic.Send("first")) throw new Exception("Automatic send failed");
await session.Received.Task.WaitAsync(TimeSpan.FromSeconds(5));
if (session.Requests.Single().ContextJson != state) throw new Exception("Send did not use fresh context");
automatic.Close();
if (automatic.IsBusy || automatic.IsOpen || automatic.Send("closed")) throw new Exception("Close did not stop automatic chat");
automatic.Open();
state = "{\"health\":1,\"health\":2}";
if (automatic.Send("invalid") || session.Requests.Count != 1) throw new Exception("Invalid context was sent");
failCapture = true;
if (automatic.Send("failure") || session.Requests.Count != 1) throw new Exception("Failed capture used stale context");
automatic.Close();
Console.WriteLine("Automatic context lifecycle checks passed.");

sealed class RecordingSession : IChatSession
{
    public List<ChatRequest> Requests { get; } = new();
    public TaskCompletionSource Received { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task SendAsync(string id, ChatRequest request, Action<ChatEvent> onEvent, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        Received.TrySetResult();
        return Task.CompletedTask;
    }
    public void Cancel(string id) { }
}
