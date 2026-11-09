using System;
using System.Text;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace IThinker.GameChat
{
    public enum ProviderEventKind { Delta, Completed, Error, Cancelled }

    public sealed class ProviderRequest
    {
        public string Message { get; internal set; }
        public long ContextRevision { get; internal set; }
        public string ContextJson { get; internal set; }
        public string Guidance { get; internal set; }
    }

    public interface IProviderSession
    {
        bool IsAvailable { get; }
        string AuthState { get; }
        void BeginAuthentication();
        void Send(long requestId, ProviderRequest request, Action<long, ProviderEventKind, string> onEvent);
        void Cancel(long requestId);
    }

    public sealed class InGameChat : IDisposable
    {
        private IProviderSession session;
        private long nextId, activeId;
        private string context, contextScope, approvedScope, guidance, approvedGuidance;
        private bool consent, open;
        private readonly int ownerThread = Thread.CurrentThread.ManagedThreadId;
        private readonly ConcurrentQueue<Action> events = new ConcurrentQueue<Action>();
        private long deadline;
        internal long TimeoutTicks = Stopwatch.Frequency * 120;
        private const int MaximumBytes = 16384;
        private const int MaximumTranscriptBytes = 256 * 1024;
        private const int MaximumResponseBytes = 64 * 1024;
        private int responseBytes, queuedEvents;
        private readonly object overflowLock = new object();
        private readonly HashSet<long> overflowRequests = new HashSet<long>();
        private bool collectingSnapshot, snapshotProvided;
        public event Action SnapshotRequested;
        public event Action Changed;
        internal string Transcript { get; private set; } = "";
        internal string ContextScope => contextScope;
        public string Status { get; private set; } = "Provider unavailable";
        public string Guidance
        {
            get => guidance;
            set
            {
                if (value != null && Encoding.UTF8.GetByteCount(value) > MaximumBytes) throw new ArgumentException("Guidance exceeds 16384 characters.");
                if (guidance == value) return;
                Stop();
                if (consent && approvedGuidance != value)
                { consent = false; context = null; contextScope = null; guidance = null; Changed?.Invoke(); return; }
                guidance = value;
                if (context != null && Encoding.UTF8.GetByteCount(context) + Encoding.UTF8.GetByteCount(guidance ?? "") > MaximumBytes)
                { context = null; contextScope = null; guidance = null; consent = false; }
                Changed?.Invoke();
            }
        }
        public long ContextRevision { get; private set; }
        public bool IsOpen => open;
        public bool IsSending => activeId != 0;
        public bool Consent => consent;
        public bool CanSend => open && !IsSending && session != null && session.IsAvailable;
        public string AuthState => session == null ? "unavailable" : session.AuthState;

        public void SetSession(IProviderSession value)
        {
            Stop();
            consent = false; context = null; contextScope = null; guidance = null; Transcript = "";
            session = value;
            Status = session == null ? "Provider unavailable" : session.AuthState;
            Changed?.Invoke();
        }

        public void BeginAuthentication()
        {
            if (session == null) return;
            try { session.BeginAuthentication(); Status = session.AuthState; }
            catch (Exception) { Status = "Authentication unavailable"; }
            Changed?.Invoke();
        }

        public void Open()
        {
            open = true;
            ReviewPreview();
        }

        public void ReviewPreview()
        {
            if (!open) return;
            Stop(); consent = false; context = null; contextScope = null; guidance = null;
            try { CaptureSnapshot(); } catch (Exception) { context = null; contextScope = null; guidance = null; }
            Changed?.Invoke();
        }

        private void CaptureSnapshot()
        {
            snapshotProvided = false; collectingSnapshot = true;
            try { SnapshotRequested?.Invoke(); }
            finally { collectingSnapshot = false; }
        }

        public void Close()
        {
            open = false; consent = false; context = null; contextScope = null; guidance = null;
            Stop();
            Changed?.Invoke();
        }

        public void SetConsent(bool value)
        {
            if (consent == value) return;
            Stop();
            consent = value && context != null;
            if (consent) { approvedScope = contextScope; approvedGuidance = guidance; }
            else { context = null; contextScope = null; guidance = null; }
            Changed?.Invoke();
        }

        public bool ReplaceContext(string json)
        {
            ContextRevision++;
            if (collectingSnapshot) snapshotProvided = true;
            if (!open || (!consent && !collectingSnapshot) || json == null)
            {
                Stop(); context = null; contextScope = null; guidance = null; consent = false;
                Changed?.Invoke(); return json == null;
            }
            if (Encoding.UTF8.GetByteCount(json) + Encoding.UTF8.GetByteCount(guidance ?? "") > MaximumBytes || !InGameJson.TryScope(json, out var scope))
            {
                Stop(); context = null; contextScope = null; guidance = null; consent = false;
                Changed?.Invoke(); return false;
            }
            if (!consent || approvedScope != scope || contextScope != scope) Stop();
            context = json;
            contextScope = scope;
            if (consent && approvedScope != scope) { consent = false; context = null; contextScope = null; guidance = null; }
            Changed?.Invoke();
            return true;
        }

        public bool Send(string message)
        {
            if (!CanSend || string.IsNullOrWhiteSpace(message) || message.Length > 8192) return false;
            if (consent)
            {
                long before = ContextRevision;
                try { CaptureSnapshot(); } catch (Exception) { snapshotProvided = false; }
                if (!snapshotProvided || ContextRevision == before || !consent || context == null ||
                    Encoding.UTF8.GetByteCount(context) + Encoding.UTF8.GetByteCount(guidance ?? "") > MaximumBytes)
                {
                    Stop(); context = null; contextScope = null; guidance = null; consent = false;
                    Status = "Game context changed or is unavailable. Review context before sending.";
                    Changed?.Invoke(); return false;
                }
            }
            if (!CanSend) return false;
            var request = new ProviderRequest { Message = message, ContextRevision = ContextRevision,
                ContextJson = consent ? context : null, Guidance = consent ? Guidance : null };
            activeId = ++nextId;
            var id = activeId;
            if (Encoding.UTF8.GetByteCount(Transcript) + Encoding.UTF8.GetByteCount(message) + 18 > MaximumTranscriptBytes)
            { activeId = 0; Status = "Chat is full. Clear it before sending."; Changed?.Invoke(); return false; }
            Transcript += "You: " + message + "\nAssistant: ";
            Status = "Thinking";
            responseBytes = 0;
            deadline = Stopwatch.GetTimestamp() + TimeoutTicks;
            Changed?.Invoke();
            if (activeId != id || !open || session == null) return false;
            try { session.Send(id, request, DispatchEvent); }
            catch (Exception) { OnEvent(id, ProviderEventKind.Error, "Unable to send request."); }
            return true;
        }

        private void DispatchEvent(long id, ProviderEventKind kind, string text)
        {
            if (Thread.CurrentThread.ManagedThreadId == ownerThread) OnEvent(id, kind, text);
            else
            {
                if (Interlocked.Read(ref activeId) != id) return;
                bool oversized = Encoding.UTF8.GetByteCount(text ?? "") > MaximumResponseBytes;
                if (!oversized && Interlocked.Increment(ref queuedEvents) <= 256)
                { events.Enqueue(() => { Interlocked.Decrement(ref queuedEvents); OnEvent(id, kind, text); }); return; }
                if (!oversized) Interlocked.Decrement(ref queuedEvents);
                lock (overflowLock)
                {
                    if (Interlocked.Read(ref activeId) == id) overflowRequests.Add(id);
                }
            }
        }

        public void Update()
        {
            bool overflow;
            lock (overflowLock) { overflow = overflowRequests.Contains(activeId) && activeId != 0; overflowRequests.Clear(); }
            if (overflow) { Stop(); Status = "Provider response exceeded limits."; Changed?.Invoke(); }
            while (events.TryDequeue(out var action)) action();
            if (activeId != 0 && Stopwatch.GetTimestamp() >= deadline)
            { Stop(); Status = "Provider timed out. Please try again."; Changed?.Invoke(); }
        }

        private void OnEvent(long id, ProviderEventKind kind, string text)
        {
            if (id == 0 || id != activeId) return;
            int bytes = Encoding.UTF8.GetByteCount(text ?? "");
            if (!Enum.IsDefined(typeof(ProviderEventKind), kind) || responseBytes + bytes > MaximumResponseBytes ||
                Encoding.UTF8.GetByteCount(Transcript) + bytes + 1 > MaximumTranscriptBytes)
            { Stop(); Status = "Provider response exceeded limits or was invalid."; Changed?.Invoke(); return; }
            responseBytes += bytes;
            if (kind == ProviderEventKind.Delta || kind == ProviderEventKind.Completed)
                Transcript += text ?? "";
            if (kind != ProviderEventKind.Delta)
            {
                activeId = 0;
                Transcript += "\n";
                Status = kind == ProviderEventKind.Error ? (text ?? "Provider error") : kind.ToString();
            }
            Changed?.Invoke();
        }

        public void Stop()
        {
            var id = activeId;
            activeId = 0;
            if (id == 0) return;
            Status = "Stopped";
            Transcript += "\n";
            try { session?.Cancel(id); } catch (Exception) { }
            Changed?.Invoke();
        }

        public void Clear() { Stop(); Transcript = ""; Changed?.Invoke(); }
        public void Dispose() { Close(); session = null; SnapshotRequested = null; Changed = null; }
    }

    internal sealed class InGameJson
    {
        private readonly string text;
        private int i;
        private InGameJson(string text) { this.text = text; }
        internal static bool TryScope(string value, out string scope)
        {
            scope = null;
            if (value.Length > 16384 || Encoding.UTF8.GetByteCount(value) > 16384) return false;
            var p = new InGameJson(value);
            p.Space();
            if (p.i == value.Length || (value[p.i] != '{' && value[p.i] != '[')) return false;
            if (!p.Value(0, out scope)) return false;
            p.Space();
            if (p.i != value.Length) return false;
            try
            {
                using (var reader = new JsonTextReader(new StringReader(value)))
                {
                    var token = JToken.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                    scope = Scope(token);
                }
                return true;
            }
            catch (JsonException) { return false; }
        }
        private static string Scope(JToken token)
        {
            if (token is JObject obj)
            {
                var parts = new SortedSet<string>(StringComparer.Ordinal);
                foreach (var property in obj.Properties()) parts.Add(JsonConvert.ToString(property.Name) + ":" + Scope(property.Value));
                return "{" + string.Join(",", parts) + "}";
            }
            if (token is JArray array)
            {
                var parts = new SortedSet<string>(StringComparer.Ordinal);
                foreach (var item in array) parts.Add(Scope(item));
                return "[" + string.Join(",", parts) + "]";
            }
            switch (token.Type)
            {
                case JTokenType.String: return "text";
                case JTokenType.Integer: case JTokenType.Float: return "number";
                case JTokenType.Boolean: return "boolean";
                default: return "null";
            }
        }
        private bool Space() { while (i < text.Length && (text[i] == ' ' || text[i] == '\n' || text[i] == '\r' || text[i] == '\t')) i++; return true; }
        private bool Value(int depth, out string scope)
        {
            scope = null;
            Space(); if (i >= text.Length || depth > 8) return false;
            char c = text[i];
            if (c == '"') { if (!String()) return false; scope = "text"; return true; }
            if (c == '{' || c == '[')
            {
                i++; Space(); char end = c == '{' ? '}' : ']';
                var parts = new SortedSet<string>(StringComparer.Ordinal);
                var keys = new HashSet<string>(StringComparer.Ordinal);
                if (Take(end)) { scope = c == '{' ? "{}" : "[]"; return true; }
                do
                {
                    string key = "";
                    if (c == '{')
                    {
                        Space(); int start = i;
                        if (!String()) return false;
                        key = text.Substring(start, i - start);
                        if (!keys.Add(key)) return false;
                        if (!Take(':')) return false;
                    }
                    if (!Value(depth + 1, out var child)) return false;
                    parts.Add(key + ":" + child);
                    Space(); if (Take(end)) { scope = c + string.Join(",", parts) + end; return true; }
                } while (Take(','));
                return false;
            }
            if (c == 't' || c == 'f') { if (!Literal(c == 't' ? "true" : "false")) return false; scope = "boolean"; return true; }
            if (c == 'n') { if (!Literal("null")) return false; scope = "null"; return true; }
            if (!Number()) return false;
            scope = "number"; return true;
        }
        private bool Take(char c) { Space(); if (i >= text.Length || text[i] != c) return false; i++; return true; }
        private bool Literal(string v) { if (i + v.Length > text.Length || string.CompareOrdinal(text, i, v, 0, v.Length) != 0) return false; i += v.Length; return true; }
        private bool String()
        {
            if (!Take('"')) return false;
            while (i < text.Length)
            {
                char c = text[i++]; if (c == '"') return true;
                if (c < 32) return false;
                if (c == '\\')
                {
                    if (i == text.Length) return false;
                    c = text[i++];
                    if (c == 'u') { for (int n = 0; n < 4; n++) if (i == text.Length || !Uri.IsHexDigit(text[i++])) return false; }
                    else if ("\"\\/bfnrt".IndexOf(c) < 0) return false;
                }
                else if (char.IsHighSurrogate(c)) { if (i == text.Length || !char.IsLowSurrogate(text[i++])) return false; }
                else if (char.IsLowSurrogate(c)) return false;
            }
            return false;
        }
        private bool Number()
        {
            if (i < text.Length && text[i] == '-') i++;
            if (i == text.Length) return false;
            if (text[i] == '0') i++;
            else { if (text[i] < '1' || text[i] > '9') return false; while (i < text.Length && text[i] >= '0' && text[i] <= '9') i++; }
            if (i < text.Length && text[i] == '.') { i++; if (!Digits()) return false; }
            if (i < text.Length && (text[i] == 'e' || text[i] == 'E')) { i++; if (i < text.Length && (text[i] == '+' || text[i] == '-')) i++; if (!Digits()) return false; }
            return true;
        }
        private bool Digits() { int start = i; while (i < text.Length && text[i] >= '0' && text[i] <= '9') i++; return i > start; }
    }
}
