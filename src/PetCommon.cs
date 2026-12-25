using System;
using System.IO;
using System.Web.Script.Serialization;

namespace AiDesktopPets
{
    public static class AppMeta
    {
        public const string Version = "2.5.0";
        public const string RepoSlug = "Polarisky/ai-desktop-pets";
        public const string ReleasesUrl = "https://github.com/Polarisky/ai-desktop-pets/releases";
    }

    public enum AgentKind
    {
        Antigravity = 0,
        Codex = 1,
        Claude = 2,
        DeepSeek = 3
    }

    public enum PetCastPreset
    {
        AutoSmart = 0,      // Dynamic Roster: shows whichever of the 4 AI agents are active (up to all 4 pets simultaneously!)
        AllFour = 1,        // Always show all 4 pets (Cat + Dragon + Crab + Whale)
        CatAndDragon = 2,   // Classic Duo: Antigravity Cat + Codex Dragon
        CrabAndDragon = 3,  // Duo: Claude Crab + Codex Dragon
        CatAndWhale = 4,    // Duo: Antigravity Cat + DeepSeek Whale
        CrabAndWhale = 5    // Duo: Claude Crab + DeepSeek Whale
    }

    public enum PetActivity
    {
        Offline = 0,
        Idle = 1,
        Thinking = 2,
        Working = 3,
        NeedsAttention = 4,
        Completed = 5
    }

    public enum DockAnchor
    {
        BottomRight = 0,
        BottomCenter = 1,
        BottomLeft = 2,
        Custom = 3,
        TopRight = 4,
        TopLeft = 5
    }

    public enum MusicBarVisibility
    {
        Auto = 0,
        Always = 1,
        HoverOnly = 2,
        Hidden = 3
    }

    public enum MusicPlayerKind
    {
        None = 0,
        SodaMusic = 1,
        NetEaseCloudMusic = 2,
        QQMusic = 3,
        Other = 4
    }

    public enum SynergyScene
    {
        BugBattle = 0,
        RocketBuild = 1,
        ObsidianAlchemy = 2,
        TokenPingPong = 3,
        SideBySideCoding = 4,
        PlayfulStacking = 5
    }

    public enum GuestKind
    {
        None = 0,
        QQPenguin = 1,
        WeChatBubble = 2
    }

    public enum AccessoryStyle
    {
        None = 0,
        PinkBow = 1,          // 🎀 樱花粉蝴蝶结
        SproutFlower = 2,     // 🌸 头顶嫩芽小花
        MiniCrown = 3,        // 👑 迷你小皇冠
        CatEarHeadphones = 4  // 🎧 萌宠耳麦
    }

    public enum AuraTheme
    {
        ObsidianClassic = 0,  // ✨ 黑曜紫金
        SakuraMacaron = 1     // 🌸 樱花马卡龙
    }

    public enum SnackKind
    {
        None = 0,
        Strawberry = 1,       // 🍓 甜草莓
        MilkTea = 2,          // 🧋 珍珠奶茶
        DriedFish = 3         // 🐟 小鱼干
    }

    public class PetEventPayload
    {
        public string source { get; set; }
        public string eventName { get; set; }
        public string sessionId { get; set; }
        public string toolName { get; set; }
        public string detail { get; set; }
        public bool hasError { get; set; }
        public long timestampMs { get; set; }
    }

    public class AgentSnapshot
    {
        public AgentKind Kind { get; set; }
        public PetActivity Activity { get; set; }
        public bool ProcessRunning { get; set; }
        public int ActiveSessions { get; set; }
        public string CurrentTool { get; set; }
        public string LastEventLabel { get; set; }
        public DateTime LastUpdateUtc { get; set; }
        public string Channel { get; set; }

        public bool IsBusy
        {
            get
            {
                return Activity == PetActivity.Thinking ||
                       Activity == PetActivity.Working ||
                       Activity == PetActivity.NeedsAttention;
            }
        }
    }

    public class MusicSnapshot
    {
        public bool IsAppRunning { get; set; }
        public bool HasSession { get; set; }
        public bool IsPlaying { get; set; }
        public MusicPlayerKind PlayerKind { get; set; }
        public string AppName { get; set; }
        public string Title { get; set; }
        public string Artist { get; set; }

