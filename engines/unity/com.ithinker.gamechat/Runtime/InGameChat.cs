using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AIFront.Core;
using AIFront.Providers.Cli;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using UnityEngine;

namespace IThinker.GameChat
{
    /// <summary>Native engine host for the shared AI-front controller. Call Update on the Unity main thread.</summary>
    public sealed class InGameChat : IDisposable
    {
        public event Action Changed;
        public Func<AiFrontContext> CaptureContext { get; set; }
        public JObject State { get; private set; } = new JObject { ["screen"] = "launcher" };
        public string Error { get; private set; }
        public bool IsOpen { get; private set; }
        public bool IsReady => model != null;
        private readonly ConcurrentQueue<Action> pending = new ConcurrentQueue<Action>();
        private AiFrontViewModel model;
        private StateChange latestState;
        private bool disposed;
        private static readonly JsonSerializer serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            Converters = { new Newtonsoft.Json.Converters.StringEnumConverter(new CamelCaseNamingStrategy()) }
        });

        public void Configure(string settingsPath, IReadOnlyList<ProviderDescriptor> providers = null, IProviderService service = null)
        {
            if (model != null) model.Close();
            disposed = false;
            var catalog = providers ?? CliProviderService.Providers.Where(p => p.Id == "codex" || p.Id == "copilot").ToArray();
#if ENABLE_IL2CPP || (!UNITY_EDITOR && !UNITY_STANDALONE)
            if (service == null)
            {
#if (UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX) && ENABLE_IL2CPP
                service = new CliProviderService(processLauncher: new NativeCliProcessLauncher());
                catalog = catalog.Where(p => p.Id == "codex").ToArray();
#else
                service = new UnavailableClientService();
                catalog = catalog.Select(p => new ProviderDescriptor(p.Id, p.Name, p.IconKey, UnavailableClientService.Reason, Array.Empty<ProviderLink>())).ToArray();
#endif
            }
#endif
            model = new AiFrontViewModel(catalog, new SettingsStore(settingsPath), new ContextSource(this), service ?? new CliProviderService());
            var configured = model;
            model.Changed += state => Interlocked.Exchange(ref latestState, new StateChange(configured, state));
            Apply(model.State);
        }
        public void Open() { IsOpen = true; Command("open"); Changed?.Invoke(); }
        public void Close() { IsOpen = false; model?.Close(); Changed?.Invoke(); }
        public async void Command(string command, string value = null, string field = "text")
        {
            if (model == null) return;
            try
            {
                Error = null;
                switch (command)
                {
                    case "open": await model.OpenAsync(); break;
                    case "close": model.Close(); break;
                    case "select": model.SelectProvider(value); break;
                    case "configure-provider": model.ConfigureProvider(); break;
                    case "confirm": await model.ConfirmSetupAsync(value ?? ""); break;
                    case "continue-account": await model.ContinueAccountAsync(value); break;
                    case "sign-in":
                        var attempt = await model.BeginSignInAsync(value);
                        if (attempt != null) OpenLink(attempt.AuthorizationUrl);
                        break;
                    case "cancel-sign-in": model.CancelSignIn(); break;
                    case "disconnect": await model.DisconnectAsync(); break;
                    case "change-model": await model.ChangeModelAsync(); break;
                    case "choose-model": await model.ChooseModelAsync(value); break;
                    case "retry-models": await model.RetryModelsAsync(); break;
                    case "discover": model.RediscoverCandidatePath(); break;
                    case "settings": model.ShowSettings(); break;
                    case "providers": model.ShowProviders(); break;
                    case "back": model.Back(); break;
                    case "draft": model.SetDraft(value ?? ""); break;
                    case "send": await model.SendAsync(value ?? ""); break;
                    case "retry": await model.RetryAsync(); break;
                    case "stop": model.Stop(); break;
                    case "open-link": OpenLink(value); break;
                }
            }
            catch (Exception) { Error = "This action could not complete. Your draft is preserved; try again."; Changed?.Invoke(); }
        }
        private static void OpenLink(string address)
        {
            if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https") || !string.IsNullOrEmpty(uri.UserInfo))
                throw new ArgumentException("Only HTTP(S) links without embedded credentials can open.");
            Application.OpenURL(uri.AbsoluteUri);
        }
        public void Update()
        {
            while (pending.TryDequeue(out var action)) if (!disposed) action();
            var next = Interlocked.Exchange(ref latestState, null);
            if (!disposed && next != null && model == next.Source) Apply(next.State);
        }
        private sealed class StateChange
        {
            internal readonly AiFrontViewModel Source;
            internal readonly AiFrontState State;
            internal StateChange(AiFrontViewModel source, AiFrontState state) { Source = source; State = state; }
        }
        private void Apply(AiFrontState state)
        {
            var next = JObject.FromObject(state, serializer);
            var oldPresentation = (JObject)State.DeepClone();
            var nextPresentation = (JObject)next.DeepClone();
            oldPresentation.Remove("draft"); nextPresentation.Remove("draft");
            State = next;
            if (!JToken.DeepEquals(oldPresentation, nextPresentation)) Changed?.Invoke();
        }
        public void Dispose() { disposed = true; IsOpen = false; model?.Close(); model = null; Interlocked.Exchange(ref latestState, null); while (pending.TryDequeue(out _)) { } }

        private sealed class UnavailableClientService : IProviderService
        {
            internal const string Reason = "Installed-client chat is unavailable on this platform. Use a supported desktop version of this app; installing a provider client cannot enable this route.";
            public ProviderPath ResolvePath(string providerId, string savedPath = null) => new ProviderPath("", ExecutablePathStatus.Unavailable, Reason);
            public Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default) => Task.FromResult(SetupReadiness.Unavailable);
            public Task<ProviderSetupResult> CheckSetupAsync(ProviderConfig config, CancellationToken cancellationToken = default) => Task.FromResult(new ProviderSetupResult(SetupReadiness.Unavailable, Reason));
            public IChatSession CreateSession(ProviderConfig config) => throw new PlatformNotSupportedException(Reason);
        }
        private sealed class ContextSource : IContextSource
        {
            private readonly InGameChat owner;
            public ContextSource(InGameChat owner) { this.owner = owner; }
            public Task<ContextSnapshot> CaptureAsync(CancellationToken cancellationToken = default)
            {
                var completion = new TaskCompletionSource<ContextSnapshot>(TaskCreationOptions.RunContinuationsAsynchronously);
                cancellationToken.Register(() => completion.TrySetCanceled());
                owner.pending.Enqueue(() =>
                {
                    if (completion.Task.IsCompleted) return;
                    try
                    {
                        if (!owner.IsOpen) throw new InvalidOperationException();
                        var snapshot = owner.CaptureContext?.Invoke() ?? new AiFrontContext("{}");
                        completion.TrySetResult(new ContextSnapshot(snapshot.Json, snapshot.Guidance));
                    }
                    catch (Exception error) { completion.TrySetException(error); }
                });
                return completion.Task;
            }
        }
        private sealed class SettingsStore : ISettingsStore
        {
            private readonly string path;
            public SettingsStore(string path) { this.path = path; }
            public Task<ProviderConfig> LoadAsync(CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try { return Task.FromResult(File.Exists(path) ? JsonConvert.DeserializeObject<ProviderConfig>(File.ReadAllText(path)) : null); }
                catch (IOException) { return Task.FromResult<ProviderConfig>(null); }
                catch (JsonException) { return Task.FromResult<ProviderConfig>(null); }
            }
            public Task SaveAsync(ProviderConfig config, CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var temporary = path + ".tmp";
                File.WriteAllText(temporary, JsonConvert.SerializeObject(config));
                if (File.Exists(path)) File.Delete(path);
                File.Move(temporary, path);
                return Task.CompletedTask;
            }
        }
    }
    /// <summary>A fresh bounded read-only host snapshot. Credentials must never be included.</summary>
    public sealed class AiFrontContext
    {
        public string Json { get; }
        public string Guidance { get; }
        public AiFrontContext(string json, string guidance = "") { Json = json; Guidance = guidance; }
    }
}
