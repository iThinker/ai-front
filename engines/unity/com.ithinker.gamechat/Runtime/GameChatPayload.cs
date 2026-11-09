using System;
using System.Collections.Generic;
using System.Text;

namespace IThinker.GameChat
{
    internal sealed class GameChatPayload
    {
        internal const int MaximumBodyBytes = 64 * 1024;
        internal readonly GameChatConfiguration Configuration;
        internal readonly byte[] Body;

        private GameChatPayload(GameChatConfiguration configuration, byte[] body)
        {
            Configuration = configuration;
            Body = body;
        }

        internal static GameChatPayload Create(GameChatConfiguration source,
            IReadOnlyDictionary<string, string> state)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            ValidateString(source.GameId, 128, nameof(source.GameId), true);
            ValidateString(source.DisplayName, 128, nameof(source.DisplayName), true);
            ValidateString(source.Guidance, 16384, nameof(source.Guidance));
            ValidateString(source.Locale, 35, nameof(source.Locale), true);
            if (!Enum.IsDefined(typeof(GameChatPlacement), source.Placement))
                throw new ArgumentException("Unknown UI placement.", nameof(source));
            ValidateDimension(source.Width, 280, nameof(source.Width));
            ValidateDimension(source.Height, 260, nameof(source.Height));

            var providers = source.AllowedProviders;
            if (providers == null || providers.Length == 0 || providers.Length > 5)
                throw new ArgumentException("Choose one to five available providers.", nameof(source));
            var seen = new HashSet<GameChatProvider>();
            foreach (var provider in providers)
            {
                ProviderId(provider);
                if (!seen.Add(provider))
                    throw new ArgumentException("Provider allowlist contains duplicates.", nameof(source));
            }

            var configuration = new GameChatConfiguration
            {
                GameId = source.GameId,
                DisplayName = source.DisplayName,
                Guidance = source.Guidance,
                Locale = source.Locale,
                AllowedProviders = (GameChatProvider[])providers.Clone(),
                Placement = source.Placement,
                Width = source.Width,
                Height = source.Height
            };

            var json = new StringBuilder("{\"protocolVersion\":1,\"gameId\":");
            AppendString(json, configuration.GameId);
            json.Append(",\"displayName\":");
            AppendString(json, configuration.DisplayName);
            json.Append(",\"guidance\":");
            AppendString(json, configuration.Guidance);
            json.Append(",\"allowedProviders\":[");
            for (var i = 0; i < providers.Length; i++)
            {
                if (i != 0) json.Append(',');
                AppendString(json, ProviderId(providers[i]));
            }
            json.Append("],\"locale\":");
            AppendString(json, configuration.Locale);
            json.Append(",\"state\":{");
            if (state != null)
            {
                if (state.Count > 32)
                    throw new ArgumentException("State cannot exceed 32 entries.", nameof(state));
                var count = 0;
                var keys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var entry in state)
                {
                    if (++count > 32 || !keys.Add(entry.Key))
                        throw new ArgumentException("State contains too many or duplicate entries.", nameof(state));
                    ValidateString(entry.Key, 64, "state key", true);
                    ValidateString(entry.Value, 2048, "state value");
                    if (count != 1) json.Append(',');
                    AppendString(json, entry.Key);
                    json.Append(':');
                    AppendString(json, entry.Value);
                }
            }
            json.Append("}}");
            var body = Encoding.UTF8.GetBytes(json.ToString());
            if (body.Length > MaximumBodyBytes)
                throw new ArgumentException("Encoded configuration and state exceed 64 KiB.", nameof(state));
            return new GameChatPayload(configuration, body);
        }

        internal bool Allows(GameChatProvider provider)
        {
            return Array.IndexOf(Configuration.AllowedProviders, provider) >= 0;
        }

        internal static string ProviderId(GameChatProvider provider)
        {
            switch (provider)
            {
                case GameChatProvider.ChatGpt: return "chatgpt";
                case GameChatProvider.Claude: return "claude";
                case GameChatProvider.Gemini: return "gemini";
                case GameChatProvider.Grok: return "grok";
                case GameChatProvider.DeepSeek: return "deepseek";
                default: throw new ArgumentException("Unknown provider.", nameof(provider));
            }
        }

        internal static string ProviderName(GameChatProvider provider)
        {
            ProviderId(provider);
            return provider == GameChatProvider.ChatGpt ? "ChatGPT" : provider.ToString();
        }

        internal static string Website(GameChatProvider provider)
        {
            switch (provider)
            {
                case GameChatProvider.ChatGpt: return "https://chatgpt.com/";
                case GameChatProvider.Claude: return "https://claude.ai/";
                default: throw new ArgumentException("Unknown provider.", nameof(provider));
            }
        }

        private static void ValidateString(string value, int maximum, string name, bool required = false)
        {
            if (value == null || value.Length > maximum || (required && string.IsNullOrWhiteSpace(value)))
                throw new ArgumentException($"{name} must be {(required ? "nonempty and " : "")}at most {maximum} characters.", name);
            for (var i = 0; i < value.Length; i++)
            {
                if (!char.IsSurrogate(value[i])) continue;
                if (!char.IsHighSurrogate(value[i]) || i + 1 == value.Length || !char.IsLowSurrogate(value[++i]))
                    throw new ArgumentException($"{name} contains invalid Unicode.", name);
            }
        }

        private static void ValidateDimension(float value, float minimum, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < minimum || value > 4096)
                throw new ArgumentOutOfRangeException(name, $"UI dimension must be between {minimum} and 4096 pixels.");
        }

        private static void AppendString(StringBuilder json, string value)
        {
            json.Append('"');
            foreach (var character in value)
            {
                switch (character)
                {
                    case '"': json.Append("\\\""); break;
                    case '\\': json.Append("\\\\"); break;
                    case '\b': json.Append("\\b"); break;
                    case '\f': json.Append("\\f"); break;
                    case '\n': json.Append("\\n"); break;
                    case '\r': json.Append("\\r"); break;
                    case '\t': json.Append("\\t"); break;
                    default:
                        if (character < 0x20 || char.IsSurrogate(character))
                            json.Append("\\u").Append(((int)character).ToString("x4"));
                        else
                            json.Append(character);
                        break;
                }
            }
            json.Append('"');
        }
    }
}
