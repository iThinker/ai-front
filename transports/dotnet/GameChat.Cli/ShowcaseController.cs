using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace GameChat.Cli;

public sealed record ContextSnapshot(string Json, string Guidance = "");

/// <summary>Engine-neutral chat and consent lifecycle. Call its methods on the game thread.</summary>
public sealed class ShowcaseController
{
    readonly Func<ContextSnapshot> capture;
    readonly bool automaticContext;
    readonly object gate = new();
    readonly Queue<ChatEvent> pending = new();
    readonly Queue<ChatTurn> history = new();
    readonly StringBuilder reply = new();
    string? currentMessage;
    IChatSession session;
    ContextSnapshot? preview;
    string? approvedScope, approvedGuidance, activeId;
    CancellationTokenSource? deadline;
    int queuedBytes, responseBytes;
    bool terminalQueued;
    long nextId;

    public ShowcaseController(IChatSession session, Func<ContextSnapshot> capture, bool automaticContext = false)
    { this.session = session; this.capture = capture; this.automaticContext = automaticContext; }

    public bool IsOpen { get; private set; }
    public bool HasConsent { get; private set; }
    public bool IsBusy { get { lock (gate) return activeId != null; } }
    public string Transcript { get; private set; } = "";
    public long ContextRevision { get; private set; }
    public string LastError { get; private set; } = "";

    public void Open() { IsOpen = true; LastError = ""; if (automaticContext) { try { Preview(); } catch (InvalidOperationException) { } } }
    public void Close() { Stop(); IsOpen = false; Revoke(); Transcript = ""; history.Clear(); }
    public void Switch(IChatSession next) { Close(); session = next ?? throw new ArgumentNullException(nameof(next)); }
    public void Clear() { Stop(); Transcript = ""; LastError = ""; history.Clear(); }
    public void Revoke() { Stop(); HasConsent = false; preview = null; approvedScope = null; approvedGuidance = null; }

    public ContextSnapshot Preview()
    {
        if (!IsOpen) throw new InvalidOperationException("Chat is closed.");
        try
        {
            var snapshot = capture();
            var scope = Scope(snapshot);
            if (HasConsent && (scope != approvedScope || snapshot.Guidance != approvedGuidance)) Revoke();
            preview = snapshot;
            ContextRevision++;
            LastError = "";
            return snapshot;
        }
        catch { Revoke(); LastError = "Context could not be captured or is invalid."; throw new InvalidOperationException(LastError); }
    }

    /// <summary>Returns a fingerprint of the currently previewed field shapes and guidance, or null when no preview exists.</summary>
    public string? PreviewFingerprint => preview == null ? null : Fingerprint(preview);

    /// <summary>Restores previously granted consent only when the current preview matches its approved fingerprint.</summary>
    public bool RestoreConsent(string? approvedFingerprint)
    {
        if (!IsOpen || preview == null || approvedFingerprint == null || Fingerprint(preview) != approvedFingerprint) return false;
        return Approve();
    }

