using System.Text;
using System.Text.Json;

namespace AIFront.Core;

public sealed class AiFrontViewModel
{
    const int ContextLimit = 16 * 1024, ResponseLimit = 64 * 1024, HistoryLimit = 64 * 1024, UiLimit = 256 * 1024;
    readonly IReadOnlyList<ProviderDescriptor> providers;
    readonly ISettingsStore settings;
    readonly IContextSource context;
    readonly IProviderService service;
    readonly object gate = new();
    readonly List<ChatMessage> messages = new();
    readonly List<ChatTurn> history = new();
    ProviderConfig? config;
    ProviderDescriptor? candidate;
    IChatSession? session;
    CancellationTokenSource? attempt, lifetime;
    string? attemptId, retryText, error, setupError;
    string draft = "";
    Screen screen = Screen.Launcher;
    SetupReadiness readiness = SetupReadiness.NeedsSetup;
    int generation;
    bool opened;
    public event Action<AiFrontState>? Changed;
    public AiFrontViewModel(IReadOnlyList<ProviderDescriptor> providers, ISettingsStore settings, IContextSource context, IProviderService service)
    {
        this.providers = Array.AsReadOnly(providers.Select(p => p with { Links = Array.AsReadOnly(p.Links.ToArray()) }).ToArray());
        this.settings = settings;
        this.context = context;
        this.service = service;
    }
    public AiFrontState State
    {
        get
        {
            lock (gate)
                return Snapshot();
        }
    }
    AiFrontState Snapshot() => new(screen, providers, candidate, providers.FirstOrDefault(p => p.Id == config?.ProviderId), candidate?.Id == config?.ProviderId ? config?.Path ?? "" : "", readiness, Array.AsReadOnly(messages.ToArray()), draft, attemptId != null, screen == Screen.Setup ? setupError : error, retryText != null && attemptId == null, providers.FirstOrDefault(p => p.Id == config?.ProviderId)?.AttachmentsSupported ?? false);
    void Publish() => Changed?.Invoke(State);
    public async Task OpenAsync()
    {
        int version;
        CancellationToken token;
        lock (gate)
        {
            if (opened)
                return;
            lifetime = new CancellationTokenSource();
            token = lifetime.Token;
            opened = true;
            version = ++generation;
            error = null;
        }
        try
        {
            var saved = await settings.LoadAsync(token);
            var provider = providers.FirstOrDefault(p => p.Id == saved?.ProviderId);
            var result = provider == null ? SetupReadiness.NeedsSetup : await service.CheckAsync(saved!, token);
            lock (gate)
            {
                if (!opened || version != generation)
                    return;
                readiness = result;
                if (provider != null && result is SetupReadiness.Ready or SetupReadiness.UnknownAuth)
                {
                    config = saved;
                    candidate = provider;
                    session = service.CreateSession(saved!);
                    screen = Screen.Chat;
                }
                else
                {
                    candidate = provider;
                    config = null;
                    session = null;
                    screen = Screen.Providers;
                }
            }
            if (provider != null && result is SetupReadiness.Ready or SetupReadiness.UnknownAuth)
                await CaptureAsync(token);
        }
        catch { lock (gate) { if (!opened || version != generation) return; error = "Setup or context could not be checked."; if (config == null) screen = Screen.Providers; } }
        Publish();
    }
    public void SelectProvider(string id)
    {
        CancellationTokenSource? old;
        lock (gate)
        {
            if (!opened)
                return;
            candidate = providers.FirstOrDefault(p => p.Id == id) ?? throw new ArgumentException("Unknown provider.", nameof(id));
            screen = Screen.Setup;
            readiness = SetupReadiness.NeedsSetup;
            setupError = null;
            generation++;
            old = ResetLifetimeLocked();
        }
        old?.Cancel();
        Publish();
    }
    public async Task ConfirmSetupAsync(string path)
    {
        ProviderDescriptor? selected;
        int version;
        CancellationToken token;
        lock (gate)
        {
            if (!opened || screen != Screen.Setup)
                return;
            selected = candidate;
            version = ++generation;
            setupError = null;
            token = lifetime?.Token ?? CancellationToken.None;
        }
        if (selected == null)
            return;
        try
        {
            var next = new ProviderConfig(selected.Id, path ?? "");
            var result = await service.CheckAsync(next, token);
            lock (gate)
            {
                if (!opened || version != generation)
                    return;
                readiness = result;
            }
            if (result is not (SetupReadiness.Ready or SetupReadiness.UnknownAuth))
            {
                lock (gate)
                    setupError = "Provider setup is not ready.";
                Publish();
                return;
            }
            var nextSession = service.CreateSession(next);
            token.ThrowIfCancellationRequested();
            await settings.SaveAsync(next, token);
            (IChatSession? Session, string? Id, CancellationTokenSource? Source) cancelled = default;
            lock (gate)
            {
                if (!opened || version != generation)
                    return;
                if (config != next)
                {
                    cancelled = CancelLocked();
                    messages.Clear();
                    history.Clear();
                    retryText = null;
                    error = null;
                }
                if (config != next || session == null)
                    session = nextSession;
                config = next;
                screen = Screen.Chat;
            }
            Cancel(cancelled);
            try
            {
                await CaptureAsync(token);
            }
            catch { lock (gate) { if (!opened || version != generation) return; error = "Context could not be captured. Try again before sending."; } }
        }
        catch { lock (gate) { if (!opened || version != generation) return; setupError = "Provider setup could not be saved or checked."; } }
        Publish();
    }
    public void ShowSettings()
    {
        CancellationTokenSource? old;
        lock (gate)
        {
            if (!opened || config == null)
                return;
            screen = Screen.Settings;
            generation++;
            old = ResetLifetimeLocked();
        }
        old?.Cancel();
        Publish();
    }
    public void ShowProviders()
    {
        CancellationTokenSource? old;
        lock (gate)
        {
            if (!opened)
                return;
            screen = Screen.Providers;
            generation++;
            old = ResetLifetimeLocked();
        }
        old?.Cancel();
        Publish();
    }
    public void Back()
    {
        CancellationTokenSource? old;
        (IChatSession? Session, string? Id, CancellationTokenSource? Source) cancelled = default;
        lock (gate)
        {
            if (!opened)
                return;
            screen = screen switch
            {
                Screen.Setup => Screen.Providers,
                Screen.Providers => config != null ? Screen.Settings : Screen.Launcher,
                Screen.Settings => config != null ? Screen.Chat : Screen.Providers,
                _ => Screen.Launcher
            };
            generation++;
            if (screen == Screen.Launcher)
            {
                opened = false;
                cancelled = CancelLocked();
            }
            old = ResetLifetimeLocked();
        }
        Cancel(cancelled);
        old?.Cancel();
        Publish();
    }
    public void SetDraft(string value)
    {
        lock (gate)
            draft = value ?? "";
        Publish();
    }
    public Task SendAsync(string text) => StartAsync(text, false);
    public Task RetryAsync()
    {
        string? text;
        lock (gate)
            text = retryText;
        return text == null ? Task.CompletedTask : StartAsync(text, true);
    }
    async Task StartAsync(string text, bool retry)
    {
        if (Encoding.UTF8.GetByteCount(text) > 16384)
        {
            lock (gate)
                error = "Message is too large.";
            Publish();
            return;
        }
        IChatSession selected;
        string id;
        CancellationTokenSource cts;
        lock (gate)
        {
            if (!opened || screen != Screen.Chat || session == null || attemptId != null || string.IsNullOrWhiteSpace(text))
                return;
            selected = session;
            id = Guid.NewGuid().ToString("N");
            attemptId = id;
            attempt = cts = new CancellationTokenSource(TimeSpan.FromSeconds(120));
            error = null;
            retryText = null;
            if (!retry)
            {
                messages.Add(new("user", text));
                draft = "";
            }
            else if (messages.Count > 0 && messages[^1].Role == "assistant")
                messages.RemoveAt(messages.Count - 1);
            TrimUi();
        }
        Publish();
        try
        {
            var snapshot = await CaptureAsync(cts.Token).WaitAsync(cts.Token);
            ChatTurn[] prior;
            lock (gate)
                prior = history.ToArray();
            cts.Token.ThrowIfCancellationRequested();
            lock (gate)
                if (attemptId != id)
                    return;
            var request = new ChatRequest(text, snapshot, prior);
            await selected.SendAsync(id, request, e => OnEvent(id, text, e), cts.Token).WaitAsync(cts.Token);
            lock (gate)
                if (attemptId == id)
                    FailLocked(text, "Provider ended without a response.");
        }
        catch (OperationCanceledException) { bool cancel = false; lock (gate) if (attemptId == id) { cancel = true; FailLocked(text, "Request timed out or was cancelled."); } if (cancel) selected.Cancel(id); }
        catch { lock (gate) if (attemptId == id) FailLocked(text, "Context or provider request failed. Retry to capture fresh context."); }
        finally { cts.Dispose(); Publish(); }
    }
    async Task<ContextSnapshot> CaptureAsync(CancellationToken token)
    {
        var snapshot = await context.CaptureAsync(token);
        if (snapshot == null || Encoding.UTF8.GetByteCount((snapshot.Json ?? "") + (snapshot.Guidance ?? "")) > ContextLimit)
            throw new InvalidOperationException();
        using var document = JsonDocument.Parse(snapshot.Json ?? throw new InvalidOperationException(), new JsonDocumentOptions { MaxDepth = 8 });
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException();
        ValidateObjectKeys(document.RootElement);
        return snapshot;
    }
    static void ValidateObjectKeys(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in value.EnumerateObject())
            {
                if (!names.Add(property.Name))
                    throw new InvalidOperationException();
                ValidateObjectKeys(property.Value);
            }
        }
        else if (value.ValueKind == JsonValueKind.Array)
            foreach (var child in value.EnumerateArray())
                ValidateObjectKeys(child);
    }
    void OnEvent(string id, string text, ChatEvent e)
    {
        IChatSession? cancel = null;
        lock (gate)
        {
            if (attemptId != id || e.RequestId != id || attempt?.IsCancellationRequested != false)
                return;
            if (e.Kind is "delta" or "completed")
            {
                var current = messages.Count > 0 && messages[^1].Role == "assistant" ? messages[^1].Text : "";
                var combined = current + e.Text;
                if (Encoding.UTF8.GetByteCount(combined) > ResponseLimit || JsonSerializer.SerializeToUtf8Bytes(new[] { new ChatMessage("assistant", combined) }).Length > UiLimit)
                {
                    cancel = session;
                    FailLocked(text, "Response exceeded the size limit.");
                }
                else
                {
                    if (messages.Count > 0 && messages[^1].Role == "assistant")
                        messages[^1] = new("assistant", combined);
                    else
                        messages.Add(new("assistant", combined));
                    TrimUi();
                    if (e.Kind == "completed")
                    {
                        history.Add(new(text, combined));
                        TrimHistory();
                        EndLocked();
                    }
                }
            }
            else if (e.Kind == "error")
                FailLocked(text, "Provider request failed. Check setup or retry.");
            else if (e.Kind == "cancelled")
                FailLocked(text, "Request cancelled.");
        }
        cancel?.Cancel(id);
        Publish();
    }
    void TrimHistory()
    {
        while (history.Count > 20 || JsonSerializer.SerializeToUtf8Bytes(history.Select(t => new { user = t.User, assistant = t.Assistant })).Length > HistoryLimit)
            history.RemoveAt(0);
    }
    void TrimUi()
    {
        while (messages.Count > 1 && JsonSerializer.SerializeToUtf8Bytes(messages).Length > UiLimit)
            messages.RemoveAt(0);
    }
    void FailLocked(string text, string message)
    {
        retryText = text;
        error = message;
        EndLocked();
    }
    void EndLocked()
    {
        attemptId = null;
        attempt = null;
    }
    (IChatSession? Session, string? Id, CancellationTokenSource? Source) CancelLocked()
    {
        var result = (session, attemptId, attempt);
        EndLocked();
        return result;
    }
    static void Cancel((IChatSession? Session, string? Id, CancellationTokenSource? Source) value)
    {
        try
        {
            value.Source?.Cancel();
        }
        catch (ObjectDisposedException) { }
        if (value.Id != null)
            value.Session?.Cancel(value.Id);
    }
    CancellationTokenSource? ResetLifetimeLocked()
    {
        var old = lifetime;
        lifetime = opened ? new CancellationTokenSource() : null;
        return old;
    }
    public void Stop()
    {
        (IChatSession? Session, string? Id, CancellationTokenSource? Source) cancelled;
        lock (gate)
        {
            if (attemptId == null)
                return;
            var text = messages.LastOrDefault(m => m.Role == "user")?.Text;
            cancelled = CancelLocked();
            retryText = text;
            error = "Request stopped.";
        }
        Cancel(cancelled);
        Publish();
    }
    public void Close()
    {
        (IChatSession? Session, string? Id, CancellationTokenSource? Source) cancelled;
        CancellationTokenSource? old;
        lock (gate)
        {
            opened = false;
            generation++;
            cancelled = CancelLocked();
            old = ResetLifetimeLocked();
            screen = Screen.Launcher;
        }
        Cancel(cancelled);
        old?.Cancel();
        Publish();
    }
}
