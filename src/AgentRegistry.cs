using System.Windows.Media;

namespace AiDesktopPets
{
    /// <summary>
    /// Centralized metadata registry for built-in AI coding agents.
    /// Extensible architecture: community contributors adding future agents
    /// (e.g. Zcode, CodeBuddy, WorkBuddy, Doubao, Qoder, Cursor, Gemini CLI)
    /// only need to add an enum value, an entry here, a sprite in PixelArt, and a watcher/hook branch!
    /// </summary>
    public sealed class AgentDescriptor
    {
        public AgentKind Kind { get; set; }
        public string Id { get; set; }
        public string Brand { get; set; }
        public string Emoji { get; set; }
        public string ZhShort { get; set; }
        public string EnShort { get; set; }
        public Color ObsidianAura { get; set; }
        public Color SakuraAura { get; set; }
        public Color HoverBorder { get; set; }
    }

    public static class AgentRegistry
    {
        public static readonly AgentKind[] AllKinds =
        {
            AgentKind.Antigravity,
            AgentKind.Codex,
            AgentKind.Claude,
            AgentKind.DeepSeek
        };

        private static readonly AgentDescriptor[] Descriptors =
        {
            new AgentDescriptor
            {
                Kind = AgentKind.Antigravity,
                Id = "antigravity",
                Brand = "Antigravity",
                Emoji = "🐱",
                ZhShort = "紫猫",
                EnShort = "Cat",
                ObsidianAura = Color.FromRgb(162, 134, 255),
                SakuraAura   = Color.FromRgb(255, 148, 194),
                HoverBorder  = Color.FromArgb(200, 166, 146, 250)
            },
            new AgentDescriptor
            {
                Kind = AgentKind.Codex,
                Id = "codex",
                Brand = "Codex",
                Emoji = "🐉",
                ZhShort = "白龙",
                EnShort = "Dragon",
                ObsidianAura = Color.FromRgb(255, 206, 108),
                SakuraAura   = Color.FromRgb(255, 200, 150),
                HoverBorder  = Color.FromArgb(200, 255, 208, 118)
            },
            new AgentDescriptor
            {
                Kind = AgentKind.Claude,
                Id = "claude",
                Brand = "Claude Code",
                Emoji = "🦀",
                ZhShort = "小螃蟹",
                EnShort = "Crab",
                ObsidianAura = Color.FromRgb(242, 132, 94),
                SakuraAura   = Color.FromRgb(255, 156, 136),
                HoverBorder  = Color.FromArgb(200, 245, 138, 100)
            },
            new AgentDescriptor
            {
                Kind = AgentKind.DeepSeek,
                Id = "deepseek",
                Brand = "DeepSeekHarness",
                Emoji = "🐋",
                ZhShort = "蓝鲸",
                EnShort = "Whale",
                ObsidianAura = Color.FromRgb(82, 162, 255),
                SakuraAura   = Color.FromRgb(136, 208, 255),
                HoverBorder  = Color.FromArgb(200, 96, 178, 255)
            }
            // Reserved for future community adapters:
            // Zcode, CodeBuddy, WorkBuddy, Doubao, Qoder, Cursor, Gemini CLI, OpenCode
        };

        public static AgentDescriptor Get(AgentKind kind)
        {
            int idx = (int)kind;
            if (idx >= 0 && idx < Descriptors.Length) return Descriptors[idx];
            return Descriptors[0];
        }

        public static Color GetAuraColor(AgentKind kind, AuraTheme theme)
        {
            var d = Get(kind);
            return (theme == AuraTheme.SakuraMacaron) ? d.SakuraAura : d.ObsidianAura;
        }
    }
}