    static string Fingerprint(ContextSnapshot snapshot)
    {
        var scope = Scope(snapshot);
        var guidance = snapshot.Guidance ?? "";
        using var sha = SHA256.Create();
        return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(scope.Length + ":" + scope + guidance))).Replace("-", "");
    }

    public bool Approve()
    {
        if (!IsOpen || preview == null) return false;
        approvedScope = Scope(preview);
        approvedGuidance = preview.Guidance;
        HasConsent = true;
        return true;
    }

    public bool Send(string message)
    {
        if (!IsOpen || IsBusy || string.IsNullOrWhiteSpace(message) || Encoding.UTF8.GetByteCount(message) > 16384) return false;
        ContextSnapshot? snapshot = null;
        if (automaticContext || HasConsent)
        {
            try { snapshot = Preview(); }
            catch { return false; }
            if (!automaticContext && !HasConsent) { LastError = "Context scope or guidance changed; review it again."; return false; }
        }
        if (Encoding.UTF8.GetByteCount(Transcript) + Encoding.UTF8.GetByteCount(message) + 1 > 262144)
        { LastError = "Chat history limit reached."; return false; }
        Transcript += message + "\n";
        currentMessage = message; reply.Clear();
        var id = (++nextId).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var tokenSource = new CancellationTokenSource();
        lock (gate) { activeId = id; deadline = tokenSource; responseBytes = 0; terminalQueued = false; }
        tokenSource.CancelAfter(TimeSpan.FromSeconds(120));
        tokenSource.Token.Register(() => Enqueue(new ChatEvent(id, "error", "Request timed out.")));
        var request = new ChatRequest(message, ContextRevision, snapshot?.Json, snapshot?.Guidance, history.ToArray());
        var selectedSession = session;
        var token = tokenSource.Token;
        _ = Task.Run(() => RunAsync(selectedSession, id, request, token));
        return true;
    }

    async Task RunAsync(IChatSession selectedSession, string id, ChatRequest request, CancellationToken token)
    {
        try { token.ThrowIfCancellationRequested(); await selectedSession.SendAsync(id, request, Enqueue, token).ConfigureAwait(false); }
        catch { Enqueue(new ChatEvent(id, "error", "Request failed.")); }
    }

    void Enqueue(ChatEvent e)
    {
        IChatSession? cancelSession = null;
        lock (gate)
        {
            if (e.RequestId != activeId || terminalQueued) return;
            if (e.Kind is not ("delta" or "completed" or "error" or "cancelled")) return;
            var bytes = e.Text == null ? int.MaxValue : Encoding.UTF8.GetByteCount(e.Text);
            if (bytes > 65536 || queuedBytes + (long)bytes > 262144 || pending.Count >= 1024 ||
                ((e.Kind == "delta" || e.Kind == "completed") && responseBytes + (long)bytes > 65536))
            {
                pending.Clear(); queuedBytes = 0; terminalQueued = true; cancelSession = session;
                pending.Enqueue(new ChatEvent(e.RequestId, "error", "Response limit exceeded."));
            }
            else
            {
                if (e.Kind is "delta" or "completed") responseBytes += bytes;
                queuedBytes += bytes;
                pending.Enqueue(e);
                if (e.Kind != "delta") terminalQueued = true;
            }
        }
        cancelSession?.Cancel(e.RequestId);
    }

    public void Drain(Action<ChatEvent> deliver)
    {
        while (true)
        {
            ChatEvent e;
            lock (gate)
            {
                if (pending.Count == 0) return;
                e = pending.Dequeue(); queuedBytes -= Encoding.UTF8.GetByteCount(e.Text ?? "");
                if (e.RequestId != activeId) continue;
                if (e.Kind != "delta") { activeId = null; deadline?.Dispose(); deadline = null; }
            }
            if (e.Kind is "delta" or "completed")
            {
                if (Encoding.UTF8.GetByteCount(Transcript) + Encoding.UTF8.GetByteCount(e.Text ?? "") > 262144)
                { Stop(); LastError = "Chat history limit reached."; deliver(new(e.RequestId, "error", LastError)); return; }
                Transcript += e.Text;
                reply.Append(e.Text);
            }
            if (e.Kind == "completed" && currentMessage != null)
            {
                var turn = new ChatTurn(currentMessage, reply.ToString());
                history.Enqueue(turn);
                while (history.Count > 20 || CliProcess.HistorySize(history) > 65536) history.Dequeue();
            }
            if (e.Kind != "delta") { currentMessage = null; reply.Clear(); }
            if (e.Kind == "error") LastError = e.Text ?? "";
            deliver(e);
        }
    }

    public void Stop()
    {
        string? id; CancellationTokenSource? source;
        lock (gate) { id = activeId; activeId = null; source = deadline; deadline = null; pending.Clear(); queuedBytes = 0; }
        currentMessage = null; reply.Clear();
        if (source != null) { source.Cancel(); source.Dispose(); }
        if (id != null) session.Cancel(id);
    }

    internal static string Scope(ContextSnapshot snapshot)
    {
        if (snapshot == null || snapshot.Json == null || Encoding.UTF8.GetByteCount(snapshot.Json) + Encoding.UTF8.GetByteCount(snapshot.Guidance ?? "") > 16384) throw new ArgumentException();
        using var doc = JsonDocument.Parse(snapshot.Json, new JsonDocumentOptions { MaxDepth = 8 });
        if (doc.RootElement.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array)) throw new ArgumentException();
        return Shape(doc.RootElement);
    }
    static string Shape(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                var properties = new SortedDictionary<string, string>(StringComparer.Ordinal);
                foreach (var p in element.EnumerateObject()) if (!properties.TryAdd(p.Name, Shape(p.Value))) throw new ArgumentException();
                return "{" + string.Join(",", properties.Select(p => JsonSerializer.Serialize(p.Key) + ":" + p.Value)) + "}";
            case JsonValueKind.Array:
                return "[" + string.Join(",", element.EnumerateArray().Select(Shape).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal)) + "]";
            case JsonValueKind.String: return "text";
            case JsonValueKind.Number: return "number";
            case JsonValueKind.True: case JsonValueKind.False: return "boolean";
            default: return "null";
        }
    }
}
