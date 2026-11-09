using System.Collections.Generic;

namespace IThinker.GameChat
{
    /// <summary>The account providers exposed by the preview.</summary>
    public enum GameChatProvider
    {
        ChatGpt,
        Claude,
        Gemini,
        Grok,
        DeepSeek,
        Muse
    }

    /// <summary>The screen anchor for the launcher's default UI.</summary>
    public enum GameChatPlacement
    {
        BottomRight,
        BottomLeft,
        TopRight,
        TopLeft,
        Center
    }

    /// <summary>
    /// Runtime settings copied by GameChatLauncher.Configure. Changing this object afterward
    /// has no effect until Configure is called again. Locale is forwarded to the companion;
    /// the development launcher's labels are currently English.
    /// </summary>
    public sealed class GameChatConfiguration
    {
        public string GameId { get; set; } = "example.game";
        public string DisplayName { get; set; } = "My Game";
        public string Guidance { get; set; } = "";
        public GameChatProvider[] AllowedProviders { get; set; } =
            new[] { GameChatProvider.ChatGpt, GameChatProvider.Claude };
        public string Locale { get; set; } = "en";
        public GameChatPlacement Placement { get; set; } = GameChatPlacement.BottomRight;
        public float Width { get; set; } = 360;
        public float Height { get; set; } = 340;
    }

    /// <summary>
    /// Supplies a read-only snapshot on the Unity main thread when Configure, RefreshState,
    /// or OpenChat is called. Return only information the player may share. At most 32 entries
    /// are accepted, with keys of 1–64 and values of 0–2048 characters. No tools are executed.
    /// </summary>
    public interface IGameStateProvider
    {
        IReadOnlyDictionary<string, string> CaptureSnapshot();
    }
}
