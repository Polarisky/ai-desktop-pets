using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace AiDesktopPets
{
    public class PixelParticle
    {
        public double X;
        public double Y;
        public double Vx;
        public double Vy;
        public double Life;
        public double MaxLife;
        public string Kind;   // "dot", "heart", "star", "bolt", "note1", "note2", "text"
        public string Text;
        public Color Color;
        public double Size;
    }

    public enum MusicButtonHit
    {
        None = 0,
        Body = 1,
        Prev = 2,
        PlayPause = 3,
        Next = 4,
        Collapse = 5,
        MiniCube = 6
    }

    /// <summary>
    /// Orchestrates Antigravity Purple Cat, Codex White Dragon, 6-scene SynergyTheatre,
    /// Smart Solo Co-Pilot Companion mode, Interactive Snack Feeding, Wardrobe Accessories,
    /// Aura Themes, QQ/WeChat foreground guest companions, dancing animations, and the dynamic Music widget!
    /// </summary>
    public class StageEngine
    {
        public PetEntity Cat { get; private set; }
        public PetEntity Dragon { get; private set; }
        public SynergyTheatre Theatre { get; private set; }
        public double StageWidth { get; private set; }
        public double StageHeight { get; private set; }
        public double FloorY { get; private set; }
        public double AnimTime { get; private set; }
        public bool IsDualSynergy { get; private set; }
        public bool IsSoloCompanionActive { get; private set; }
        public bool IsStackingNow { get; private set; }
        public bool IsMusicDancing { get; private set; }
        public bool IsFeedingSnack { get { return _activeSnack != SnackKind.None; } }

        // Music bar & collapsed pixel note cube geometry
        public Rect MusicBarRect { get; private set; }
        public Rect PrevBtnRect { get; private set; }
        public Rect PlayBtnRect { get; private set; }
        public Rect NextBtnRect { get; private set; }
        public Rect CollapseBtnRect { get; private set; }
        public Rect MiniMusicRect { get; private set; }
        public MusicButtonHit HoveredMusicBtn { get; set; }

        // Smart Solo Co-Pilot Companion state
        private double _soloBusyElapsed;
        private double _soloCheerTimer;
        private int _soloCheerCount;
        private bool _wasSoloCompleted;

        // Interactive Snack Feeding state
        private const double SnackDropDuration = 0.42;
        private const double SnackTotalDuration = 3.4;
        private SnackKind _activeSnack = SnackKind.None;
        private double _snackTimer;
        private double _snackCrumbTimer;
        private int _lastSnackBiteStage = -1;

        // Cached active aura theme for helper bursts triggered outside Update/Render
        private AuraTheme _currentTheme = AuraTheme.ObsidianClassic;

        // Guest companion (QQ Penguin / WeChat Green Bubble) visual state
        private GuestKind _renderedGuest = GuestKind.None;
        private double _guestPresence; // 0 = offstage, 1 = fully onstage
        private double _guestX;
        private double _guestInteractTimer;
        private bool _guestLeaving;

        private double _particleEmitTimer;
        private double _musicNoteTimer;
        private double _sleepParticleTimer;
        private const int MaxParticles = 48;
        private readonly List<PixelParticle> _particles = new List<PixelParticle>(64);
        private readonly Random _rng = new Random();

        // Cached typography & clip geometry to eliminate per-frame WPF allocations!
        private RectangleGeometry _trackClipGeo;
        private string _cachedTrackText;
        private bool _cachedTrackPlaying;
        private FormattedText _cachedTrackFt;
        private readonly Dictionary<string, FormattedText> _particleTextCache = new Dictionary<string, FormattedText>();

        // Gentle floating Health / Stretch / Late-Night reminder toast banner + Mini Pomodoro pill
        private string _bannerText;
        private double _bannerTimer;
        private FormattedText _bannerFt;
        public int PomodoroRemainingSeconds { get; set; }
        private string _cachedPomoText;
        private FormattedText _cachedPomoFt;

        private AgentSnapshot _agySnap = new AgentSnapshot { Kind = AgentKind.Antigravity, Activity = PetActivity.Idle };
        private AgentSnapshot _codexSnap = new AgentSnapshot { Kind = AgentKind.Codex, Activity = PetActivity.Idle };
        private MusicSnapshot _musicSnap = new MusicSnapshot { AppName = "汽水音乐", PlayerKind = MusicPlayerKind.SodaMusic };
        private GuestSnapshot _guestSnap = new GuestSnapshot { ActiveGuest = GuestKind.None };

        // Aura theme palettes
        private static readonly Color ObsidianCatAura    = Color.FromRgb(162, 134, 255); // #A286FF
        private static readonly Color ObsidianDragonAura = Color.FromRgb(255, 206, 108); // #FFCE6C
        private static readonly Color ObsidianCrabAura   = Color.FromRgb(242, 132, 94);  // #F2845E
        private static readonly Color ObsidianAccent     = Color.FromRgb(94, 234, 212);  // #5EEAD4

        private static readonly Color SakuraCatAura      = Color.FromRgb(255, 148, 194); // #FF94C2
        private static readonly Color SakuraDragonAura   = Color.FromRgb(255, 200, 150); // #FFC896
        private static readonly Color SakuraCrabAura     = Color.FromRgb(255, 156, 136); // #FF9C88
        private static readonly Color SakuraAccent       = Color.FromRgb(148, 242, 220); // #94F2DC

        private static readonly Color AlertAura          = Color.FromRgb(255, 118, 96);

        // Dynamic music player accent colors
        private static readonly Color NetEaseRed         = Color.FromRgb(255, 107, 129); // #FF6B81
        private static readonly Color QQMusicEmerald     = Color.FromRgb(49, 194, 124);  // #31C27C
        private static readonly Color SodaMint           = Color.FromRgb(94, 234, 212);  // #5EEAD4

        private static readonly Color SnackHeartPink     = Color.FromRgb(255, 138, 186);
        private static readonly Color SnackTextPink      = Color.FromRgb(255, 182, 216);

        private static readonly Typeface PixelTypeface = new Typeface(
            new FontFamily("Consolas, Segoe UI"),
            FontStyles.Normal,
            FontWeights.Bold,
            FontStretches.Normal);

        private static readonly Typeface TrackTypeface = new Typeface(
            new FontFamily("Microsoft YaHei UI, Segoe UI"),
            FontStyles.Normal,
            FontWeights.Medium,
            FontStretches.Normal);

        public static Color GetAuraColorFor(AgentKind kind, AuraTheme theme)
        {
            switch (kind)
            {
                case AgentKind.Antigravity: return (theme == AuraTheme.SakuraMacaron) ? SakuraCatAura : ObsidianCatAura;
                case AgentKind.Claude:      return (theme == AuraTheme.SakuraMacaron) ? SakuraCrabAura : ObsidianCrabAura;
                case AgentKind.Codex:
                default:                    return (theme == AuraTheme.SakuraMacaron) ? SakuraDragonAura : ObsidianDragonAura;
            }
        }

        public static Color GetCatAuraColor(AuraTheme theme)
        {
            return (theme == AuraTheme.SakuraMacaron) ? SakuraCatAura : ObsidianCatAura;
        }

        public static Color GetDragonAuraColor(AuraTheme theme)
        {
            return (theme == AuraTheme.SakuraMacaron) ? SakuraDragonAura : ObsidianDragonAura;
        }

        public static Color GetThemeAccentColor(AuraTheme theme)
        {
            return (theme == AuraTheme.SakuraMacaron) ? SakuraAccent : ObsidianAccent;
        }

        public Color GetMusicAccentColor()
        {
            if (_musicSnap == null) return SodaMint;
            switch (_musicSnap.PlayerKind)
            {
                case MusicPlayerKind.NetEaseCloudMusic:
                    return NetEaseRed;
                case MusicPlayerKind.QQMusic:
                    return QQMusicEmerald;
                case MusicPlayerKind.SodaMusic:
                default:
                    return SodaMint;
            }
        }

        public StageEngine(int pixelScale)
        {
            Theatre = new SynergyTheatre();
            ResizeForScale(pixelScale, true);
        }

        public void ResizeForScale(int pixelScale, bool resetPositions)
        {
            double s = pixelScale;
            // Generous symmetrical stage for Bug Battle flanks, Guest visits, and collapsible music bar
            StageWidth = Math.Max(268.0, Math.Round(72.0 * s));
            double petAreaH = Math.Round(31.0 * s);
            double barReserve = 34.0;
            StageHeight = petAreaH + barReserve;
            FloorY = petAreaH - Math.Round(2.5 * s);

            // Expanded Obsidian music bar right below pets
            double barW = Math.Min(StageWidth - 12.0, Math.Max(240.0, StageWidth * 0.90));
            double barH = 26.0;
            double barX = Math.Round((StageWidth - barW) * 0.5);
            double barY = Math.Round(FloorY + 6.0);
            MusicBarRect = new Rect(barX, barY, Math.Round(barW), barH);

            double btnW = 20.0;
            double btnH = 20.0;
            double btnY = barY + 3.0;
            double rightEdge = barX + barW - 4.0;
            CollapseBtnRect = new Rect(rightEdge - 18.0, btnY, 18.0, btnH);
            NextBtnRect     = new Rect(CollapseBtnRect.Left - btnW - 2.0, btnY, btnW, btnH);
            PlayBtnRect     = new Rect(NextBtnRect.Left - btnW - 2.0, btnY, btnW, btnH);
            PrevBtnRect     = new Rect(PlayBtnRect.Left - btnW - 2.0, btnY, btnW, btnH);

            // Collapsed compact Pixel Music-Note Cube tucked cleanly at bottom-right beside pets!
            MiniMusicRect = new Rect(Math.Round(barX + barW - 25.0), Math.Round(barY + 1.0), 24.0, 24.0);

            // Pre-freeze track title clip rect so RenderMusicBar allocates zero geometries per frame!
            double textLeft = MusicBarRect.Left + 23.0;
            double textMaxW = Math.Max(30.0, PrevBtnRect.Left - textLeft - 4.0);
            _trackClipGeo = new RectangleGeometry(new Rect(textLeft, MusicBarRect.Top + 2.0, textMaxW, MusicBarRect.Height - 4.0));
            _trackClipGeo.Freeze();

            if (resetPositions || Cat == null || Dragon == null)
            {
                Cat = new PetEntity(AgentKind.Antigravity, StageWidth * 0.28, 101, 0);
                Dragon = new PetEntity(AgentKind.Codex, StageWidth * 0.72, 202, 1);
                _guestX = StageWidth * 0.5;
            }
            else
            {
                EnforceLaneBounds(s);
            }
        }

        public void ApplySnapshots(AgentSnapshot leftSnap, AgentSnapshot rightSnap, MusicSnapshot music, GuestSnapshot guest)
        {
            _agySnap = leftSnap ?? new AgentSnapshot { Kind = AgentKind.Antigravity, Activity = PetActivity.Offline };
            _codexSnap = rightSnap ?? new AgentSnapshot { Kind = AgentKind.Codex, Activity = PetActivity.Offline };
            if (Cat != null) Cat.SetKind(_agySnap.Kind);
            if (Dragon != null) Dragon.SetKind(_codexSnap.Kind);
            _musicSnap = music ?? new MusicSnapshot { AppName = L10n.T("音乐", "Music"), PlayerKind = MusicPlayerKind.SodaMusic };
            _guestSnap = guest ?? new GuestSnapshot { ActiveGuest = GuestKind.None };
        }

        /// <summary>
        /// Music module (either expanded bar OR collapsed pixel note cube) is shown ONLY when Soda Music is open
        /// (unless user explicitly chose Always visible in menu). Closing Soda Music automatically hides it!
        /// </summary>
        public bool ShouldShowMusicWidget(AppSettings settings, bool isHoveringStage)
        {
            var mode = (MusicBarVisibility)settings.MusicBarMode;
            if (mode == MusicBarVisibility.Hidden) return false;
            if (mode == MusicBarVisibility.Always) return true;
            if (!_musicSnap.IsAppRunning) return false; // Auto-hide completely when 汽水音乐 is closed!
            if (mode == MusicBarVisibility.HoverOnly) return isHoveringStage;
            return true;
        }

        public MusicButtonHit HitTestMusicWidget(Point local, AppSettings settings, bool isHoveringStage)
        {
            if (!ShouldShowMusicWidget(settings, isHoveringStage)) return MusicButtonHit.None;

            if (settings.MusicBarCollapsed)
            {
                return MiniMusicRect.Contains(local) ? MusicButtonHit.MiniCube : MusicButtonHit.None;
            }

            if (!MusicBarRect.Contains(local)) return MusicButtonHit.None;
            if (CollapseBtnRect.Contains(local)) return MusicButtonHit.Collapse;
            if (PrevBtnRect.Contains(local)) return MusicButtonHit.Prev;
            if (PlayBtnRect.Contains(local)) return MusicButtonHit.PlayPause;
            if (NextBtnRect.Contains(local)) return MusicButtonHit.Next;
            return MusicButtonHit.Body;
        }

        public Rect GetGuestHitBounds(double s)
        {
            if (_renderedGuest == GuestKind.None || _guestPresence < 0.2) return Rect.Empty;
            double w = 12.0 * s;
            double h = 11.0 * s;
            return new Rect(_guestX - w * 0.5, FloorY - h, w, h);
        }

        public void OnGuestClicked(double s)
        {
            if (_renderedGuest == GuestKind.None) return;
            Color c = (_renderedGuest == GuestKind.QQPenguin)
                ? Color.FromRgb(255, 118, 126)
                : Color.FromRgb(64, 224, 134);
            SpawnBurst(_guestX, FloorY - 10.0 * s, "heart", c, 4);
            Cat.TriggerSquash(1.16);
            Dragon.TriggerSquash(1.16);
        }

        public void TriggerTrackSwitchCelebration(int pixelScale)
        {
            double s = pixelScale;
            Cat.Jump(125.0);
            Dragon.Jump(125.0);
            SpawnBurst(Cat.X, FloorY - Cat.Elevation - 10.0 * s, "note1", GetMusicAccentColor(), 3);
            SpawnBurst(Dragon.X, FloorY - Dragon.Elevation - 10.0 * s, "note2", GetDragonAuraColor(_currentTheme), 3);
        }

        public void FeedSnack(SnackKind kind, int pixelScale)
        {
            if (kind == SnackKind.None) return;
            double s = pixelScale;
            _activeSnack = kind;
            _snackTimer = 0;
            _snackCrumbTimer = 0;
            _lastSnackBiteStage = 0;

            double midX = StageWidth * 0.5;
            SpawnBurst(midX, FloorY - 12.0 * s, "star", GetThemeAccentColor(_currentTheme), 3);
            if (!IsDualSynergy)
            {
                if (!Cat.IsDragged) Cat.OnClicked();
                if (!Dragon.IsDragged) Dragon.OnClicked();
            }
        }

        public bool IsHighMotion
        {
            get
            {
                return IsDualSynergy || IsMusicDancing || IsFeedingSnack || _soloBusyElapsed > 0.0 || _guestPresence > 0.01 ||
                       Cat.Activity == PetActivity.Working || Dragon.Activity == PetActivity.Working ||
                       Cat.Activity == PetActivity.NeedsAttention || Dragon.Activity == PetActivity.NeedsAttention ||
                       Cat.Activity == PetActivity.Completed || Dragon.Activity == PetActivity.Completed ||
                       Cat.Elevation > 0.5 || Dragon.Elevation > 0.5 ||
                       Cat.IsDragged || Dragon.IsDragged ||
                       Cat.HappyTimer > 0 || Dragon.HappyTimer > 0 ||
                       _particles.Count > 0;
            }
        }

        public bool IsQuietIdle
        {
            get
            {
                return !IsDualSynergy && !IsMusicDancing && !IsFeedingSnack && _guestPresence <= 0.01 &&
                       (Cat.Activity == PetActivity.Idle || Cat.Activity == PetActivity.Offline) &&
                       (Dragon.Activity == PetActivity.Idle || Dragon.Activity == PetActivity.Offline) &&
                       Cat.IsLoafing && Dragon.IsLoafing &&
                       Cat.HappyTimer <= 0 && Dragon.HappyTimer <= 0 &&
                       !Cat.IsDragged && !Dragon.IsDragged;
            }
        }

        public void ShowBanner(string text, double durationSec)
        {
            _bannerText = text;
            _bannerTimer = durationSec;
            _bannerFt = null;
        }

        public bool HasActiveBanner { get { return _bannerTimer > 0 && !string.IsNullOrEmpty(_bannerText); } }

        public void DismissBanner()
        {
            _bannerTimer = 0;
            _bannerText = null;
            _bannerFt = null;
        }

        public void TriggerDoubleClickTrick(PetEntity pet, int pixelScale)
        {
            double s = pixelScale;
            Color petCol = GetAuraColorFor(pet.Kind, _currentTheme);
            Color accentCol = GetThemeAccentColor(_currentTheme);

            pet.OnClicked();
            pet.Jump(185.0);
            if (pet.Kind == AgentKind.Antigravity)
            {
                // Starlight firework burst!
                SpawnBurst(pet.X, FloorY - pet.Elevation - 12.0 * s, "star", petCol, 5);
                SpawnBurst(pet.X, FloorY - pet.Elevation - 10.0 * s, "star", accentCol, 4);
                Color catTextCol = (_currentTheme == AuraTheme.SakuraMacaron)
                    ? Color.FromRgb(255, 206, 228)
                    : Color.FromRgb(220, 206, 255);
                EmitTheatreParticle(pet.X, FloorY - pet.Elevation - 14.0 * s, "text", L10n.T("✨ 喵!", "✨ Meow!"), catTextCol, Math.Max(10.0, s * 2.5));
            }
            else if (pet.Kind == AgentKind.Claude)
            {
                // Snappy terracotta-coral crab claw sparks!
                SpawnBurst(pet.X, FloorY - pet.Elevation - 12.0 * s, "star", petCol, 5);
                SpawnBurst(pet.X, FloorY - pet.Elevation - 9.0 * s, "dot", Color.FromRgb(255, 214, 152), 5);
                EmitTheatreParticle(pet.X, FloorY - pet.Elevation - 14.0 * s, "text", L10n.T("🦀 咔嚓!", "🦀 Snip!"), Color.FromRgb(255, 190, 152), Math.Max(10.0, s * 2.5));
            }
            else
            {
                // Adorable mini dragon flame puff!
                int dir = pet.FacingRight ? 1 : -1;
                for (int i = 0; i < 6; i++)
                {
                    AddParticle(new PixelParticle
                    {
                        X = pet.X + dir * (5.0 + i * 1.4) * s,
                        Y = FloorY - pet.Elevation - 5.5 * s + (_rng.NextDouble() - 0.5) * 8.0,
                        Vx = dir * (48.0 + _rng.NextDouble() * 32.0),
                        Vy = -14.0 - _rng.NextDouble() * 18.0,
                        MaxLife = 0.65,
                        Kind = (i % 2 == 0) ? "star" : "dot",
                        Color = (i % 2 == 0) ? petCol : Color.FromRgb(255, 118, 72),
                        Size = Math.Max(2.0, s * 0.55)
                    });
                }
                EmitTheatreParticle(pet.X, FloorY - pet.Elevation - 14.0 * s, "text", L10n.T("🔥 嗷!", "🔥 Roar!"), petCol, Math.Max(10.0, s * 2.5));
            }
        }

        private void AddParticle(PixelParticle p)
        {
            if (_particles.Count >= MaxParticles)
            {
                _particles.RemoveAt(0);
            }
            _particles.Add(p);
        }

        public void SpawnBurst(double x, double y, string kind, Color color, int count)
        {
            for (int i = 0; i < count; i++)
            {
                AddParticle(new PixelParticle
                {
                    X = x + (_rng.NextDouble() - 0.5) * 26.0,
                    Y = y + (_rng.NextDouble() - 0.5) * 10.0,
                    Vx = (_rng.NextDouble() - 0.5) * 44.0,
                    Vy = -32.0 - _rng.NextDouble() * 48.0,
                    Life = 0,
                    MaxLife = 0.78 + _rng.NextDouble() * 0.55,
                    Kind = kind,
                    Color = color,
                    Size = 2.1
                });
            }
        }

        private void EmitTheatreParticle(double x, double y, string kind, string text, Color color, double size)
        {
            AddParticle(new PixelParticle
            {
                X = x + (_rng.NextDouble() - 0.5) * 10.0,
                Y = y,
                Vx = (_rng.NextDouble() - 0.5) * 34.0,
                Vy = (kind == "text") ? -24.0 : (-28.0 - _rng.NextDouble() * 26.0),
                Life = 0,
                MaxLife = (kind == "text") ? 0.95 : 0.75,
                Kind = kind,
                Text = text,
                Color = color,
                Size = size
            });
        }

        public void Update(double dt, AppSettings settings)
        {
            AnimTime += dt;
            _currentTheme = (AuraTheme)settings.AuraThemeMode;
            Color catCol = GetAuraColorFor(Cat.Kind, _currentTheme);
            Color dragonCol = GetAuraColorFor(Dragon.Kind, _currentTheme);
            Color accentCol = GetThemeAccentColor(_currentTheme);

            if (_bannerTimer > 0)
            {
                _bannerTimer -= dt;
                if (_bannerTimer <= 0) DismissBanner();
            }
            double s = settings.PixelScale;
            double minX = 9.5 * s;
            double maxX = StageWidth - 9.5 * s;
            double midX = StageWidth * 0.5;

            double minHalfGap = 9.5 * s;
            double catLaneMin = minX;
            double catLaneMax = Math.Max(minX + 4.0, midX - minHalfGap);
            double dragonLaneMin = Math.Min(maxX - 4.0, midX + minHalfGap);
            double dragonLaneMax = maxX;

            // Smart Solo Co-Pilot Companion Mode:
            // Active ONLY when exactly ONE agent is running (not DemoMode, not both running, not both offline).
            bool isDemo = string.Equals(_agySnap.Channel, "Demo", StringComparison.OrdinalIgnoreCase) ||
                          string.Equals(_codexSnap.Channel, "Demo", StringComparison.OrdinalIgnoreCase);
            bool soloMode = settings.SoloCompanionMode && !isDemo && (_agySnap.ProcessRunning ^ _codexSnap.ProcessRunning);
            IsSoloCompanionActive = soloMode;

            bool codexOnly = soloMode && _codexSnap.ProcessRunning && !_agySnap.ProcessRunning;
            bool agyOnly   = soloMode && _agySnap.ProcessRunning && !_codexSnap.ProcessRunning;
            AgentSnapshot liveSnap = codexOnly ? _codexSnap : _agySnap;

            PetActivity effectiveCatAct = _agySnap.Activity;
            PetActivity effectiveDragonAct = _codexSnap.Activity;
            string effectiveCatTool = _agySnap.CurrentTool;
            string effectiveDragonTool = _codexSnap.CurrentTool;

            bool effectiveBothBusy;
            if (soloMode)
            {
                if (liveSnap.IsBusy)
                {
                    if (!Cat.IsDragged && !Dragon.IsDragged)
                    {
                        if (_soloBusyElapsed <= 0.0001)
                        {
                            // First cheer lands quickly (~0.65s) once solo work begins
                            _soloCheerTimer = 1.2;
                            _soloCheerCount = 0;
                        }
                        _soloBusyElapsed += dt;
                    }
                }
                else
                {
                    _soloBusyElapsed = 0;
                    _soloCheerTimer = 0;
                    _soloCheerCount = 0;
                }

                bool soloSynergy = liveSnap.IsBusy && _soloBusyElapsed >= 5.5;
                effectiveBothBusy = soloSynergy && !Cat.IsDragged && !Dragon.IsDragged;

                if (codexOnly)
                {
                    if (soloSynergy)
                    {
                        effectiveCatAct = PetActivity.Working;
                    }
                    else if (_codexSnap.Activity == PetActivity.Completed)
                    {
                        effectiveCatAct = PetActivity.Completed;
                    }
                    else
                    {
                        // Keep Cat awake & bright (Idle instead of dim Offline), never dull!
                        effectiveCatAct = PetActivity.Idle;
                    }
                    effectiveCatTool = "";
                }
                else if (agyOnly)
                {
                    if (soloSynergy)
                    {
                        effectiveDragonAct = PetActivity.Working;
                    }
                    else if (_agySnap.Activity == PetActivity.Completed)
                    {
                        effectiveDragonAct = PetActivity.Completed;
                    }
                    else
                    {
                        // Keep Dragon awake & bright (Idle instead of dim Offline), never dull!
                        effectiveDragonAct = PetActivity.Idle;
                    }
                    effectiveDragonTool = "";
                }

                // When the single live agent enters Completed, burst celebratory stars on BOTH pets!
                if (liveSnap.Activity == PetActivity.Completed)
                {
                    if (!_wasSoloCompleted)
                    {
                        _wasSoloCompleted = true;
                        SpawnBurst(Cat.X, FloorY - Cat.Elevation - 10.5 * s, "star", catCol, 5);
                        SpawnBurst(Dragon.X, FloorY - Dragon.Elevation - 10.5 * s, "star", dragonCol, 5);
                    }
                }
                else
                {
                    _wasSoloCompleted = false;
                }
            }
            else
            {
                _soloBusyElapsed = 0;
                _soloCheerTimer = 0;
                _soloCheerCount = 0;
                _wasSoloCompleted = false;
                // Strict 1-to-1 independent mapping when both agents are running or both offline
                effectiveBothBusy = _agySnap.IsBusy && _codexSnap.IsBusy && !Cat.IsDragged && !Dragon.IsDragged;
            }

            // Apply effective activities once per frame (prevents per-frame transition oscillation!)
            Cat.SetActivity(effectiveCatAct, effectiveCatTool);
            Dragon.SetActivity(effectiveDragonAct, effectiveDragonTool);

            bool dancing = settings.EnableMusicDance && _musicSnap.IsPlaying;
            IsMusicDancing = dancing;
            Cat.IsMusicDancing = dancing;
            Dragon.IsMusicDancing = dancing;

            IsDualSynergy = effectiveBothBusy;
            Cat.IsDualSynergy = effectiveBothBusy;
            Dragon.IsDualSynergy = effectiveBothBusy;

            double? catTarget = null;
            double? dragonTarget = null;
            bool? catFace = null;
            bool? dragonFace = null;

            Cat.IsStackedOnPartner = false;
            Cat.HasPartnerStackedOnMe = false;
            Dragon.IsStackedOnPartner = false;
            Dragon.HasPartnerStackedOnMe = false;
            IsStackingNow = false;

            // Update Interactive Snack Feeding timer, crumbs, munch bounces & completion hearts
            UpdateSnackFeeding(dt, s, midX, effectiveBothBusy);

            // Update Guest Companion presence (QQ Penguin / WeChat Green Bubble)
            UpdateGuestPresence(dt, s, midX, effectiveBothBusy);

            if (effectiveBothBusy)
            {
                Theatre.Update(
                    dt, StageWidth, FloorY, s, settings, Cat, Dragon, EmitTheatreParticle,
                    out catTarget, out dragonTarget, out catFace, out dragonFace);
                IsStackingNow = Theatre.IsStackingNow;
            }
            else
            {
                Theatre.Reset();
                if (IsFeedingSnack)
                {
                    // Both Cat & Dragon trot over to share the snack in the center!
                    catTarget = midX - 10.0 * s;
                    dragonTarget = midX + 10.0 * s;
                    catFace = true;
                    dragonFace = false;
                }
                else if (soloMode && liveSnap.IsBusy)
                {
                    // First 5.5 seconds of Solo Co-Pilot: live pet works while companion cheers beside it facing it!
                    PetEntity companionPet;
                    Color cheerTextCol;
                    if (codexOnly)
                    {
                        dragonTarget = (dragonLaneMin + dragonLaneMax) * 0.5;
                        dragonFace = false;
                        catTarget = Math.Max(catLaneMin, catLaneMax - 1.5 * s);
                        catFace = true;
                        companionPet = Cat;
                        cheerTextCol = catCol;
                    }
                    else
                    {
                        catTarget = (catLaneMin + catLaneMax) * 0.5;
                        catFace = true;
                        dragonTarget = Math.Min(dragonLaneMax, dragonLaneMin + 1.5 * s);
                        dragonFace = false;
                        companionPet = Dragon;
                        cheerTextCol = dragonCol;
                    }

                    _soloCheerTimer += dt;
                    if (_soloCheerTimer >= 1.85 && !companionPet.IsDragged)
                    {
                        _soloCheerTimer = 0;
                        _soloCheerCount++;
                        companionPet.OnClicked(); // Cheerful hop + happy ^ ^ eyes & blush!
                        if (_soloCheerCount % 2 == 1)
                        {
                            EmitTheatreParticle(
                                companionPet.X,
                                FloorY - companionPet.Elevation - 13.5 * s,
                                "text",
                                L10n.T("加油!", "Go!"),
                                cheerTextCol,
                                Math.Max(9.5, s * 2.5));
                            EmitTheatreParticle(
                                companionPet.X,
                                FloorY - companionPet.Elevation - 11.0 * s,
                                "heart",
                                "",
                                SnackHeartPink,
                                Math.Max(1.6, s * 0.48));
                        }
                        else
                        {
                            SpawnBurst(
                                companionPet.X,
                                FloorY - companionPet.Elevation - 11.0 * s,
                                "heart",
                                SnackHeartPink,
                                3);
                        }
                    }
                }
                else if (_agySnap.IsBusy && !_codexSnap.IsBusy)
                {
                    catTarget = (catLaneMin + catLaneMax) * 0.5;
                    catFace = true;
                }
                else if (_codexSnap.IsBusy && !_agySnap.IsBusy)
                {
                    dragonTarget = (dragonLaneMin + dragonLaneMax) * 0.5;
                    dragonFace = false;
                }
                else if (_renderedGuest != GuestKind.None && _guestPresence > 0.3 && !dancing)
                {
                    // Idle hangout with QQ Penguin or WeChat Bubble right in the center!
                    catTarget = midX - 16.5 * s;
                    dragonTarget = midX + 16.5 * s;
                    catFace = true;
                    dragonFace = false;
                }
            }

            Cat.Update(dt, catLaneMin, catLaneMax, catTarget, catFace, AnimTime);
            Dragon.Update(dt, dragonLaneMin, dragonLaneMax, dragonTarget, dragonFace, AnimTime);

            if (!IsStackingNow && !Cat.IsDragged && !Dragon.IsDragged)
            {
                EnforceLaneBounds(s);
            }

            UpdateParticles(dt, s, catCol, dragonCol, accentCol);
        }

        private int GetSnackBiteStage()
        {
            if (_snackTimer < 1.2) return 0;
            if (_snackTimer < 2.4) return 1;
            return 2;
        }

        private double GetSnackDrawY(double s)
        {
            double t = _snackTimer;
            if (t >= SnackDropDuration) return FloorY;
            if (t < 0.24)
            {
                double u = t / 0.24;
                return FloorY - 14.0 * s * (1.0 - u * u);
            }
            if (t < 0.36)
            {
                double u = (t - 0.24) / 0.12;
                return FloorY - Math.Sin(u * Math.PI) * 3.0 * s;
            }
            double u2 = (t - 0.36) / 0.06;
            return FloorY - Math.Sin(u2 * Math.PI) * 0.9 * s;
        }

        private void UpdateSnackFeeding(double dt, double s, double midX, bool inDualSynergy)
        {
            if (_activeSnack == SnackKind.None) return;

            _snackTimer += dt;
            int biteStage = GetSnackBiteStage();

            // Periodic munching squash bounces & tiny crumbs once snack lands on center floor
            if (_snackTimer >= SnackDropDuration && _snackTimer < SnackTotalDuration)
            {
                _snackCrumbTimer += dt;
                if (_snackCrumbTimer >= 0.38)
                {
                    _snackCrumbTimer = 0;
                    if (!inDualSynergy)
                    {
                        if (!Cat.IsDragged && Math.Abs(Cat.X - (midX - 10.0 * s)) < 5.0 * s)
                            Cat.TriggerSquash(0.84);
                        if (!Dragon.IsDragged && Math.Abs(Dragon.X - (midX + 10.0 * s)) < 5.0 * s)
                            Dragon.TriggerSquash(0.84);
                    }
                    EmitSnackCrumbs(midX, s, _activeSnack);
                }

                if (biteStage != _lastSnackBiteStage)
                {
                    _lastSnackBiteStage = biteStage;
                    if (biteStage == 1)
                    {
                        EmitTheatreParticle(Cat.X, FloorY - Cat.Elevation - 11.5 * s, "heart", "", SnackHeartPink, Math.Max(1.6, s * 0.48));
                    }
                    else if (biteStage == 2)
                    {
                        EmitTheatreParticle(Dragon.X, FloorY - Dragon.Elevation - 11.5 * s, "heart", "", SnackHeartPink, Math.Max(1.6, s * 0.48));
                    }
                }
            }

            if (_snackTimer >= SnackTotalDuration)
            {
                string praise = PickSnackPraiseText(_activeSnack);
                SpawnBurst(midX, FloorY - 10.0 * s, "heart", SnackHeartPink, 6);
                EmitTheatreParticle(midX, FloorY - 13.5 * s, "text", praise, SnackTextPink, Math.Max(10.0, s * 2.5));
                if (!inDualSynergy)
                {
                    if (!Cat.IsDragged) Cat.OnClicked();
                    if (!Dragon.IsDragged) Dragon.OnClicked();
                }
                _activeSnack = SnackKind.None;
                _snackTimer = 0;
                _snackCrumbTimer = 0;
                _lastSnackBiteStage = -1;
            }
        }

        private void EmitSnackCrumbs(double midX, double s, SnackKind kind)
        {
            Color c1, c2;
            switch (kind)
            {
                case SnackKind.Strawberry:
                    c1 = Color.FromRgb(255, 108, 132);
                    c2 = Color.FromRgb(255, 206, 218);
                    break;
                case SnackKind.MilkTea:
                    c1 = Color.FromRgb(230, 184, 132);
                    c2 = Color.FromRgb(78, 56, 48);
                    break;
                case SnackKind.DriedFish:
                    c1 = Color.FromRgb(236, 198, 134);
                    c2 = Color.FromRgb(180, 212, 236);
                    break;
                default:
                    c1 = SnackHeartPink;
                    c2 = GetThemeAccentColor(_currentTheme);
                    break;
            }

            for (int i = 0; i < 2; i++)
            {
                AddParticle(new PixelParticle
                {
                    X = midX + (_rng.NextDouble() - 0.5) * 6.0 * s,
                    Y = FloorY - 3.2 * s,
                    Vx = (_rng.NextDouble() - 0.5) * 46.0,
                    Vy = -26.0 - _rng.NextDouble() * 22.0,
                    Life = 0,
                    MaxLife = 0.48,
                    Kind = "dot",
                    Color = (i == 0) ? c1 : c2,
                    Size = Math.Max(1.6, s * 0.45)
                });
            }
        }

        private string PickSnackPraiseText(SnackKind kind)
        {
            switch (kind)
            {
                case SnackKind.Strawberry:
                    return (_rng.Next(2) == 0) ? L10n.T("好甜~", "Sweet~") : L10n.T("谢谢贴贴!", "Yum ♥");
                case SnackKind.MilkTea:
                    return (_rng.Next(2) == 0) ? L10n.T("超好喝!", "So good!") : L10n.T("谢谢贴贴!", "Yum ♥");
                case SnackKind.DriedFish:
                    return (_rng.Next(2) == 0) ? L10n.T("真香!", "Tasty!") : L10n.T("谢谢贴贴!", "Yum ♥");
                default:
                    string[] all = { L10n.T("好甜~", "Sweet~"), L10n.T("超好喝!", "So good!"), L10n.T("真香!", "Tasty!") };
                    return all[_rng.Next(all.Length)];
            }
        }

        private void UpdateGuestPresence(double dt, double s, double midX, bool bothBusy)
        {
            GuestKind targetGuest = _guestSnap.ActiveGuest;
            _guestLeaving = _guestSnap.IsLeaving;

            if (targetGuest != GuestKind.None)
            {
                if (_renderedGuest != targetGuest)
                {
                    _renderedGuest = targetGuest;
                    _guestPresence = 0.01;
                }
                double goal = _guestLeaving ? 0.35 : 1.0;
                _guestPresence += (goal - _guestPresence) * Math.Min(1.0, dt * 5.0);
            }
            else
            {
                _guestPresence -= dt * 2.2;
                if (_guestPresence <= 0)
                {
                    _guestPresence = 0;
                    _renderedGuest = GuestKind.None;
                }
            }

            if (_renderedGuest != GuestKind.None && _guestPresence > 0.05)
            {
                // Place guest cleanly with breathing room: sideline during Dual Battle or Snack Feeding, away from solo laptop, or dead-center during Idle hangout!
                double desiredX;
                if ((bothBusy && Theatre.ActiveScene != SynergyScene.PlayfulStacking) || IsFeedingSnack)
                    desiredX = StageWidth - 7.5 * s;
                else if (_agySnap.IsBusy && !_codexSnap.IsBusy)
                    desiredX = midX + 5.5 * s;
                else if (_codexSnap.IsBusy && !_agySnap.IsBusy)
                    desiredX = midX - 5.5 * s;
                else
                    desiredX = midX;
                _guestX += (desiredX - _guestX) * Math.Min(1.0, dt * 6.0);

                // Periodic interactive pixel emote between Guest and Cat/Dragon!
                _guestInteractTimer += dt;
                if (_guestInteractTimer >= 2.4 && !_guestLeaving)
                {
                    _guestInteractTimer = 0;
                    bool anyBusy = _agySnap.IsBusy || _codexSnap.IsBusy;
                    if (_renderedGuest == GuestKind.QQPenguin)
                    {
                        if (anyBusy)
                        {
                            EmitTheatreParticle(_guestX, FloorY - 11.5 * s, "text", L10n.T("加油!", "Cheer!"), Color.FromRgb(255, 198, 108), Math.Max(9.5, s * 2.5));
                        }
                        else
                        {
                            EmitTheatreParticle(_guestX, FloorY - 11.5 * s, "heart", "", Color.FromRgb(255, 132, 146), Math.Max(1.6, s * 0.48));
                            if (_rng.Next(2) == 0) Cat.TriggerSquash(1.12);
                            else Dragon.TriggerSquash(1.12);
                        }
                    }
                    else if (_renderedGuest == GuestKind.WeChatBubble)
                    {
                        if (anyBusy)
                        {
                            EmitTheatreParticle(_guestX, FloorY - 10.5 * s, "text", L10n.T("在吗?", "Ping?"), Color.FromRgb(126, 242, 168), Math.Max(9.5, s * 2.5));
                        }
                        else
                        {
                            EmitTheatreParticle(_guestX, FloorY - 10.5 * s, "text", "...", Color.FromRgb(126, 242, 168), Math.Max(10.0, s * 2.6));
                            Cat.TriggerSquash(1.10);
                            Dragon.TriggerSquash(1.10);
                        }
                    }
                }
            }
        }

        private void EnforceLaneBounds(double s)
        {
            double minX = 9.5 * s;
            double maxX = StageWidth - 9.5 * s;
            double minGap = Math.Min(18.0 * s, (maxX - minX) * 0.65);

            if (Cat.X < minX) Cat.X = minX;
            if (Dragon.X > maxX) Dragon.X = maxX;

            if (Dragon.X - Cat.X < minGap)
            {
                double mid = (Cat.X + Dragon.X) * 0.5;
                Cat.X = Math.Max(minX, mid - minGap * 0.5);
                Dragon.X = Math.Min(maxX, Cat.X + minGap);
                if (Dragon.X > maxX)
                {
                    Dragon.X = maxX;
                    Cat.X = Math.Max(minX, Dragon.X - minGap);
                }
            }
        }

        private void UpdateParticles(double dt, double s, Color catCol, Color dragonCol, Color accentCol)
        {
            _particleEmitTimer += dt;
            double emitPeriod = IsDualSynergy ? 0.22 : 0.30;

            if (_particleEmitTimer >= emitPeriod)
            {
                _particleEmitTimer = 0;

                if (IsDualSynergy)
                {
                    if (Theatre.ActiveScene == SynergyScene.PlayfulStacking)
                    {
                        double midX = (Cat.X + Dragon.X) * 0.5;
                        Color[] colors = { catCol, dragonCol, accentCol, Color.FromRgb(255, 160, 212) };
                        AddParticle(new PixelParticle
                        {
                            X = midX + (_rng.NextDouble() - 0.5) * 18.0 * s,
                            Y = FloorY - (10.0 + _rng.NextDouble() * 10.0) * s,
                            Vx = (_rng.NextDouble() - 0.5) * 26.0,
                            Vy = -26.0 - _rng.NextDouble() * 28.0,
                            MaxLife = 0.95,
                            Kind = (_rng.Next(2) == 0) ? "star" : "dot",
                            Color = colors[_rng.Next(colors.Length)],
                            Size = Math.Max(1.6, s * 0.48)
                        });
                    }
                    else if (Theatre.ActiveScene == SynergyScene.SideBySideCoding)
                    {
                        double midX = (Cat.X + Dragon.X) * 0.5;
                        string[] syms = { "</>", "⚡", "✦", "{}" };
                        bool textMode = _rng.Next(3) == 0;
                        AddParticle(new PixelParticle
                        {
                            X = midX + (_rng.NextDouble() - 0.5) * 14.0 * s,
                            Y = FloorY - 7.5 * s - _rng.NextDouble() * 4.0 * s,
                            Vx = (_rng.NextDouble() - 0.5) * 30.0,
                            Vy = -28.0 - _rng.NextDouble() * 25.0,
                            MaxLife = 0.9,
                            Kind = textMode ? "text" : ((_rng.Next(2) == 0) ? "bolt" : "star"),
                            Text = syms[_rng.Next(syms.Length)],
                            Color = (_rng.Next(2) == 0) ? catCol : dragonCol,
                            Size = Math.Max(1.5, s * 0.45)
                        });
                    }
                }
                else
                {
                    EmitSoloWorkParticle(Cat, catCol, s);
                    EmitSoloWorkParticle(Dragon, dragonCol, s);
                }
            }

            if (IsMusicDancing)
            {
                _musicNoteTimer += dt;
                if (_musicNoteTimer >= 0.44)
                {
                    _musicNoteTimer = 0;
                    PetEntity emitter = (_rng.Next(2) == 0) ? Cat : Dragon;
                    Color[] notePalette =
                    {
                        GetMusicAccentColor(),
                        catCol,
                        dragonCol,
                        accentCol
                    };
                    AddParticle(new PixelParticle
                    {
                        X = emitter.X + (_rng.NextDouble() - 0.5) * 12.0 * s,
                        Y = FloorY - emitter.Elevation - 11.5 * s,
                        Vx = (_rng.NextDouble() - 0.5) * 22.0,
                        Vy = -24.0 - _rng.NextDouble() * 18.0,
                        MaxLife = 1.15,
                        Kind = (_rng.Next(2) == 0) ? "note1" : "note2",
                        Color = notePalette[_rng.Next(notePalette.Length)],
                        Size = Math.Max(1.6, s * 0.50)
                    });
                }
            }

            _sleepParticleTimer += dt;
            if (_sleepParticleTimer >= 1.45)
            {
                _sleepParticleTimer = 0;
                Color catSleep = (_currentTheme == AuraTheme.SakuraMacaron) ? Color.FromRgb(255, 204, 226) : Color.FromRgb(198, 186, 255);
                Color dragonSleep = (_currentTheme == AuraTheme.SakuraMacaron) ? Color.FromRgb(255, 226, 204) : Color.FromRgb(220, 228, 250);
                EmitSleepParticle(Cat, catSleep, s);
                EmitSleepParticle(Dragon, dragonSleep, s);
            }

            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.Life += dt;
                if (p.Life >= p.MaxLife)
                {
                    _particles.RemoveAt(i);
                    continue;
                }
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                p.Vx *= (1.0 - 0.8 * dt);
            }
        }

        private void EmitSoloWorkParticle(PetEntity pet, Color color, double s)
        {
            if (pet.Activity == PetActivity.Working)
            {
                AddParticle(new PixelParticle
                {
                    X = pet.X + (pet.FacingRight ? 5.5 * s : -5.5 * s) + (_rng.NextDouble() - 0.5) * 6.0 * s,
                    Y = FloorY - pet.Elevation - 6.0 * s,
                    Vx = (_rng.NextDouble() - 0.5) * 18.0,
                    Vy = -24.0 - _rng.NextDouble() * 20.0,
                    MaxLife = 0.85,
                    Kind = (_rng.Next(3) == 0) ? "star" : "dot",
                    Color = color,
                    Size = Math.Max(1.5, s * 0.45)
                });
            }
            else if (pet.Activity == PetActivity.Completed)
            {
                AddParticle(new PixelParticle
                {
                    X = pet.X + (_rng.NextDouble() - 0.5) * 12.0 * s,
                    Y = FloorY - pet.Elevation - 10.0 * s,
                    Vx = (_rng.NextDouble() - 0.5) * 28.0,
                    Vy = -30.0 - _rng.NextDouble() * 20.0,
                    MaxLife = 0.8,
                    Kind = "star",
                    Color = color,
                    Size = Math.Max(1.8, s * 0.5)
                });
            }
        }

        private void EmitSleepParticle(PetEntity pet, Color color, double s)
        {
            if (pet.IsLoafing && !pet.IsDragged)
            {
                AddParticle(new PixelParticle
                {
                    X = pet.X + 4.5 * s,
                    Y = FloorY - 7.5 * s,
                    Vx = 6.0,
                    Vy = -14.0,
                    MaxLife = 1.6,
                    Kind = "text",
                    Text = (_rng.Next(2) == 0) ? "z" : "Z",
                    Color = color,
                    Size = Math.Max(10.0, s * 2.7)
                });
            }
        }

        public void Render(DrawingContext dc, AppSettings settings, bool isHoveringStage)
        {
            double s = settings.PixelScale;
            _currentTheme = (AuraTheme)settings.AuraThemeMode;
            Color catCol = GetAuraColorFor(Cat.Kind, _currentTheme);
            Color dragonCol = GetAuraColorFor(Dragon.Kind, _currentTheme);
            Color accentCol = GetThemeAccentColor(_currentTheme);
            Color musicAccent = GetMusicAccentColor();

            // 1. Floor Auras
            if (settings.ShowAura)
            {
                if (IsDualSynergy)
                {
                    double midX = (Cat.X + Dragon.X) * 0.5;
                    double spanRx = Math.Max(13.0 * s, Math.Abs(Dragon.X - Cat.X) * 0.5 + 10.0 * s);
                    PixelArt.DrawFloorAura(dc, midX - 2.0 * s, FloorY + 1.0, spanRx, 2.8 * s, catCol, 0.90, AnimTime, true);
                    PixelArt.DrawFloorAura(dc, midX + 2.0 * s, FloorY + 1.0, spanRx * 0.88, 2.4 * s, dragonCol, 0.88, AnimTime + 1.1, true);
                }
                else
                {
                    DrawPetAura(dc, Cat, catCol, accentCol, s);
                    DrawPetAura(dc, Dragon, dragonCol, accentCol, s);
                }
            }

            // 2. Grounding shadows
            DrawShadow(dc, Cat, s);
            DrawShadow(dc, Dragon, s);

            // 3. Synergy Theatre behind-pet props (Rocket, Alchemy Circle/Crystal, Dual Laptops) OR Solo Laptops
            if (IsDualSynergy)
            {
                Theatre.RenderBehindPets(dc, StageWidth, FloorY, s, Cat, Dragon, AnimTime);
            }
            else if (!IsFeedingSnack)
            {
                if (Cat.Activity == PetActivity.Working && !Cat.IsDragged)
                {
                    double lx = Cat.FacingRight ? (Cat.X + 7.2 * s) : (Cat.X - 13.2 * s);
                    PixelArt.DrawMiniLaptop(dc, Math.Round(lx), Math.Round(FloorY - 3.0 * s), s, false, AnimTime);
                }
                if (Dragon.Activity == PetActivity.Working && !Dragon.IsDragged)
                {
                    double lx = Dragon.FacingRight ? (Dragon.X + 7.2 * s) : (Dragon.X - 13.2 * s);
                    PixelArt.DrawMiniLaptop(dc, Math.Round(lx), Math.Round(FloorY - 3.0 * s), s, true, AnimTime);
                }
            }

            // 4. QQ Penguin / WeChat Green Bubble Guest Companion!
            RenderGuestCompanion(dc, s);

            // 5. Draw Cat & Dragon (+ Wardrobe Accessories!)
            if (Cat.IsStackedOnPartner)
            {
                DrawPet(dc, Dragon, settings, s);
                DrawPet(dc, Cat, settings, s);
            }
            else
            {
                DrawPet(dc, Cat, settings, s);
                DrawPet(dc, Dragon, settings, s);
            }

            // 5b. Interactive Snack Prop in center floor!
            if (IsFeedingSnack)
            {
                double snackCx = StageWidth * 0.5;
                double snackY = GetSnackDrawY(s);
                double elevRatio = Math.Max(0.4, 1.0 - (FloorY - snackY) / (18.0 * s));
                dc.DrawEllipse(
                    PixelArt.GetBrush(Color.FromArgb(68, 12, 14, 24)),
                    null,
                    new Point(snackCx, FloorY + 0.5),
                    4.2 * s * elevRatio,
                    1.0 * s * elevRatio);
                PixelArtExtras.DrawSnackProp(dc, snackCx, snackY, s, _activeSnack, GetSnackBiteStage(), AnimTime);
            }

            // 6. Synergy Theatre foreground gear & enemies (Knight Armor + Swords + Bugs, Hard Hats, Wizard Hats, Ping-Pong Ball!)
            if (IsDualSynergy)
            {
                Theatre.RenderInFrontOfPets(dc, FloorY, s, Cat, Dragon, AnimTime);
            }

            // 7. Overhead badges (and cute BUSY sign when WeChat visits busy pets!)
            if (settings.ShowStatusBadges)
            {
                DrawOverheadBadge(dc, Cat, catCol, s);
                DrawOverheadBadge(dc, Dragon, dragonCol, s);
                if (_renderedGuest == GuestKind.WeChatBubble && _guestPresence > 0.5 && (_agySnap.IsBusy || _codexSnap.IsBusy))
                {
                    PetEntity busyPet = _agySnap.IsBusy ? Cat : Dragon;
                    PixelArtExtras.DrawMiniBusySign(dc, busyPet.X, FloorY - busyPet.Elevation - 16.5 * s, s);
                }
            }

            // 8. Floating particles, optional Mini Pomodoro Countdown & gentle Health/Stretch Banner
            RenderParticles(dc, s);
            if (settings.EnablePomodoro && settings.HealthRemindMinutes > 0 && PomodoroRemainingSeconds > 0 && !HasActiveBanner)
            {
                RenderPomodoroPill(dc, accentCol);
            }
            if (HasActiveBanner)
            {
                RenderHealthBanner(dc, accentCol);
            }

            // 9. Collapsible Dynamic Music Widget (Expanded Bar OR Mini Pixel Note Cube; auto-hidden when player is closed!)
            if (ShouldShowMusicWidget(settings, isHoveringStage))
            {
                if (settings.MusicBarCollapsed)
                {
                    bool cubeHover = (HoveredMusicBtn == MusicButtonHit.MiniCube);
                    PixelArtExtras.DrawMiniMusicNoteCube(dc, MiniMusicRect, _musicSnap.IsPlaying, cubeHover, AnimTime, musicAccent);
                    // Hovering the collapsed pixel music-note cube peeks the live track name neatly!
                    if (cubeHover)
                    {
                        RenderMiniCubeTrackPeek(dc, musicAccent);
                    }
                }
                else
                {
                    RenderMusicBar(dc, musicAccent);
                }
            }
        }

        private void RenderMiniCubeTrackPeek(DrawingContext dc, Color accent)
        {
            string peek = "🎵 " + _musicSnap.DisplayTrack;
            if (peek.Length > 22) peek = peek.Substring(0, 21) + "…";
            if (_cachedTrackFt == null || _cachedTrackText != peek || _cachedTrackPlaying != _musicSnap.IsPlaying)
            {
                _cachedTrackText = peek;
                _cachedTrackPlaying = _musicSnap.IsPlaying;
                _cachedTrackFt = new FormattedText(
                    peek,
                    CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight,
                    TrackTypeface,
                    10.5,
                    Brushes.White,
                    1.0);
            }

            double padX = 7.0;
            double padY = 3.0;
            double w = _cachedTrackFt.Width + padX * 2;
            double h = _cachedTrackFt.Height + padY * 2;
            double x = Math.Max(4.0, MiniMusicRect.Left - w - 6.0);
            double y = Math.Round(MiniMusicRect.Top + (MiniMusicRect.Height - h) * 0.5);
            dc.DrawRoundedRectangle(
                PixelArt.GetBrush(Color.FromArgb(224, 18, 20, 32)),
                PixelArt.GetPen(Color.FromArgb(190, accent.R, accent.G, accent.B), 1.0),
                new Rect(Math.Round(x), y, Math.Round(w), Math.Round(h)),
                6, 6);
            dc.DrawText(_cachedTrackFt, new Point(Math.Round(x + padX), Math.Round(y + padY)));
        }

        private void RenderGuestCompanion(DrawingContext dc, double s)
        {
            if (_renderedGuest == GuestKind.None || _guestPresence <= 0.03) return;

            bool anyBusy = _agySnap.IsBusy || _codexSnap.IsBusy;
            dc.PushOpacity(Math.Min(1.0, _guestPresence));
            if (_guestPresence < 0.98)
            {
                var st = new ScaleTransform(_guestPresence, _guestPresence, _guestX, FloorY);
                st.Freeze();
                dc.PushTransform(st);
            }

            if (_renderedGuest == GuestKind.QQPenguin)
            {
                PixelArtExtras.DrawQQPenguin(dc, _guestX, FloorY, s, AnimTime, anyBusy, _guestLeaving);
            }
            else if (_renderedGuest == GuestKind.WeChatBubble)
            {
                PixelArtExtras.DrawWeChatBubble(dc, _guestX, FloorY, s, AnimTime, anyBusy, _guestLeaving);
            }

            if (_guestPresence < 0.98) dc.Pop();
            dc.Pop();
        }

        private void RenderMusicBar(DrawingContext dc, Color accent)
        {
            var r = MusicBarRect;
            Color borderCol = _musicSnap.IsPlaying
                ? Color.FromArgb(195, accent.R, accent.G, accent.B)
                : Color.FromArgb(145, 146, 154, 190);
            dc.DrawRoundedRectangle(
                PixelArt.GetBrush(Color.FromArgb(215, 16, 18, 28)),
                PixelArt.GetPen(borderCol, 1.0),
                r, 8.0, 8.0);

            PixelArt.DrawMiniEqualizer(dc, r.Left + 8.0, r.Bottom - 7.0, _musicSnap.IsPlaying, AnimTime, accent);

            double textLeft = r.Left + 23.0;
            double textMaxW = Math.Max(30.0, PrevBtnRect.Left - textLeft - 4.0);
            string track = _musicSnap.DisplayTrack;

            // Reuse cached FormattedText until song title or play state actually changes!
            if (_cachedTrackFt == null || _cachedTrackText != track || _cachedTrackPlaying != _musicSnap.IsPlaying)
            {
                _cachedTrackText = track;
                _cachedTrackPlaying = _musicSnap.IsPlaying;
                _cachedTrackFt = new FormattedText(
                    track,
                    CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight,
                    TrackTypeface,
                    11.0,
                    PixelArt.GetBrush(_musicSnap.IsPlaying ? Color.FromRgb(236, 244, 255) : Color.FromRgb(176, 184, 206)),
                    1.0);
            }

            dc.PushClip(_trackClipGeo);

            double scrollOffset = 0;
            if (_cachedTrackFt.Width > textMaxW)
            {
                double overflow = _cachedTrackFt.Width - textMaxW + 18.0;
                double cycle = (AnimTime * 22.0) % (overflow + 45.0);
                if (cycle > 18.0) scrollOffset = Math.Min(overflow, cycle - 18.0);
            }
            double textY = Math.Round(r.Top + (r.Height - _cachedTrackFt.Height) * 0.5);
            dc.DrawText(_cachedTrackFt, new Point(Math.Round(textLeft - scrollOffset), textY));
            dc.Pop();

            DrawMediaBtn(dc, PrevBtnRect, "prev", HoveredMusicBtn == MusicButtonHit.Prev, false, accent);
            DrawMediaBtn(dc, PlayBtnRect, _musicSnap.IsPlaying ? "pause" : "play", HoveredMusicBtn == MusicButtonHit.PlayPause, _musicSnap.IsPlaying, accent);
            DrawMediaBtn(dc, NextBtnRect, "next", HoveredMusicBtn == MusicButtonHit.Next, false, accent);

            // Collapse ("–") button on the far right to shrink into the Pixel Music-Note Cube!
            if (HoveredMusicBtn == MusicButtonHit.Collapse)
            {
                dc.DrawRoundedRectangle(PixelArt.GetBrush(Color.FromArgb(110, 130, 148, 210)), null, CollapseBtnRect, 5.0, 5.0);
            }
            PixelArtExtras.DrawCollapseButtonIcon(
                dc,
                CollapseBtnRect.Left + CollapseBtnRect.Width * 0.5,
                CollapseBtnRect.Top + CollapseBtnRect.Height * 0.5,
                HoveredMusicBtn == MusicButtonHit.Collapse ? Colors.White : Color.FromRgb(166, 176, 206));
        }

        private static void DrawMediaBtn(DrawingContext dc, Rect rect, string iconKind, bool hovered, bool activeAccent, Color accentColor)
        {
            if (hovered)
            {
                dc.DrawRoundedRectangle(PixelArt.GetBrush(Color.FromArgb(110, 130, 148, 210)), null, rect, 5.0, 5.0);
            }
            else if (activeAccent)
            {
                dc.DrawRoundedRectangle(PixelArt.GetBrush(Color.FromArgb(55, accentColor.R, accentColor.G, accentColor.B)), null, rect, 5.0, 5.0);
            }

            Color iconCol = hovered ? Colors.White : (activeAccent ? accentColor : Color.FromRgb(210, 218, 238));
            PixelArt.DrawMediaButtonIcon(dc, rect.Left + rect.Width * 0.5, rect.Top + rect.Height * 0.5, iconKind, iconCol);
        }

        private void DrawPetAura(DrawingContext dc, PetEntity pet, Color campColor, Color accentColor, double s)
        {
            if (pet.IsDragged) return;
            Color c = (pet.Activity == PetActivity.NeedsAttention) ? AlertAura : campColor;
            double intensity = 0.0;
            bool beam = false;

            switch (pet.Activity)
            {
                case PetActivity.Offline: intensity = (pet.IsMusicDancing || IsFeedingSnack) ? 0.55 : 0.0; break;
                case PetActivity.Idle: intensity = pet.IsMusicDancing ? 0.65 : (pet.IsLoafing ? 0.14 : 0.25); break;
                case PetActivity.Thinking: intensity = 0.65; break;
                case PetActivity.Working: intensity = 0.92; beam = true; break;
                case PetActivity.NeedsAttention: intensity = 0.95; beam = true; break;
                case PetActivity.Completed: intensity = 0.80; break;
            }

            if (pet.IsMusicDancing && pet.Activity == PetActivity.Idle)
            {
                double beatPulse = 0.72 + 0.28 * Math.Abs(Math.Sin(AnimTime * 1.96 * Math.PI));
                PixelArt.DrawFloorAura(dc, pet.X, FloorY + 1.0, 9.8 * s * beatPulse, 2.2 * s, accentColor, 0.58, AnimTime, false);
            }

            if ((pet.HappyTimer > 0 || IsFeedingSnack) && intensity < 0.55) intensity = 0.55;
            PixelArt.DrawFloorAura(dc, pet.X, FloorY + 1.0, 9.5 * s, 2.2 * s, c, intensity, AnimTime + (pet.Kind == AgentKind.Codex ? 1.5 : 0.0), beam);
        }

        private void DrawShadow(DrawingContext dc, PetEntity pet, double s)
        {
            if (pet.IsStackedOnPartner) return;
            double shrink = Math.Max(0.45, 1.0 - pet.Elevation / (26.0 * s));
            dc.DrawEllipse(
                PixelArt.GetBrush(Color.FromArgb(75, 10, 12, 22)),
                null,
                new Point(pet.X, FloorY + 0.5),
                6.5 * s * shrink,
                1.3 * s * shrink);
        }

        private void DrawPet(DrawingContext dc, PetEntity pet, AppSettings settings, double s)
        {
            double spriteW = 16.0 * s;
            double spriteH = 11.0 * s;
            double originX = Math.Round(pet.X - spriteW * 0.5);
            double footY = FloorY - pet.Elevation;
            double originY = Math.Round(footY - spriteH);

            bool snackHappy = IsFeedingSnack && !IsDualSynergy && !pet.IsDragged;
            double opacity = (pet.Activity == PetActivity.Offline && !pet.IsMusicDancing && !snackHappy) ? 0.72 : 1.0;
            PetPose pose = pet.GetPose(AnimTime);
            EyeExpression eyes = pet.GetEyeExpression();
            bool fullDance = pet.IsMusicDancing && (pet.Activity == PetActivity.Idle || pet.Activity == PetActivity.Offline);
            bool blush = (pet.HappyTimer > 0 || pet.Activity == PetActivity.Completed || fullDance || snackHappy);
            if (snackHappy)
            {
                eyes = EyeExpression.Happy;
                if (pose == PetPose.Loaf)
                {
                    pose = (Math.Abs(pet.Vx) > 6.0)
                        ? ((((int)(AnimTime * 8.0)) % 2 == 0) ? PetPose.WalkA : PetPose.WalkB)
                        : PetPose.Stand;
                }
            }
            bool cape = IsStackingNow && pet.IsStackedOnPartner;

            double scaleY = pet.ScaleY;
            double scaleX = 1.0 + (1.0 - scaleY) * 0.55;
            bool needsScale = Math.Abs(scaleY - 1.0) > 0.008;
            bool needsTilt = Math.Abs(pet.DanceTiltDeg) > 0.15 && !(IsDualSynergy && Theatre.ActiveScene == SynergyScene.BugBattle);

            int pushes = 0;
            if (needsTilt)
            {
                var rt = new RotateTransform(pet.DanceTiltDeg, pet.X, footY);
                rt.Freeze();
                dc.PushTransform(rt);
                pushes++;
            }
            if (needsScale)
            {
                var st = new ScaleTransform(scaleX, scaleY, pet.X, footY);
                st.Freeze();
                dc.PushTransform(st);
                pushes++;
            }

            if (pet.Kind == AgentKind.Antigravity)
            {
                PixelArt.DrawPurpleCat(dc, originX, originY, s, pet.FacingRight, pose, eyes, AnimTime, blush, cape, opacity);
            }
            else if (pet.Kind == AgentKind.Claude)
            {
                PixelArt.DrawOrangeCrab(dc, originX, originY, s, pet.FacingRight, pose, eyes, AnimTime, blush, cape, opacity);
            }
            else
            {
                bool flameBoost = (pet.Activity == PetActivity.Working || IsDualSynergy || fullDance);
                PixelArt.DrawWhiteDragon(dc, originX, originY, s, pet.FacingRight, pose, eyes, AnimTime, blush, flameBoost, cape, opacity);
            }

            // Draw Wardrobe Accessory over active pet unless SynergyTheatre helmet/hat is active!
            bool wearingTheatreHat = IsDualSynergy &&
                (Theatre.ActiveScene == SynergyScene.BugBattle ||
                 Theatre.ActiveScene == SynergyScene.RocketBuild ||
                 Theatre.ActiveScene == SynergyScene.ObsidianAlchemy);
            if (settings.AccessoryMode != (int)AccessoryStyle.None && !wearingTheatreHat)
            {
                double accFootY = footY + ((pose == PetPose.Loaf) ? 2.0 * s : 0.0);
                if (opacity < 0.999) dc.PushOpacity(opacity);
                PixelArtExtras.DrawAccessory(
                    dc, pet.X, accFootY, s, pet.FacingRight,
                    pet.Kind,
                    (AccessoryStyle)settings.AccessoryMode, AnimTime);
                if (opacity < 0.999) dc.Pop();
            }

            while (pushes-- > 0) dc.Pop();
        }

        private void DrawOverheadBadge(DrawingContext dc, PetEntity pet, Color campColor, double s)
        {
            if (pet.HasPartnerStackedOnMe) return;
            double headY = FloorY - pet.Elevation - 14.5 * s;

            if (pet.Activity == PetActivity.NeedsAttention)
            {
                double bob = Math.Sin(AnimTime * 11.0) * 2.5;
                var bg = PixelArt.GetBrush(Color.FromArgb(225, 255, 92, 74));
                dc.DrawRoundedRectangle(bg, null, new Rect(pet.X - 3.2 * s, headY - 3.0 * s + bob, 6.4 * s, 5.4 * s), 3, 3);
                PixelArt.DrawPixelIcon(dc, pet.X, headY - 0.3 * s + bob, Math.Max(1.5, s * 0.55), "alert", Colors.White, 1.0);
            }
            else if (pet.Activity == PetActivity.Thinking && !IsDualSynergy)
            {
                int lit = ((int)(AnimTime * 3.5)) % 3;
                double dotSize = Math.Max(2.0, s * 0.72);
                for (int i = 0; i < 3; i++)
                {
                    double dy = (i == lit) ? -2.0 : 0.0;
                    byte alpha = (i == lit) ? (byte)245 : (byte)130;
                    Color dcColor = Color.FromArgb(alpha, campColor.R, campColor.G, campColor.B);
                    dc.DrawRectangle(
                        PixelArt.GetBrush(dcColor),
                        null,
                        new Rect(Math.Round(pet.X + (i - 1) * dotSize * 1.9 - dotSize * 0.5), Math.Round(headY + dy), dotSize, dotSize));
                }
            }
            else if (IsDualSynergy && pet.IsStackedOnPartner)
            {
                double bob = Math.Sin(AnimTime * 5.0) * 2.2;
                PixelArt.DrawPixelIcon(dc, pet.X, headY - 1.2 * s + bob, Math.Max(1.8, s * 0.65), "star", Color.FromRgb(255, 224, 110), 0.98);
            }
        }

        private void RenderParticles(DrawingContext dc, double s)
        {
            foreach (var p in _particles)
            {
                double t = p.Life / p.MaxLife;
                double alpha = (t < 0.2) ? (t / 0.2) : (1.0 - (t - 0.2) / 0.8);
                if (alpha <= 0.02) continue;

                if (p.Kind == "dot")
                {
                    Color c = Color.FromArgb((byte)(255 * alpha), p.Color.R, p.Color.G, p.Color.B);
                    dc.DrawRectangle(PixelArt.GetBrush(c), null, new Rect(Math.Round(p.X), Math.Round(p.Y), Math.Ceiling(p.Size), Math.Ceiling(p.Size)));
                }
                else if (p.Kind == "text")
                {
                    // Reuse cached FormattedText & fade via PushOpacity (zero per-frame glyph allocation!)
                    double fSize = Math.Round(Math.Max(9.0, p.Size > 5 ? p.Size : s * 2.5));
                    string cacheKey = p.Text + "|" + p.Color.R + "," + p.Color.G + "," + p.Color.B + "|" + fSize;
                    FormattedText ft;
                    if (!_particleTextCache.TryGetValue(cacheKey, out ft))
                    {
                        if (_particleTextCache.Count > 64) _particleTextCache.Clear();
                        ft = new FormattedText(
                            p.Text,
                            CultureInfo.InvariantCulture,
                            FlowDirection.LeftToRight,
                            PixelTypeface,
                            fSize,
                            PixelArt.GetBrush(p.Color),
                            1.0);
                        _particleTextCache[cacheKey] = ft;
                    }
                    dc.PushOpacity(alpha);
                    dc.DrawText(ft, new Point(Math.Round(p.X - ft.Width * 0.5), Math.Round(p.Y - ft.Height * 0.5)));
                    dc.Pop();
                }
                else
                {
                    PixelArt.DrawPixelIcon(dc, p.X, p.Y, p.Size, p.Kind, p.Color, alpha);
                }
            }
        }

        private void RenderPomodoroPill(DrawingContext dc, Color accentCol)
        {
            int mm = PomodoroRemainingSeconds / 60;
            int ss = PomodoroRemainingSeconds % 60;
            string txt = string.Format("🍅 {0:D2}:{1:D2}", mm, ss);
            if (_cachedPomoFt == null || _cachedPomoText != txt)
            {
                _cachedPomoText = txt;
                _cachedPomoFt = new FormattedText(
                    txt,
                    CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,
                    PixelTypeface,
                    10.5,
                    PixelArt.GetBrush(Color.FromRgb(255, 224, 214)),
                    1.0);
            }

            double padX = 6.0;
            double padY = 2.5;
            double w = Math.Round(_cachedPomoFt.Width + padX * 2);
            double h = Math.Round(_cachedPomoFt.Height + padY * 2);
            double x = Math.Round(StageWidth - w - 6.0);
            double y = 5.0;

            dc.DrawRoundedRectangle(
                PixelArt.GetBrush(Color.FromArgb(196, 22, 22, 34)),
                PixelArt.GetPen(Color.FromArgb(165, 255, 134, 114), 1.0),
                new Rect(x, y, w, h),
                6, 6);
            dc.DrawText(_cachedPomoFt, new Point(Math.Round(x + padX), Math.Round(y + padY)));
        }

        private void RenderHealthBanner(DrawingContext dc, Color accentCol)
        {
            if (_bannerFt == null)
            {
                _bannerFt = new FormattedText(
                    _bannerText,
                    CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight,
                    TrackTypeface,
                    11.5,
                    Brushes.White,
                    1.0);
            }

            double alpha = (_bannerTimer < 1.2) ? Math.Max(0.0, _bannerTimer / 1.2) : 1.0;
            double bob = Math.Sin(AnimTime * 3.2) * 2.0;
            double padX = 10.0;
            double padY = 4.0;
            double w = _bannerFt.Width + padX * 2;
            double h = _bannerFt.Height + padY * 2;
            double x = Math.Round((StageWidth - w) * 0.5);
            double y = Math.Round(6.0 + bob);

            dc.PushOpacity(alpha);
            dc.DrawRoundedRectangle(
                PixelArt.GetBrush(Color.FromArgb(228, 18, 22, 34)),
                PixelArt.GetPen(Color.FromArgb(210, accentCol.R, accentCol.G, accentCol.B), 1.2),
                new Rect(x, y, Math.Round(w), Math.Round(h)),
                8, 8);
            dc.DrawText(_bannerFt, new Point(Math.Round(x + padX), Math.Round(y + padY)));
            dc.Pop();
        }
    }
}
