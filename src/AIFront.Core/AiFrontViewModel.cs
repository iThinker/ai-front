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
    ProviderConfig? config, savedConfig;
    ProviderPath candidatePath = new("", ExecutablePathStatus.Unavailable, "No installation found");
    bool checkingSetup;
    IReadOnlyList<ProviderAccount> accounts = Array.Empty<ProviderAccount>();
    string? activeAccountLabel;
    ProviderConfig? modelConfig;
    IReadOnlyList<ProviderModel> models = Array.Empty<ProviderModel>();
    ProviderDescriptor? candidate;
    IChatSession? session;
    CancellationTokenSource? attempt, lifetime;
    string? attemptId, retryText, error, setupError, settingsError, providersError;
    string draft = "";
    string responseText = "";
    string? responseFormat;
    string requestedResponseFormat = "markdown";
    Screen screen = Screen.Launcher;
    Screen setupReturnScreen = Screen.Providers;
    SetupReadiness readiness = SetupReadiness.NeedsSetup;
    SetupReadiness activeReadiness = SetupReadiness.NeedsSetup;
    int generation;
    bool opened;
    public event Action<AiFrontState>? Changed;
    public AiFrontViewModel(IReadOnlyList<ProviderDescriptor> providers, ISettingsStore settings, IContextSource context, IProviderService service)
    {
        this.providers = Array.AsReadOnly(providers.Select(p => p with
        {
            Links = Array.AsReadOnly(p.Links.ToArray()),
            Setup = p.Setup is { } guide ? guide with
            {
                Steps = Array.AsReadOnly(guide.Steps.Select(step => step with
                {
                    ExecutableArguments = step.ExecutableArguments is { } arguments ? Array.AsReadOnly(arguments.ToArray()) : null
                }).ToArray())
            } : null
        }).ToArray());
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
    AiFrontState Snapshot()
    {
        var activeProvider = providers.FirstOrDefault(p => p.Id == config?.ProviderId);
        return new(screen, providers, candidate, activeProvider, candidatePath.Path, readiness,
            Array.AsReadOnly(messages.ToArray()), draft, attemptId != null,
            screen switch
            {
                Screen.Chat => error,
                Screen.Setup => setupError,
                Screen.Settings => settingsError,
                Screen.Providers => providersError,
                _ => null
            },
            screen == Screen.Chat && retryText != null && attemptId == null,
            activeProvider?.AttachmentsSupported ?? false, candidatePath.Status, candidatePath.Source, checkingSetup, candidatePath.DisplayPath, accounts, activeAccountLabel, models, modelConfig != null, config?.ModelId);
    }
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
            if (retryText == null) error = null;
            providersError = null;
            settingsError = null;
        }
        try
        {
            var saved = await settings.LoadAsync(token);
            var provider = providers.FirstOrDefault(p => p.Id == saved?.ProviderId);
            if (provider != null && !string.IsNullOrWhiteSpace(saved!.Path))
                saved = saved! with { Path = service.ResolvePath(provider.Id, saved!.Path).Path };
            var savedAccounts = provider?.SetupKind == ProviderSetupKind.Account ? await ((IAccountProviderService)service).ListAccountsAsync(provider.Id, token) : Array.Empty<ProviderAccount>();
            var result = provider == null ? new ProviderSetupResult(SetupReadiness.NeedsSetup) : await service.CheckSetupAsync(saved!, token);
            if (saved != null && result.ConnectionId != null) saved = saved with { ConnectionId = result.ConnectionId };
            var needsModel = provider != null && saved != null && string.IsNullOrEmpty(saved.ModelId) && service is IModelProviderService modelService && modelService.RequiresModelSelection(provider.Id);
            lock (gate)
            {
                if (!opened || version != generation)
                    return;
                readiness = result.Readiness;
                accounts = savedAccounts;
                savedConfig = saved;
                if (config != saved || result.Readiness is not (SetupReadiness.Ready or SetupReadiness.UnknownAuth))
                    ClearConversationLocked();
                if (provider != null && result.Readiness is SetupReadiness.Ready or SetupReadiness.UnknownAuth)
                {
                    activeReadiness = result.Readiness;
                    config = saved;
                    activeAccountLabel = savedAccounts.FirstOrDefault(a => a.Id == saved?.ConnectionId)?.Label;
                    candidate = provider;
                    candidatePath = service.ResolvePath(provider.Id, saved!.Path);
                    session = needsModel ? null : service.CreateSession(saved!);
                    screen = needsModel ? Screen.Setup : Screen.Chat;
                }
                else
                {
                    candidate = provider;
                    config = null;
                    activeAccountLabel = null;
                    session = null;
                    if (saved != null)
                        providersError = result.Error ?? "Saved setup is no longer available. Choose a provider to repair the path or sign in again.";
                    screen = Screen.Providers;
                }
            }
            if (needsModel && result.Readiness is SetupReadiness.Ready or SetupReadiness.UnknownAuth)
                await ConfirmSetupAsync(saved!.Path, null, saved.ConnectionId);
            else if (provider != null && result.Readiness is SetupReadiness.Ready or SetupReadiness.UnknownAuth)
                await CaptureAsync(token);
        }
        catch
        {
            lock (gate)
            {
                if (!opened || version != generation) return;
                if (config == null)
                {
                    providersError = "Setup could not be checked.";
                    screen = Screen.Providers;
                }
                else error = "Context could not be checked.";
            }
        }
        Publish();
    }
    public void SelectProvider(string id, bool configure = false)
    {
        CancellationTokenSource? old;
        bool resume;
        lock (gate)
        {
            if (!opened)
                return;
            candidate = providers.FirstOrDefault(p => p.Id == id) ?? throw new ArgumentException("Unknown provider.", nameof(id));
            resume = !configure && config?.ProviderId == id && session != null;
            if (resume)
            {
                readiness = activeReadiness;
                screen = Screen.Chat;
            }
            else
            {
                setupReturnScreen = screen == Screen.Settings && configure ? Screen.Settings : Screen.Providers;
                accounts = Array.Empty<ProviderAccount>();
                modelConfig = null;
                models = Array.Empty<ProviderModel>();
                candidatePath = service.ResolvePath(id, id == config?.ProviderId ? config.Path : id == savedConfig?.ProviderId ? savedConfig.Path : null);
                screen = Screen.Setup;
                readiness = SetupReadiness.NeedsSetup;
                setupError = null;
            }
            generation++;
            old = ResetLifetimeLocked();
        }
        old?.Cancel();
        Publish();
        if (!resume) _ = LoadAccountsAsync(id);
    }
    public void ConfigureProvider()
    {
        string? id;
        lock (gate) id = config?.ProviderId;
        if (id != null) SelectProvider(id, true);
    }
    public Task ContinueAccountAsync(string accountId) => ConfirmSetupAsync("", null, accountId);
    async Task LoadAccountsAsync(string providerId)
    {
        int version;
        CancellationToken token;
        lock (gate)
        {
            if (candidate?.SetupKind != ProviderSetupKind.Account) return;
            version = generation;
            token = lifetime?.Token ?? CancellationToken.None;
        }
        try
        {
            var available = await ((IAccountProviderService)service).ListAccountsAsync(providerId, token);
            lock (gate)
            {
                if (!opened || version != generation) return;
                accounts = available;
            }
            Publish();
        }
        catch
        {
            lock (gate)
                if (opened && version == generation) setupError = "Saved accounts could not be loaded. Try selecting this provider again.";
            Publish();
        }
    }
    public Task ChangeModelAsync()
    {
        ProviderConfig? current;
        Screen returnScreen;
        lock (gate)
        {
            current = config;
            returnScreen = screen == Screen.Settings ? Screen.Settings : Screen.Chat;
        }
        if (current == null || service is not IModelProviderService modelService || !modelService.RequiresModelSelection(current.ProviderId)) return Task.CompletedTask;
        SelectProvider(current.ProviderId, true);
        lock (gate)
        {
            setupReturnScreen = returnScreen;
            modelConfig = current with { ModelId = null };
        }
        return ConfirmSetupAsync(current.Path, null, current.ConnectionId);
    }
    public Task ChooseModelAsync(string modelId)
    {
        ProviderConfig? pending;
        lock (gate)
        {
            pending = modelConfig;
            if (pending == null || checkingSetup || !models.Any(model => model.Id == modelId)) return Task.CompletedTask;
            modelConfig = pending with { ModelId = modelId };
        }
        return ConfirmSetupAsync(pending.Path, null, pending.ConnectionId);
    }
    public Task RetryModelsAsync()
    {
        ProviderConfig? pending;
        lock (gate) pending = modelConfig;
        return pending == null ? Task.CompletedTask : ConfirmSetupAsync(pending.Path, null, pending.ConnectionId);
    }
    public Task ConfirmSetupAsync(string path) => ConfirmSetupAsync(path, null, null);
    async Task ConfirmSetupAsync(string path, int? expectedVersion, string? connectionId)
    {
        ProviderDescriptor? selected;
        int version;
        CancellationToken token;
        lock (gate)
        {
            if (!opened || screen != Screen.Setup || checkingSetup || expectedVersion.HasValue && expectedVersion != generation)
                return;
            selected = candidate;
            checkingSetup = true;
            version = ++generation;
            setupError = null;
            token = lifetime?.Token ?? CancellationToken.None;
        }
        Publish();
        if (selected == null)
            return;
        try
        {
            var resolved = service.ResolvePath(selected.Id, string.IsNullOrWhiteSpace(path) ? null : path);
            ProviderConfig next;
            lock (gate)
            {
                var previous = modelConfig?.ProviderId == selected.Id && modelConfig.ConnectionId == connectionId ? modelConfig
                    : config?.ProviderId == selected.Id && config.ConnectionId == connectionId ? config : null;
                next = new ProviderConfig(selected.Id, resolved.Path, connectionId, previous?.ModelId);
            }
            lock (gate)
            {
                if (!opened || version != generation)
                    return;
                candidatePath = string.IsNullOrWhiteSpace(path) ? resolved : resolved with { Status = ExecutablePathStatus.Explicit, Source = "Entered path" };
                if (next == config && session != null)
                {
                    readiness = activeReadiness;
                    modelConfig = null;
                    screen = Screen.Chat;
                    return;
                }
            }
            var result = await service.CheckSetupAsync(next, token);
            lock (gate)
            {
                if (!opened || version != generation)
                    return;
                readiness = result.Readiness;
                if (result.Readiness is not (SetupReadiness.Ready or SetupReadiness.UnknownAuth))
                {
                    setupError = result.Error ?? "Setup is not ready. Check the executable path and complete the sign-in steps above, then try again.";
                    return;
                }
            }
            if (result.ConnectionId != null) next = next with { ConnectionId = result.ConnectionId };
            var nextAccounts = selected.SetupKind == ProviderSetupKind.Account ? await ((IAccountProviderService)service).ListAccountsAsync(selected.Id, token) : Array.Empty<ProviderAccount>();
            if (service is IModelProviderService modelService && modelService.RequiresModelSelection(selected.Id) && string.IsNullOrEmpty(next.ModelId))
            {
                lock (gate)
                {
                    if (!opened || version != generation) return;
                    modelConfig = next;
                    accounts = nextAccounts;
                    models = Array.Empty<ProviderModel>();
                }
                var available = await modelService.GetModelsAsync(next, token);
                lock (gate)
                {
                    if (!opened || version != generation) return;
                    models = Array.AsReadOnly(available.ToArray());
                    if (models.Count == 0) setupError = "No models are available. Check your provider access and try again.";
                }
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
                    var recoveredDraft = modelConfig != null && config?.ProviderId == next.ProviderId
                        ? string.IsNullOrWhiteSpace(draft) ? retryText : draft
                        : null;
                    cancelled = CancelLocked();
                    ClearConversationLocked();
                    if (recoveredDraft != null) draft = recoveredDraft;
                }
                if (config != next || session == null)
                    session = nextSession;
                activeReadiness = result.Readiness;
                settingsError = null;
                providersError = null;
                config = savedConfig = next;
                modelConfig = null;
                activeAccountLabel = nextAccounts.FirstOrDefault(a => a.Id == next.ConnectionId)?.Label;
                accounts = nextAccounts;
                screen = Screen.Chat;
            }
            Cancel(cancelled);
            try
            {
                await CaptureAsync(token);
            }
            catch { lock (gate) { if (!opened || version != generation) return; error = "Context could not be captured. Try again before sending."; } }
        }
        catch (OperationCanceledException)
        {
            lock (gate)
                if (opened && version == generation)
                    setupError = "Setup check was cancelled. Try again when ready.";
        }
        catch
        {
            lock (gate)
                if (opened && version == generation)
                    setupError = modelConfig != null ? "Models could not be loaded. Try again." : "Setup could not be checked or saved. Check the path and sign-in steps, then try again.";
        }
        finally
        {
            lock (gate)
                if (version == generation)
                    checkingSetup = false;
            Publish();
        }
    }
    public async Task<AccountSignInAttempt?> BeginSignInAsync(string? accountId = null, string? expectedProviderId = null)
    {
        string providerId;
        CancellationToken token;
        int version;
        lock (gate)
        {
            if (!opened || screen != Screen.Setup || checkingSetup || candidate?.SetupKind != ProviderSetupKind.Account || expectedProviderId != null && expectedProviderId != candidate.Id)
                return null;
            providerId = candidate.Id;
            checkingSetup = true;
            setupError = null;
            version = ++generation;
            token = lifetime?.Token ?? CancellationToken.None;
        }
        Publish();
        try
        {
            var signIn = await ((IAccountProviderService)service).BeginSignInAsync(providerId, accountId, token);
            lock (gate)
            {
                if (!opened || version != generation || token.IsCancellationRequested)
                {
                    signIn.Cancel();
                    return null;
                }
            }
            _ = CompleteSignInAsync(signIn, version, token);
            return signIn;
        }
        catch
        {
            lock (gate)
                if (version == generation)
                {
                    checkingSetup = false;
                    setupError = "Sign-in could not start. Try again.";
                }
            Publish();
            return null;
        }
    }
    async Task CompleteSignInAsync(AccountSignInAttempt signIn, int version, CancellationToken token)
    {
        using var cancellation = token.Register(signIn.Cancel);
        ProviderSetupResult result;
        try { result = await signIn.Completion.WaitAsync(token); }
        catch (OperationCanceledException) { result = new(SetupReadiness.NeedsSetup, "Sign-in was cancelled. Try again when ready."); }
        catch { result = new(SetupReadiness.NeedsSetup, "Sign-in failed or expired. Try again."); }
        lock (gate)
        {
            if (!opened || version != generation) return;
            checkingSetup = false;
            readiness = result.Readiness;
            setupError = result.Error;
        }
        if (result.Readiness == SetupReadiness.Ready)
            await ConfirmSetupAsync("", version, result.ConnectionId);
        else
        {
            lock (gate)
            {
                if (!opened || version != generation) return;
                setupError ??= "Sign-in did not complete. Try again.";
            }
            Publish();
        }
    }
    public void CancelSignIn()
    {
        CancellationTokenSource? old;
        lock (gate)
        {
            if (screen != Screen.Setup || !checkingSetup) return;
            generation++;
            old = ResetLifetimeLocked();
            setupError = "Sign-in cancelled. You can try again.";
        }
        old?.Cancel();
        Publish();
    }
    public async Task DisconnectAsync()
    {
        int version;
        CancellationToken token;
        ProviderConfig connection;
        lock (gate)
        {
            if (!opened || screen != Screen.Settings || providers.FirstOrDefault(p => p.Id == config?.ProviderId)?.SetupKind != ProviderSetupKind.Account) return;
            settingsError = null;
            connection = config!;
            version = generation;
            token = lifetime?.Token ?? CancellationToken.None;
        }
        ProviderDisconnectResult result;
        try { result = await ((IAccountProviderService)service).DisconnectAsync(connection.ProviderId, connection.ConnectionId, token); }
        catch
        {
            lock (gate) if (opened && version == generation) settingsError = "Could not disconnect. Try again.";
            Publish();
            return;
        }
        (IChatSession? Session, string? Id, CancellationTokenSource? Source) cancelled;
        lock (gate)
        {
            if (!opened || version != generation) return;
            cancelled = CancelLocked();
            config = null;
            activeAccountLabel = null;
            session = null;
            ClearConversationLocked();
            providersError = result.Warning;
            settingsError = null;
            screen = Screen.Providers;
        }
        Cancel(cancelled);
        Publish();
    }
    public void RediscoverCandidatePath()
    {
        lock (gate)
        {
            if (!opened || screen != Screen.Setup || candidate == null || checkingSetup)
                return;
            candidatePath = service.ResolvePath(candidate.Id);
            readiness = SetupReadiness.NeedsSetup;
            setupError = null;
        }
        Publish();
    }
    void ClearConversationLocked()
    {
        messages.Clear();
        history.Clear();
        retryText = null;
        error = null;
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
                Screen.Setup => setupReturnScreen,
                Screen.Providers => config != null ? Screen.Settings : Screen.Launcher,
                Screen.Settings => config != null ? Screen.Chat : Screen.Providers,
                _ => Screen.Launcher
            };
            if (screen == Screen.Chat) readiness = activeReadiness;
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
    public Task SendAsync(string text, string responseFormat = "markdown") => StartAsync(text, false, responseFormat);
    public Task RetryAsync()
    {
        string? text;
        string outputFormat;
        lock (gate)
        {
            text = screen == Screen.Chat ? retryText : null;
            outputFormat = requestedResponseFormat;
        }
        return text == null ? Task.CompletedTask : StartAsync(text, true, outputFormat);
    }
    async Task StartAsync(string text, bool retry, string outputFormat)
    {
        if (outputFormat is not ("markdown" or "plain_text" or "json"))
            throw new ArgumentException("Choose markdown, plain_text or json.", nameof(outputFormat));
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
            responseText = "";
            responseFormat = null;
            requestedResponseFormat = outputFormat;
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
            var request = new ChatRequest(text, snapshot, prior, outputFormat);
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
                var combined = responseText + e.Text;
                if (responseFormat != null && responseFormat != e.Format)
                {
                    cancel = session;
                    FailLocked(text, "Provider changed the response format mid-stream.");
                }
                else if (Encoding.UTF8.GetByteCount(combined) > ResponseLimit)
                {
                    cancel = session;
                    FailLocked(text, "Response exceeded the size limit.");
                }
                else
                {
                    responseText = combined;
                    responseFormat = e.Format;
                    var content = AssistantContentNormalizer.Normalize(combined, text, requestedResponseFormat == "markdown" ? e.Format : requestedResponseFormat, e.Kind == "completed");
                    if (content != null && JsonSerializer.SerializeToUtf8Bytes(new[] { content }).Length > UiLimit)
                    {
                        cancel = session;
                        FailLocked(text, "Response exceeded the size limit.");
                    }
                    else if (content != null)
                    {
                        if (messages.Count > 0 && messages[^1].Role == "assistant")
                            messages[^1] = content;
                        else
                            messages.Add(content);
                        TrimUi();
                        if (e.Kind == "completed")
                        {
                            if (string.IsNullOrWhiteSpace(content.Text))
                                FailLocked(text, "Provider ended without a response.");
                            else
                            {
                                history.Add(new(text, content.Text));
                                TrimHistory();
                                EndLocked();
                            }
                        }
                    }
                }
            }
            else if (e.Kind == "error")
                FailLocked(text, e.ErrorCode switch
                {
                    ChatErrorCode.AuthenticationRequired => "Your provider sign-in expired or is unavailable. Reconnect in Settings, then try again.",
                    ChatErrorCode.ModelAccessDenied => "Your account cannot use this model. Choose another model or check your provider plan permissions.",
                    ChatErrorCode.InsufficientCredits => "Your provider reports insufficient credits. Check usage before trying again.",
                    ChatErrorCode.RateLimited => "Your provider is limiting requests. Wait before trying again.",
                    ChatErrorCode.InvalidRequest => "Your provider could not accept this request. Edit your question or choose another model.",
                    ChatErrorCode.ModelUnavailable => "This model is unavailable. Choose another model or try again later.",
                    ChatErrorCode.ProviderUnavailable => "Your provider is temporarily unavailable. Try again later.",
                    ChatErrorCode.ConnectionFailed => "The provider connection failed. Check your connection and try again.",
                    ChatErrorCode.ResponseIncomplete => "The provider response was interrupted. Try again when ready.",
                    ChatErrorCode.ResponseTooLarge => "The provider response exceeded the supported size. Try a shorter question.",
                    ChatErrorCode.ContextTooLarge => "The request or app context is too large. Shorten your question or reduce context before trying again.",
                    _ => "Provider request failed. Check setup or retry."
                });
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
        responseText = "";
        responseFormat = null;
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
        checkingSetup = false;
        modelConfig = null;
        models = Array.Empty<ProviderModel>();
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