        public string DisplayTrack
        {
            get
            {
                string label = string.IsNullOrWhiteSpace(AppName) ? L10n.T("音乐", "Music") : AppName;
                if (!HasSession || string.IsNullOrWhiteSpace(Title))
                {
                    return label + " · " + L10n.T("点击播放", "Click to play");
                }
                if (string.IsNullOrWhiteSpace(Artist)) return Title.Trim();
                return Title.Trim() + " - " + Artist.Trim();
            }
        }
    }

    public class GuestSnapshot
    {
        public GuestKind ActiveGuest { get; set; }
        public bool IsLeaving { get; set; }
        public double DwellSeconds { get; set; }
        public string SourceLabel { get; set; }
    }

    public class DailyStats
    {
        public string DateKey { get; set; }
        public double AgyWorkSeconds { get; set; }
        public double CodexWorkSeconds { get; set; }
        public double ClaudeWorkSeconds { get; set; }
        public double DeepSeekWorkSeconds { get; set; }
        public double DualSynergySeconds { get; set; }
        public int AgyCompletedCount { get; set; }
        public int CodexCompletedCount { get; set; }
        public int ClaudeCompletedCount { get; set; }
        public int DeepSeekCompletedCount { get; set; }
        public int BugsDefeated { get; set; }
        public int RocketsLaunched { get; set; }
        public int HeadPats { get; set; }
        public int SnacksFed { get; set; }

        private DateTime _lastSaveUtc = DateTime.UtcNow;

        public DailyStats()
        {
            DateKey = DateTime.Now.ToString("yyyy-MM-dd");
        }

        private static string StatsPath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "AiDesktopPets");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return Path.Combine(dir, "daily_stats.json");
            }
        }

        public void EnsureToday()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (DateKey != today)
            {
                DateKey = today;
                AgyWorkSeconds = 0;
                CodexWorkSeconds = 0;
                ClaudeWorkSeconds = 0;
                DeepSeekWorkSeconds = 0;
                DualSynergySeconds = 0;
                AgyCompletedCount = 0;
                CodexCompletedCount = 0;
                ClaudeCompletedCount = 0;
                DeepSeekCompletedCount = 0;
                BugsDefeated = 0;
                RocketsLaunched = 0;
                HeadPats = 0;
                SnacksFed = 0;
            }
        }

        public static DailyStats Load()
        {
            try
            {
                string path = StatsPath;
                if (File.Exists(path))
                {
                    var loaded = new JavaScriptSerializer().Deserialize<DailyStats>(File.ReadAllText(path));
                    if (loaded != null)
                    {
                        loaded.EnsureToday();
                        return loaded;
                    }
                }
            }
            catch { }
            return new DailyStats();
        }

        public void SaveIfDue(bool force = false)
        {
            if (!force && (DateTime.UtcNow - _lastSaveUtc).TotalSeconds < 30.0) return;
            _lastSaveUtc = DateTime.UtcNow;
            try
            {
                string path = StatsPath;
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, new JavaScriptSerializer().Serialize(this));
                File.Copy(tmp, path, true);
                File.Delete(tmp);
            }
            catch { }
        }
    }

    public class AppSettings
    {
        public int SettingsVersion { get; set; }
        public int PixelScale { get; set; }
        public bool Topmost { get; set; }
        public bool ClickThrough { get; set; }
        public bool ShowAura { get; set; }
        public int AuraThemeMode { get; set; }          // AuraTheme
        public int AccessoryMode { get; set; }          // AccessoryStyle
        public bool ShowStatusBadges { get; set; }
        public bool EnableMusicDance { get; set; }
        public bool AllowAnyMediaPlayer { get; set; }   // false = Native Soda + NetEase + QQMusic; true = also browser/Spotify
        public int MusicBarMode { get; set; }           // MusicBarVisibility
        public bool MusicBarCollapsed { get; set; }
        public int EnabledSynergyMask { get; set; }     // Bitmask for 6 SynergyScene values
        public bool SoloCompanionMode { get; set; }     // When only 1 AI agent is installed (e.g. Codex-only), partner cheers & teams up!
        public int GuestTriggerSeconds { get; set; }    // QQ/WeChat dwell trigger (default 15s, 0 = off)
        public bool AutoHideFullscreen { get; set; }    // Pause & hide during fullscreen games/movies/presentations!
        public int HealthRemindMinutes { get; set; }    // Gentle drink-water/stretch reminder (default 45 min, 0 = off)
        public bool EnablePomodoro { get; set; }        // Optional mini pixel Pomodoro focus badge (25m / HealthRemindMinutes)
        public int LanguageMode { get; set; }           // AppLanguage: Auto=0, ZhCn=1, EnUs=2
        public int CastMode { get; set; }               // PetCastPreset: AutoSmart=0, Cat+Dragon=1, Crab+Dragon=2, Cat+Crab=3
        public int AnchorMode { get; set; }             // DockAnchor
        public double CustomLeft { get; set; }
        public double CustomTop { get; set; }
        public int MonitorIndex { get; set; }
        public int UdpPort { get; set; }

        public AppSettings()
        {
            SettingsVersion = 2;
            PixelScale = 4;
            Topmost = true;
            ClickThrough = false;
            ShowAura = true;
            AuraThemeMode = (int)AuraTheme.ObsidianClassic;
            AccessoryMode = (int)AccessoryStyle.None;
            ShowStatusBadges = true;
            EnableMusicDance = true;
            AllowAnyMediaPlayer = false;
            MusicBarMode = (int)MusicBarVisibility.Auto;
            MusicBarCollapsed = false;
            EnabledSynergyMask = 63;
            SoloCompanionMode = false;
            GuestTriggerSeconds = 15;
            AutoHideFullscreen = true;
            HealthRemindMinutes = 45;
            EnablePomodoro = false;
            LanguageMode = (int)AppLanguage.Auto;
            CastMode = (int)PetCastPreset.AutoSmart;
            AnchorMode = (int)DockAnchor.BottomRight;
            CustomLeft = double.NaN;
            CustomTop = double.NaN;
            MonitorIndex = -1;
            UdpPort = 47831;
        }

        public bool IsSceneEnabled(SynergyScene scene)
        {
            int bit = 1 << (int)scene;
            return (EnabledSynergyMask & bit) != 0;
        }

        public void ToggleScene(SynergyScene scene)
        {
            int bit = 1 << (int)scene;
            int next = EnabledSynergyMask ^ bit;
            if (next != 0) EnabledSynergyMask = next;
        }

        private static string SettingsPath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "AiDesktopPets");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return Path.Combine(dir, "settings.json");
            }
        }

        public static AppSettings Load()
        {
            try
            {
                string path = SettingsPath;
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    var serializer = new JavaScriptSerializer();
                    var loaded = serializer.Deserialize<AppSettings>(json);
                    if (loaded != null)
                    {
                        if (loaded.PixelScale < 2 || loaded.PixelScale > 6) loaded.PixelScale = 4;
                        if (loaded.UdpPort <= 1024 || loaded.UdpPort > 65535) loaded.UdpPort = 47831;
                        if (loaded.MusicBarMode < 0 || loaded.MusicBarMode > 3) loaded.MusicBarMode = (int)MusicBarVisibility.Auto;
                        if (loaded.EnabledSynergyMask <= 0 || loaded.EnabledSynergyMask > 63) loaded.EnabledSynergyMask = 63;
                        if (loaded.GuestTriggerSeconds < 0 || loaded.GuestTriggerSeconds > 300) loaded.GuestTriggerSeconds = 15;
                        if (loaded.HealthRemindMinutes < 0 || loaded.HealthRemindMinutes > 240) loaded.HealthRemindMinutes = 45;
                        if (loaded.AccessoryMode < 0 || loaded.AccessoryMode > 4) loaded.AccessoryMode = 0;
                        if (loaded.AuraThemeMode < 0 || loaded.AuraThemeMode > 1) loaded.AuraThemeMode = 0;
                        if (loaded.LanguageMode < 0 || loaded.LanguageMode > 2) loaded.LanguageMode = 0;
                        if (loaded.CastMode < 0 || loaded.CastMode > 5) loaded.CastMode = 0;
                        // v2.5 migration: switch default to strict 1-AI -> 1-pet, N-AIs -> N-pets dynamic stage
                        bool hasVersionField = json.IndexOf("\"SettingsVersion\"", StringComparison.OrdinalIgnoreCase) >= 0;
                        if (!hasVersionField || loaded.SettingsVersion < 2)
                        {
                            loaded.SoloCompanionMode = false;
                            loaded.SettingsVersion = 2;
                            loaded.Save();
                        }
                        return loaded;
                    }
                }
            }
            catch { }
            return new AppSettings();
        }

        public void Save()
        {
            try
            {
                string path = SettingsPath;
                string tmp = path + ".tmp";
                var serializer = new JavaScriptSerializer();
                File.WriteAllText(tmp, serializer.Serialize(this));
                File.Copy(tmp, path, true);
                File.Delete(tmp);
            }
            catch { }
        }
    }
}
