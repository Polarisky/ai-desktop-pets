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
    /// Dynamic 1..4 pet stage engine supporting Antigravity Cat, Codex Dragon, Claude Crab, and DeepSeek Whale!
    /// Pre-allocates all 4 PetEntity instances once at startup (zero per-frame heap allocations).
    /// Automatically widens the stage cleanly when 3 or 4 AI tools are active simultaneously!
    /// </summary>
    public class StageEngine
    {
        // Pre-allocated pool indexed by (int)AgentKind (0..3) — zero GC pressure when roster changes!
        private readonly PetEntity[] _petPool = new PetEntity[4];
        private readonly List<PetEntity> _activePets = new List<PetEntity>(4);
        private readonly List<AgentSnapshot> _activeSnaps = new List<AgentSnapshot>(4);
        private readonly double?[] _targetXs = new double?[4];
        private readonly bool?[] _faceRights = new bool?[4];
        private readonly PetEntity[] _drawOrderBuf = new PetEntity[4];
        private int _configuredSlotCount = 2;
        private int _currentPixelScale = 4;

        public IList<PetEntity> ActivePets { get { return _activePets; } }
        public IList<AgentSnapshot> ActiveSnapshots { get { return _activeSnaps; } }
        public int ActivePetCount { get { return _activePets.Count; } }
        public PetEntity Cat { get { return _activePets.Count > 0 ? _activePets[0] : _petPool[0]; } }
        public PetEntity Dragon { get { return _activePets.Count > 1 ? _activePets[1] : Cat; } }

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

        // Smart Solo Co-Pilot Companion state (for 2-pet stages where only 1 AI is running)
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

        private AuraTheme _currentTheme = AuraTheme.ObsidianClassic;

        // Guest companion (QQ Penguin / WeChat Green Bubble) visual state
        private GuestKind _renderedGuest = GuestKind.None;
        private double _guestPresence;
        private double _guestX;
        private double _guestInteractTimer;
        private bool _guestLeaving;

        private double _particleEmitTimer;
        private double _musicNoteTimer;
        private double _sleepParticleTimer;
        private const int MaxParticles = 56;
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

        private MusicSnapshot _musicSnap = new MusicSnapshot { AppName = "汽水音乐", PlayerKind = MusicPlayerKind.SodaMusic };
        private GuestSnapshot _guestSnap = new GuestSnapshot { ActiveGuest = GuestKind.None };

        private static readonly Color ObsidianAccent     = Color.FromRgb(94, 234, 212);
        private static readonly Color SakuraAccent       = Color.FromRgb(148, 242, 220);
        private static readonly Color AlertAura          = Color.FromRgb(255, 118, 96);

        private static readonly Color NetEaseRed         = Color.FromRgb(255, 107, 129);
        private static readonly Color QQMusicEmerald     = Color.FromRgb(49, 194, 124);
        private static readonly Color SodaMint           = Color.FromRgb(94, 234, 212);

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
            return AgentRegistry.GetAuraColor(kind, theme);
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
                case MusicPlayerKind.NetEaseCloudMusic: return NetEaseRed;
                case MusicPlayerKind.QQMusic:           return QQMusicEmerald;
                case MusicPlayerKind.SodaMusic:
                default:                                return SodaMint;
            }
        }

        public StageEngine(int pixelScale)
        {
            Theatre = new SynergyTheatre();
            for (int i = 0; i < 4; i++)
            {
                _petPool[i] = new PetEntity((AgentKind)i, 80 + i * 60, 101 + i * 101, i);
            }
            _activePets.Add(_petPool[(int)AgentKind.Antigravity]);
            _activePets.Add(_petPool[(int)AgentKind.Codex]);
            _activeSnaps.Add(new AgentSnapshot { Kind = AgentKind.Antigravity, Activity = PetActivity.Idle });
            _activeSnaps.Add(new AgentSnapshot { Kind = AgentKind.Codex, Activity = PetActivity.Idle });

            ResizeForScale(pixelScale, true, 2);
        }

        public static double ComputeStageWidth(int pixelScale, int petCount)
        {
            double s = pixelScale;
            if (petCount >= 4) return Math.Max(460.0, Math.Round(122.0 * s));
            if (petCount == 3) return Math.Max(364.0, Math.Round(96.0 * s));
            if (petCount == 1) return Math.Max(252.0, Math.Round(64.0 * s));
            return Math.Max(268.0, Math.Round(72.0 * s));
        }

        public void ResizeForScale(int pixelScale, bool resetPositions, int slotCount = -1)
        {
            _currentPixelScale = pixelScale;
            if (slotCount < 1) slotCount = Math.Max(1, _activePets.Count);
            _configuredSlotCount = Math.Max(1, Math.Min(4, slotCount));

            double s = pixelScale;
            StageWidth = ComputeStageWidth(pixelScale, _configuredSlotCount);
            // Extra vertical headroom when 3-4 pets stack into a tower!
            double petAreaH = Math.Round((_configuredSlotCount >= 4 ? 36.0 : 31.0) * s);
            double barReserve = 34.0;
            StageHeight = petAreaH + barReserve;
            FloorY = petAreaH - Math.Round(2.5 * s);

            double barW = Math.Min(StageWidth - 12.0, Math.Max(240.0, Math.Min(330.0, StageWidth * 0.90)));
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

            MiniMusicRect = new Rect(Math.Round(barX + barW - 25.0), Math.Round(barY + 1.0), 24.0, 24.0);

            double textLeft = MusicBarRect.Left + 23.0;
            double textMaxW = Math.Max(30.0, PrevBtnRect.Left - textLeft - 4.0);
            _trackClipGeo = new RectangleGeometry(new Rect(textLeft, MusicBarRect.Top + 2.0, textMaxW, MusicBarRect.Height - 4.0));
            _trackClipGeo.Freeze();

            if (resetPositions)
            {
                PlaceActivePetsInLanes(s);
                _guestX = StageWidth * 0.5;
            }
            else
            {
                EnforceLaneBounds(s);
            }
        }

        private void PlaceActivePetsInLanes(double s)
        {
            int n = Math.Max(1, _activePets.Count);
            double minX = 9.5 * s;
            double maxX = StageWidth - 9.5 * s;
            double span = Math.Max(10.0, maxX - minX);
            for (int i = 0; i < _activePets.Count; i++)
            {
                double laneCenter = minX + span * (i + 0.5) / n;
                _activePets[i].X = laneCenter;
                _activePets[i].FacingRight = (i < n / 2);
            }
        }

        /// <summary>
        /// Backward-compatible 2-pet helper (used by preview panels).
        /// </summary>
        public void ApplySnapshots(AgentSnapshot leftSnap, AgentSnapshot rightSnap, MusicSnapshot music, GuestSnapshot guest)
        {
            var list = new List<AgentSnapshot>(2)
            {
                leftSnap ?? new AgentSnapshot { Kind = AgentKind.Antigravity, Activity = PetActivity.Offline },
                rightSnap ?? new AgentSnapshot { Kind = AgentKind.Codex, Activity = PetActivity.Offline }
            };
            ApplyActiveRoster(list, music, guest, _currentPixelScale);
        }

        /// <summary>
        /// Updates the live 1..4 pet roster dynamically. Returns true if stage dimensions changed!
        /// </summary>
        public bool ApplyActiveRoster(IList<AgentSnapshot> rosterSnaps, MusicSnapshot music, GuestSnapshot guest, int pixelScale)
        {
            _musicSnap = music ?? new MusicSnapshot { AppName = L10n.T("音乐", "Music"), PlayerKind = MusicPlayerKind.SodaMusic };
            _guestSnap = guest ?? new GuestSnapshot { ActiveGuest = GuestKind.None };

            if (rosterSnaps == null || rosterSnaps.Count == 0) return false;

            int prevCount = _activePets.Count;
            int prevMask = 0;
            for (int i = 0; i < _activePets.Count; i++) prevMask |= (1 << (int)_activePets[i].Kind);

            int newCount = Math.Min(4, rosterSnaps.Count);
            int targetSlotBucket = Math.Max(1, newCount);
            bool sizeChanged = (targetSlotBucket != _configuredSlotCount) || (pixelScale != _currentPixelScale);

            _activePets.Clear();
            _activeSnaps.Clear();
            for (int i = 0; i < newCount; i++)
            {
                var snap = rosterSnaps[i];
                var pet = _petPool[(int)snap.Kind];
                pet.SlotIndex = i;
                _activePets.Add(pet);
                _activeSnaps.Add(snap);
            }

            if (sizeChanged)
            {
                ResizeForScale(pixelScale, false, targetSlotBucket);
            }

            // If a brand-new pet joined the stage, place it cleanly into its new lane with a happy pop-in!
            double s = pixelScale;
            double minX = 9.5 * s;
            double maxX = StageWidth - 9.5 * s;
            double span = Math.Max(10.0, maxX - minX);
            for (int i = 0; i < _activePets.Count; i++)
            {
                var pet = _activePets[i];
                bool isNewArrival = (prevCount > 0) && ((prevMask & (1 << (int)pet.Kind)) == 0);
                if (isNewArrival)
                {
                    pet.X = minX + span * (i + 0.5) / _activePets.Count;
                    pet.Elevation = 0;
                    pet.Jump(145.0);
                    SpawnBurst(pet.X, FloorY - 10.0 * s, "star", GetAuraColorFor(pet.Kind, _currentTheme), 4);
                }
            }

            return sizeChanged;
        }

        public bool ShouldShowMusicWidget(AppSettings settings, bool isHoveringStage)
        {
            var mode = (MusicBarVisibility)settings.MusicBarMode;
            if (mode == MusicBarVisibility.Hidden) return false;
            if (mode == MusicBarVisibility.Always) return true;
            if (!_musicSnap.IsAppRunning) return false;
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
            for (int i = 0; i < _activePets.Count; i++) _activePets[i].TriggerSquash(1.16);
        }

        public void TriggerTrackSwitchCelebration(int pixelScale)
        {
            double s = pixelScale;
            for (int i = 0; i < _activePets.Count; i++)
            {
                var p = _activePets[i];
                p.Jump(125.0);
                SpawnBurst(p.X, FloorY - p.Elevation - 10.0 * s, (i % 2 == 0) ? "note1" : "note2",
                    (i % 2 == 0) ? GetMusicAccentColor() : GetAuraColorFor(p.Kind, _currentTheme), 2);
            }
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
                for (int i = 0; i < _activePets.Count; i++)
                {
                    if (!_activePets[i].IsDragged) _activePets[i].OnClicked();
                }
            }
        }

        public bool IsHighMotion
        {
            get
            {
                if (IsDualSynergy || IsMusicDancing || IsFeedingSnack || _soloBusyElapsed > 0.0 || _guestPresence > 0.01 || _particles.Count > 0)
                    return true;
                for (int i = 0; i < _activePets.Count; i++)
                {
                    var p = _activePets[i];
                    if (p.Activity == PetActivity.Working || p.Activity == PetActivity.NeedsAttention ||
                        p.Activity == PetActivity.Completed || p.Elevation > 0.5 || p.IsDragged || p.HappyTimer > 0)
                        return true;
                }
                return false;
            }
        }

        public bool IsQuietIdle
        {
            get
            {
                if (IsDualSynergy || IsMusicDancing || IsFeedingSnack || _guestPresence > 0.01) return false;
                for (int i = 0; i < _activePets.Count; i++)
                {
                    var p = _activePets[i];
                    if ((p.Activity != PetActivity.Idle && p.Activity != PetActivity.Offline) ||
                        !p.IsLoafing || p.HappyTimer > 0 || p.IsDragged)
                        return false;
                }
                return true;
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
                SpawnBurst(pet.X, FloorY - pet.Elevation - 12.0 * s, "star", petCol, 5);
                SpawnBurst(pet.X, FloorY - pet.Elevation - 10.0 * s, "star", accentCol, 4);
                Color catTextCol = (_currentTheme == AuraTheme.SakuraMacaron) ? Color.FromRgb(255, 206, 228) : Color.FromRgb(220, 206, 255);
                EmitTheatreParticle(pet.X, FloorY - pet.Elevation - 14.0 * s, "text", L10n.T("✨ 喵!", "✨ Meow!"), catTextCol, Math.Max(10.0, s * 2.5));
            }
            else if (pet.Kind == AgentKind.Claude)
            {
                SpawnBurst(pet.X, FloorY - pet.Elevation - 12.0 * s, "star", petCol, 5);
                SpawnBurst(pet.X, FloorY - pet.Elevation - 9.0 * s, "dot", Color.FromRgb(255, 214, 152), 5);
                EmitTheatreParticle(pet.X, FloorY - pet.Elevation - 14.0 * s, "text", L10n.T("🦀 咔嚓!", "🦀 Snip!"), Color.FromRgb(255, 190, 152), Math.Max(10.0, s * 2.5));
            }
            else if (pet.Kind == AgentKind.DeepSeek)
            {
                // Sparkling DeepSeek Whale pixel water fountain splash!
                for (int i = 0; i < 8; i++)
                {
                    double spread = (i - 3.5) * 14.0;
                    AddParticle(new PixelParticle
                    {
                        X = pet.X + (_rng.NextDouble() - 0.5) * 3.0 * s,
                        Y = FloorY - pet.Elevation - 10.5 * s,
                        Vx = spread,
                        Vy = -54.0 - _rng.NextDouble() * 34.0,
                        MaxLife = 0.72,
                        Kind = (i % 2 == 0) ? "dot" : "star",
                        Color = (i % 2 == 0) ? Color.FromRgb(124, 232, 255) : Color.FromRgb(224, 252, 255),
                        Size = Math.Max(1.8, s * 0.52)
                    });
                }
                EmitTheatreParticle(pet.X, FloorY - pet.Elevation - 15.0 * s, "text", L10n.T("🐋 噗通!", "🐋 Splash!"), Color.FromRgb(154, 238, 255), Math.Max(10.0, s * 2.5));
            }
            else
            {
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
            if (_particles.Count >= MaxParticles) _particles.RemoveAt(0);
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
            Color accentCol = GetThemeAccentColor(_currentTheme);

            if (_bannerTimer > 0)
            {
                _bannerTimer -= dt;
                if (_bannerTimer <= 0) DismissBanner();
            }

            int n = _activePets.Count;
            if (n == 0) return;

            double s = settings.PixelScale;
            double minX = 9.5 * s;
            double maxX = StageWidth - 9.5 * s;
            double midX = StageWidth * 0.5;
            double span = Math.Max(12.0, maxX - minX);

            // Inspect how many onstage agents are running / busy / dragged
            bool anyDemo = false;
            bool anyDragged = false;
            int runningCount = 0;
            int busyCount = 0;
            int singleRunningIdx = -1;

            for (int i = 0; i < n; i++)
            {
                var snap = _activeSnaps[i];
                if (string.Equals(snap.Channel, "Demo", StringComparison.OrdinalIgnoreCase)) anyDemo = true;
                if (_activePets[i].IsDragged) anyDragged = true;
                if (snap.ProcessRunning) { runningCount++; singleRunningIdx = i; }
                if (snap.IsBusy) busyCount++;
            }

            // Solo Co-Pilot mode activates when 2 pets are onstage and only 1 agent is running!
            bool soloMode = settings.SoloCompanionMode && !anyDemo && n == 2 && runningCount == 1;
            IsSoloCompanionActive = soloMode;

            bool effectiveSynergy;
            if (soloMode)
            {
                int partnerIdx = (singleRunningIdx == 0) ? 1 : 0;
                var liveSnap = _activeSnaps[singleRunningIdx];
                if (liveSnap.IsBusy)
                {
                    if (!anyDragged)
                    {
                        if (_soloBusyElapsed <= 0.0001) { _soloCheerTimer = 1.2; _soloCheerCount = 0; }
                        _soloBusyElapsed += dt;
                    }
                }
                else
                {
                    _soloBusyElapsed = 0; _soloCheerTimer = 0; _soloCheerCount = 0;
                }

                bool soloSynergy = liveSnap.IsBusy && _soloBusyElapsed >= 5.5;
                effectiveSynergy = soloSynergy && !anyDragged;

                _activePets[singleRunningIdx].SetActivity(liveSnap.Activity, liveSnap.CurrentTool);
                PetActivity partnerAct = soloSynergy
                    ? PetActivity.Working
                    : (liveSnap.Activity == PetActivity.Completed ? PetActivity.Completed : PetActivity.Idle);
                _activePets[partnerIdx].SetActivity(partnerAct, "");

                if (liveSnap.Activity == PetActivity.Completed)
                {
                    if (!_wasSoloCompleted)
                    {
                        _wasSoloCompleted = true;
                        for (int i = 0; i < n; i++)
                            SpawnBurst(_activePets[i].X, FloorY - _activePets[i].Elevation - 10.5 * s, "star", GetAuraColorFor(_activePets[i].Kind, _currentTheme), 5);
                    }
                }
                else
                {
                    _wasSoloCompleted = false;
                }
            }
            else
            {
                _soloBusyElapsed = 0; _soloCheerTimer = 0; _soloCheerCount = 0; _wasSoloCompleted = false;
                effectiveSynergy = (busyCount >= 2) && !anyDragged;
                for (int i = 0; i < n; i++)
                {
                    _activePets[i].SetActivity(_activeSnaps[i].Activity, _activeSnaps[i].CurrentTool);
                }
            }

            bool dancing = settings.EnableMusicDance && _musicSnap.IsPlaying;
            IsMusicDancing = dancing;
            IsDualSynergy = effectiveSynergy;
            IsStackingNow = false;

            for (int i = 0; i < n; i++)
            {
                var p = _activePets[i];
                p.IsMusicDancing = dancing;
                p.IsDualSynergy = effectiveSynergy;
                p.IsStackedOnPartner = false;
                p.HasPartnerStackedOnMe = false;
                p.StackTier = 0;
                _targetXs[i] = null;
                _faceRights[i] = null;
            }

            UpdateSnackFeeding(dt, s, midX, effectiveSynergy);
            UpdateGuestPresence(dt, s, midX, effectiveSynergy, busyCount > 0);

            if (effectiveSynergy)
            {
                Theatre.Update(dt, StageWidth, FloorY, s, settings, _activePets, EmitTheatreParticle, _targetXs, _faceRights);
                IsStackingNow = Theatre.IsStackingNow;
            }
            else
            {
                Theatre.Reset();
                if (IsFeedingSnack)
                {
                    // All active pets gather neatly around the snack in center!
                    int leftCount = n / 2;
                    for (int i = 0; i < n; i++)
                    {
                        if (i < leftCount)
                        {
                            int r = (leftCount - 1) - i;
                            _targetXs[i] = Math.Max(minX, midX - (10.0 + r * 14.5) * s);
                            _faceRights[i] = true;
                        }
                        else
                        {
                            int r = i - leftCount;
                            _targetXs[i] = Math.Min(maxX, midX + (10.0 + r * 14.5) * s);
                            _faceRights[i] = false;
                        }
                    }
                }
                else if (soloMode && _activeSnaps[singleRunningIdx].IsBusy)
                {
                    int partnerIdx = (singleRunningIdx == 0) ? 1 : 0;
                    double l0Min, l0Max, l1Min, l1Max;
                    GetLaneBounds(0, 2, minX, span, s, out l0Min, out l0Max);
                    GetLaneBounds(1, 2, minX, span, s, out l1Min, out l1Max);

                    if (singleRunningIdx == 1)
                    {
                        _targetXs[1] = (l1Min + l1Max) * 0.5; _faceRights[1] = false;
                        _targetXs[0] = Math.Max(l0Min, l0Max - 1.5 * s); _faceRights[0] = true;
                    }
                    else
                    {
                        _targetXs[0] = (l0Min + l0Max) * 0.5; _faceRights[0] = true;
                        _targetXs[1] = Math.Min(l1Max, l1Min + 1.5 * s); _faceRights[1] = false;
                    }

                    PetEntity companionPet = _activePets[partnerIdx];
                    Color cheerCol = GetAuraColorFor(companionPet.Kind, _currentTheme);
                    _soloCheerTimer += dt;
                    if (_soloCheerTimer >= 1.85 && !companionPet.IsDragged)
                    {
                        _soloCheerTimer = 0;
                        _soloCheerCount++;
                        companionPet.OnClicked();
                        if (_soloCheerCount % 2 == 1)
                        {
                            EmitTheatreParticle(companionPet.X, FloorY - companionPet.Elevation - 13.5 * s, "text", L10n.T("加油!", "Go!"), cheerCol, Math.Max(9.5, s * 2.5));
                            EmitTheatreParticle(companionPet.X, FloorY - companionPet.Elevation - 11.0 * s, "heart", "", SnackHeartPink, Math.Max(1.6, s * 0.48));
                        }
                        else
                        {
                            SpawnBurst(companionPet.X, FloorY - companionPet.Elevation - 11.0 * s, "heart", SnackHeartPink, 3);
                        }
                    }
                }
                else if (busyCount == 1)
                {
                    if (n == 1)
                    {
                        // Solo pet + mini laptop centered cleanly on stage!
                        _targetXs[0] = midX - 3.5 * s;
                        _faceRights[0] = true;
                    }
                    else
                    {
                        for (int i = 0; i < n; i++)
                        {
                            if (_activeSnaps[i].IsBusy)
                            {
                                double lMin, lMax;
                                GetLaneBounds(i, n, minX, span, s, out lMin, out lMax);
                                _targetXs[i] = (lMin + lMax) * 0.5;
                                _faceRights[i] = (i < n / 2);
                            }
                        }
                    }
                }
                else if (_renderedGuest != GuestKind.None && _guestPresence > 0.3 && !dancing)
                {
                    if (n == 1)
                    {
                        _targetXs[0] = Math.Max(minX, midX - 10.5 * s);
                        _faceRights[0] = true;
                    }
                    else
                    {
                        int leftCount = n / 2;
                        for (int i = 0; i < n; i++)
                        {
                            if (i < leftCount)
                            {
                                int r = (leftCount - 1) - i;
                                _targetXs[i] = Math.Max(minX, midX - (16.0 + r * 14.5) * s);
                                _faceRights[i] = true;
                            }
                            else
                            {
                                int r = i - leftCount;
                                _targetXs[i] = Math.Min(maxX, midX + (16.0 + r * 14.5) * s);
                                _faceRights[i] = false;
                            }
                        }
                    }
                }
            }

            for (int i = 0; i < n; i++)
            {
                double lMin, lMax;
                GetLaneBounds(i, n, minX, span, s, out lMin, out lMax);
                _activePets[i].Update(dt, lMin, lMax, _targetXs[i], _faceRights[i], AnimTime);
            }

            if (!IsStackingNow && !anyDragged)
            {
                EnforceLaneBounds(s);
            }

            UpdateParticles(dt, s, accentCol);
        }

        private static void GetLaneBounds(int idx, int n, double minX, double span, double s, out double lMin, out double lMax)
        {
            if (n <= 1)
            {
                lMin = minX;
                lMax = minX + span;
                return;
            }
            double seg = span / n;
            double pad = Math.Min(2.5 * s, seg * 0.14);
            lMin = minX + idx * seg + (idx == 0 ? 0 : pad);
            lMax = minX + (idx + 1) * seg - (idx == n - 1 ? 0 : pad);
            if (lMax < lMin + 2.0)
            {
                double c = minX + (idx + 0.5) * seg;
                lMin = c - 1.0;
                lMax = c + 1.0;
            }
        }

        private void EnforceLaneBounds(double s)
        {
            int n = _activePets.Count;
            if (n == 0) return;
            double minX = 9.5 * s;
            double maxX = StageWidth - 9.5 * s;
            double minGap = Math.Min(16.5 * s, (maxX - minX) / Math.Max(1, n - 1));

            for (int i = 0; i < n; i++)
            {
                if (_activePets[i].X < minX) _activePets[i].X = minX;
                if (_activePets[i].X > maxX) _activePets[i].X = maxX;
            }
            for (int i = 1; i < n; i++)
            {
                if (_activePets[i].X - _activePets[i - 1].X < minGap)
                {
                    double mid = (_activePets[i - 1].X + _activePets[i].X) * 0.5;
                    _activePets[i - 1].X = Math.Max(minX, mid - minGap * 0.5);
                    _activePets[i].X = Math.Min(maxX, _activePets[i - 1].X + minGap);
                }
            }
            for (int i = n - 2; i >= 0; i--)
            {
                if (_activePets[i + 1].X > maxX) _activePets[i + 1].X = maxX;
                if (_activePets[i + 1].X - _activePets[i].X < minGap)
                {
                    _activePets[i].X = Math.Max(minX, _activePets[i + 1].X - minGap);
                }
            }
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
            if (t < 0.24) { double u = t / 0.24; return FloorY - 14.0 * s * (1.0 - u * u); }
            if (t < 0.36) { double u = (t - 0.24) / 0.12; return FloorY - Math.Sin(u * Math.PI) * 3.0 * s; }
            double u2 = (t - 0.36) / 0.06;
            return FloorY - Math.Sin(u2 * Math.PI) * 0.9 * s;
        }

        private void UpdateSnackFeeding(double dt, double s, double midX, bool inSynergy)
        {
            if (_activeSnack == SnackKind.None) return;

            _snackTimer += dt;
            int biteStage = GetSnackBiteStage();

            if (_snackTimer >= SnackDropDuration && _snackTimer < SnackTotalDuration)
            {
                _snackCrumbTimer += dt;
                if (_snackCrumbTimer >= 0.38)
                {
                    _snackCrumbTimer = 0;
                    if (!inSynergy)
                    {
                        for (int i = 0; i < _activePets.Count; i++)
                        {
                            if (!_activePets[i].IsDragged) _activePets[i].TriggerSquash(0.85);
                        }
                    }
                    EmitSnackCrumbs(midX, s, _activeSnack);
                }

                if (biteStage != _lastSnackBiteStage)
                {
                    _lastSnackBiteStage = biteStage;
                    int idx = (biteStage == 1) ? 0 : (_activePets.Count - 1);
                    if (idx >= 0 && idx < _activePets.Count)
                    {
                        var p = _activePets[idx];
                        EmitTheatreParticle(p.X, FloorY - p.Elevation - 11.5 * s, "heart", "", SnackHeartPink, Math.Max(1.6, s * 0.48));
                    }
                }
            }

            if (_snackTimer >= SnackTotalDuration)
            {
                string praise = PickSnackPraiseText(_activeSnack);
                SpawnBurst(midX, FloorY - 10.0 * s, "heart", SnackHeartPink, 6);
                EmitTheatreParticle(midX, FloorY - 13.5 * s, "text", praise, SnackTextPink, Math.Max(10.0, s * 2.5));
                if (!inSynergy)
                {
                    for (int i = 0; i < _activePets.Count; i++)
                    {
                        if (!_activePets[i].IsDragged) _activePets[i].OnClicked();
                    }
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
                case SnackKind.Strawberry: c1 = Color.FromRgb(255, 108, 132); c2 = Color.FromRgb(255, 206, 218); break;
                case SnackKind.MilkTea:    c1 = Color.FromRgb(230, 184, 132); c2 = Color.FromRgb(78, 56, 48);    break;
                case SnackKind.DriedFish:  c1 = Color.FromRgb(236, 198, 134); c2 = Color.FromRgb(180, 212, 236); break;
                default:                   c1 = SnackHeartPink; c2 = GetThemeAccentColor(_currentTheme);         break;
            }
            for (int i = 0; i < 2; i++)
            {
                AddParticle(new PixelParticle
                {
                    X = midX + (_rng.NextDouble() - 0.5) * 6.0 * s,
                    Y = FloorY - 3.2 * s,
                    Vx = (_rng.NextDouble() - 0.5) * 46.0,
                    Vy = -26.0 - _rng.NextDouble() * 22.0,
                    Life = 0, MaxLife = 0.48, Kind = "dot",
                    Color = (i == 0) ? c1 : c2,
                    Size = Math.Max(1.6, s * 0.45)
                });
            }
        }

        private string PickSnackPraiseText(SnackKind kind)
        {
            switch (kind)
            {
                case SnackKind.Strawberry: return (_rng.Next(2) == 0) ? L10n.T("好甜~", "Sweet~") : L10n.T("谢谢贴贴!", "Yum ♥");
                case SnackKind.MilkTea:    return (_rng.Next(2) == 0) ? L10n.T("超好喝!", "So good!") : L10n.T("谢谢贴贴!", "Yum ♥");
                case SnackKind.DriedFish:  return (_rng.Next(2) == 0) ? L10n.T("真香!", "Tasty!") : L10n.T("谢谢贴贴!", "Yum ♥");
                default:                   return L10n.T("好甜~", "Yum ♥");
            }
        }

        private void UpdateGuestPresence(double dt, double s, double midX, bool inSynergy, bool anyBusy)
        {
            GuestKind targetGuest = _guestSnap.ActiveGuest;
            _guestLeaving = _guestSnap.IsLeaving;

            if (targetGuest != GuestKind.None)
            {
                if (_renderedGuest != targetGuest) { _renderedGuest = targetGuest; _guestPresence = 0.01; }
                double goal = _guestLeaving ? 0.35 : 1.0;
                _guestPresence += (goal - _guestPresence) * Math.Min(1.0, dt * 5.0);
            }
            else
            {
                _guestPresence -= dt * 2.2;
                if (_guestPresence <= 0) { _guestPresence = 0; _renderedGuest = GuestKind.None; }
            }

            if (_renderedGuest != GuestKind.None && _guestPresence > 0.05)
            {
                double desiredX;
                if ((inSynergy && Theatre.ActiveScene != SynergyScene.PlayfulStacking) || IsFeedingSnack || _activePets.Count >= 3)
                    desiredX = StageWidth - 7.5 * s;
                else if (_activePets.Count == 1)
                    desiredX = midX + 10.5 * s;
                else
                    desiredX = midX;
                _guestX += (desiredX - _guestX) * Math.Min(1.0, dt * 6.0);

                _guestInteractTimer += dt;
                if (_guestInteractTimer >= 2.4 && !_guestLeaving)
                {
                    _guestInteractTimer = 0;
                    if (_renderedGuest == GuestKind.QQPenguin)
                    {
                        if (anyBusy)
                        {
                            EmitTheatreParticle(_guestX, FloorY - 11.5 * s, "text", L10n.T("加油!", "Cheer!"), Color.FromRgb(255, 198, 108), Math.Max(9.5, s * 2.5));
                        }
                        else
                        {
                            EmitTheatreParticle(_guestX, FloorY - 11.5 * s, "heart", "", Color.FromRgb(255, 132, 146), Math.Max(1.6, s * 0.48));
                            if (_activePets.Count > 0) _activePets[_rng.Next(_activePets.Count)].TriggerSquash(1.12);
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
                            for (int i = 0; i < _activePets.Count; i++) _activePets[i].TriggerSquash(1.10);
                        }
                    }
                }
            }
        }

        private void UpdateParticles(double dt, double s, Color accentCol)
        {
            _particleEmitTimer += dt;
            double emitPeriod = IsDualSynergy ? 0.22 : 0.30;

            if (_particleEmitTimer >= emitPeriod && _activePets.Count > 0)
            {
                _particleEmitTimer = 0;
                if (IsDualSynergy)
                {
                    double midX = StageWidth * 0.5;
                    if (Theatre.ActiveScene == SynergyScene.PlayfulStacking)
                    {
                        PetEntity randPet = _activePets[_rng.Next(_activePets.Count)];
                        Color c = (_rng.Next(3) == 0) ? accentCol : GetAuraColorFor(randPet.Kind, _currentTheme);
                        AddParticle(new PixelParticle
                        {
                            X = midX + (_rng.NextDouble() - 0.5) * 18.0 * s,
                            Y = FloorY - (10.0 + _rng.NextDouble() * 12.0) * s,
                            Vx = (_rng.NextDouble() - 0.5) * 26.0,
                            Vy = -26.0 - _rng.NextDouble() * 28.0,
                            MaxLife = 0.95,
                            Kind = (_rng.Next(2) == 0) ? "star" : "dot",
                            Color = c,
                            Size = Math.Max(1.6, s * 0.48)
                        });
                    }
                    else if (Theatre.ActiveScene == SynergyScene.SideBySideCoding)
                    {
                        string[] syms = { "</>", "⚡", "✦", "{}" };
                        bool textMode = _rng.Next(3) == 0;
                        PetEntity randPet = _activePets[_rng.Next(_activePets.Count)];
                        AddParticle(new PixelParticle
                        {
                            X = randPet.X + (_rng.NextDouble() - 0.5) * 10.0 * s,
                            Y = FloorY - 7.5 * s - _rng.NextDouble() * 4.0 * s,
                            Vx = (_rng.NextDouble() - 0.5) * 30.0,
                            Vy = -28.0 - _rng.NextDouble() * 25.0,
                            MaxLife = 0.9,
                            Kind = textMode ? "text" : ((_rng.Next(2) == 0) ? "bolt" : "star"),
                            Text = syms[_rng.Next(syms.Length)],
                            Color = GetAuraColorFor(randPet.Kind, _currentTheme),
                            Size = Math.Max(1.5, s * 0.45)
                        });
                    }
                }
                else
                {
                    for (int i = 0; i < _activePets.Count; i++)
                    {
                        var p = _activePets[i];
                        EmitSoloWorkParticle(p, GetAuraColorFor(p.Kind, _currentTheme), s);
                    }
                }
            }

            if (IsMusicDancing && _activePets.Count > 0)
            {
                _musicNoteTimer += dt;
                if (_musicNoteTimer >= 0.42)
                {
                    _musicNoteTimer = 0;
                    PetEntity emitter = _activePets[_rng.Next(_activePets.Count)];
                    Color noteCol = (_rng.Next(2) == 0) ? GetMusicAccentColor() : GetAuraColorFor(emitter.Kind, _currentTheme);
                    AddParticle(new PixelParticle
                    {
                        X = emitter.X + (_rng.NextDouble() - 0.5) * 12.0 * s,
                        Y = FloorY - emitter.Elevation - 11.5 * s,
                        Vx = (_rng.NextDouble() - 0.5) * 22.0,
                        Vy = -24.0 - _rng.NextDouble() * 18.0,
                        MaxLife = 1.15,
                        Kind = (_rng.Next(2) == 0) ? "note1" : "note2",
                        Color = noteCol,
                        Size = Math.Max(1.6, s * 0.50)
                    });
                }
            }

            _sleepParticleTimer += dt;
            if (_sleepParticleTimer >= 1.45)
            {
                _sleepParticleTimer = 0;
                for (int i = 0; i < _activePets.Count; i++)
                {
                    var p = _activePets[i];
                    Color sc = GetAuraColorFor(p.Kind, _currentTheme);
                    EmitSleepParticle(p, Color.FromArgb(220, (byte)Math.Min(255, sc.R + 40), (byte)Math.Min(255, sc.G + 40), (byte)Math.Min(255, sc.B + 40)), s);
                }
            }

            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.Life += dt;
                if (p.Life >= p.MaxLife) { _particles.RemoveAt(i); continue; }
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
                    Vx = 6.0, Vy = -14.0, MaxLife = 1.6,
                    Kind = "text",
                    Text = (_rng.Next(2) == 0) ? "z" : "Z",
                    Color = color,
                    Size = Math.Max(10.0, s * 2.7)
                });
            }
        }

        public void Render(DrawingContext dc, AppSettings settings, bool isHoveringStage)
        {
            int n = _activePets.Count;
            if (n == 0) return;

            double s = settings.PixelScale;
            _currentTheme = (AuraTheme)settings.AuraThemeMode;
            Color accentCol = GetThemeAccentColor(_currentTheme);
            Color musicAccent = GetMusicAccentColor();

            // 1. Floor Auras
            if (settings.ShowAura)
            {
                if (IsDualSynergy)
                {
                    double minPetX = _activePets[0].X;
                    double maxPetX = _activePets[n - 1].X;
                    double midX = (minPetX + maxPetX) * 0.5;
                    double spanRx = Math.Max(13.0 * s, Math.Abs(maxPetX - minPetX) * 0.5 + 10.0 * s);
                    Color leftCol = GetAuraColorFor(_activePets[0].Kind, _currentTheme);
                    Color rightCol = GetAuraColorFor(_activePets[n - 1].Kind, _currentTheme);
                    PixelArt.DrawFloorAura(dc, midX - 2.0 * s, FloorY + 1.0, spanRx, 2.8 * s, leftCol, 0.90, AnimTime, true);
                    PixelArt.DrawFloorAura(dc, midX + 2.0 * s, FloorY + 1.0, spanRx * 0.88, 2.4 * s, rightCol, 0.88, AnimTime + 1.1, true);
                }
                else
                {
                    for (int i = 0; i < n; i++)
                    {
                        var p = _activePets[i];
                        DrawPetAura(dc, p, GetAuraColorFor(p.Kind, _currentTheme), accentCol, s);
                    }
                }
            }

            // 2. Grounding shadows
            for (int i = 0; i < n; i++) DrawShadow(dc, _activePets[i], s);

            // 3. Behind-pet props (Synergy Theatre props OR Solo Laptops)
            if (IsDualSynergy)
            {
                Theatre.RenderBehindPets(dc, StageWidth, FloorY, s, _activePets, AnimTime);
            }
            else if (!IsFeedingSnack)
            {
                for (int i = 0; i < n; i++)
                {
                    var p = _activePets[i];
                    if (p.Activity == PetActivity.Working && !p.IsDragged)
                    {
                        double lx = p.FacingRight ? (p.X + 7.0 * s) : (p.X - 13.0 * s);
                        PixelArt.DrawMiniLaptop(dc, Math.Round(lx), Math.Round(FloorY - 3.0 * s), s, (i % 2 == 1), AnimTime + i * 0.3);
                    }
                }
            }

            // 4. Guest Companion (QQ Penguin / WeChat Green Bubble)
            RenderGuestCompanion(dc, s);

            // 5. Draw all active pets (sorted bottom-to-top by StackTier so 2/3/4-tier tower overlaps cleanly!)
            for (int i = 0; i < n; i++) _drawOrderBuf[i] = _activePets[i];
            if (IsStackingNow)
            {
                for (int i = 0; i < n - 1; i++)
                {
                    for (int j = i + 1; j < n; j++)
                    {
                        if (_drawOrderBuf[j].StackTier < _drawOrderBuf[i].StackTier)
                        {
                            var tmp = _drawOrderBuf[i];
                            _drawOrderBuf[i] = _drawOrderBuf[j];
                            _drawOrderBuf[j] = tmp;
                        }
                    }
                }
            }
            for (int i = 0; i < n; i++)
            {
                DrawPet(dc, _drawOrderBuf[i], settings, s, n);
            }

            // 5b. Interactive Snack Prop
            if (IsFeedingSnack)
            {
                double snackCx = StageWidth * 0.5;
                double snackY = GetSnackDrawY(s);
                double elevRatio = Math.Max(0.4, 1.0 - (FloorY - snackY) / (18.0 * s));
                dc.DrawEllipse(PixelArt.GetBrush(Color.FromArgb(68, 12, 14, 24)), null, new Point(snackCx, FloorY + 0.5), 4.2 * s * elevRatio, 1.0 * s * elevRatio);
                PixelArtExtras.DrawSnackProp(dc, snackCx, snackY, s, _activeSnack, GetSnackBiteStage(), AnimTime);
            }

            // 6. Synergy Theatre foreground gear & enemies
            if (IsDualSynergy)
            {
                Theatre.RenderInFrontOfPets(dc, FloorY, s, _activePets, AnimTime);
            }

            // 7. Overhead badges
            if (settings.ShowStatusBadges)
            {
                PetEntity firstBusy = null;
                for (int i = 0; i < n; i++)
                {
                    var p = _activePets[i];
                    DrawOverheadBadge(dc, p, GetAuraColorFor(p.Kind, _currentTheme), s, n);
                    if (firstBusy == null && _activeSnaps[i].IsBusy) firstBusy = p;
                }
                if (_renderedGuest == GuestKind.WeChatBubble && _guestPresence > 0.5 && firstBusy != null)
                {
                    PixelArtExtras.DrawMiniBusySign(dc, firstBusy.X, FloorY - firstBusy.Elevation - 16.5 * s, s);
                }
            }

            // 8. Floating particles, Mini Pomodoro & Health Banner
            RenderParticles(dc, s);
            if (settings.EnablePomodoro && settings.HealthRemindMinutes > 0 && PomodoroRemainingSeconds > 0 && !HasActiveBanner)
            {
                RenderPomodoroPill(dc, accentCol);
            }
            if (HasActiveBanner)
            {
                RenderHealthBanner(dc, accentCol);
            }

            // 9. Collapsible Dynamic Music Widget
            if (ShouldShowMusicWidget(settings, isHoveringStage))
            {
                if (settings.MusicBarCollapsed)
                {
                    bool cubeHover = (HoveredMusicBtn == MusicButtonHit.MiniCube);
                    PixelArtExtras.DrawMiniMusicNoteCube(dc, MiniMusicRect, _musicSnap.IsPlaying, cubeHover, AnimTime, musicAccent);
                    if (cubeHover) RenderMiniCubeTrackPeek(dc, musicAccent);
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
                _cachedTrackFt = new FormattedText(peek, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, TrackTypeface, 10.5, Brushes.White, 1.0);
            }
            double padX = 7.0, padY = 3.0;
            double w = _cachedTrackFt.Width + padX * 2;
            double h = _cachedTrackFt.Height + padY * 2;
            double x = Math.Max(4.0, MiniMusicRect.Left - w - 6.0);
            double y = Math.Round(MiniMusicRect.Top + (MiniMusicRect.Height - h) * 0.5);
            dc.DrawRoundedRectangle(PixelArt.GetBrush(Color.FromArgb(224, 18, 20, 32)), PixelArt.GetPen(Color.FromArgb(190, accent.R, accent.G, accent.B), 1.0), new Rect(Math.Round(x), y, Math.Round(w), Math.Round(h)), 6, 6);
            dc.DrawText(_cachedTrackFt, new Point(Math.Round(x + padX), Math.Round(y + padY)));
        }

        private void RenderGuestCompanion(DrawingContext dc, double s)
        {
            if (_renderedGuest == GuestKind.None || _guestPresence <= 0.03) return;
            bool anyBusy = false;
            for (int i = 0; i < _activeSnaps.Count; i++) if (_activeSnaps[i].IsBusy) { anyBusy = true; break; }

            dc.PushOpacity(Math.Min(1.0, _guestPresence));
            if (_guestPresence < 0.98)
            {
                var st = new ScaleTransform(_guestPresence, _guestPresence, _guestX, FloorY);
                st.Freeze();
                dc.PushTransform(st);
            }

            if (_renderedGuest == GuestKind.QQPenguin) PixelArtExtras.DrawQQPenguin(dc, _guestX, FloorY, s, AnimTime, anyBusy, _guestLeaving);
            else if (_renderedGuest == GuestKind.WeChatBubble) PixelArtExtras.DrawWeChatBubble(dc, _guestX, FloorY, s, AnimTime, anyBusy, _guestLeaving);

            if (_guestPresence < 0.98) dc.Pop();
            dc.Pop();
        }

        private void RenderMusicBar(DrawingContext dc, Color accent)
        {
            var r = MusicBarRect;
            Color borderCol = _musicSnap.IsPlaying
                ? Color.FromArgb(195, accent.R, accent.G, accent.B)
                : Color.FromArgb(145, 146, 154, 190);
            dc.DrawRoundedRectangle(PixelArt.GetBrush(Color.FromArgb(215, 16, 18, 28)), PixelArt.GetPen(borderCol, 1.0), r, 8.0, 8.0);
            PixelArt.DrawMiniEqualizer(dc, r.Left + 8.0, r.Bottom - 7.0, _musicSnap.IsPlaying, AnimTime, accent);

            double textLeft = r.Left + 23.0;
            double textMaxW = Math.Max(30.0, PrevBtnRect.Left - textLeft - 4.0);
            string track = _musicSnap.DisplayTrack;

            if (_cachedTrackFt == null || _cachedTrackText != track || _cachedTrackPlaying != _musicSnap.IsPlaying)
            {
                _cachedTrackText = track;
                _cachedTrackPlaying = _musicSnap.IsPlaying;
                _cachedTrackFt = new FormattedText(track, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, TrackTypeface, 11.0,
                    PixelArt.GetBrush(_musicSnap.IsPlaying ? Color.FromRgb(236, 244, 255) : Color.FromRgb(176, 184, 206)), 1.0);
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

            if (HoveredMusicBtn == MusicButtonHit.Collapse)
                dc.DrawRoundedRectangle(PixelArt.GetBrush(Color.FromArgb(110, 130, 148, 210)), null, CollapseBtnRect, 5.0, 5.0);
            PixelArtExtras.DrawCollapseButtonIcon(dc, CollapseBtnRect.Left + CollapseBtnRect.Width * 0.5, CollapseBtnRect.Top + CollapseBtnRect.Height * 0.5,
                HoveredMusicBtn == MusicButtonHit.Collapse ? Colors.White : Color.FromRgb(166, 176, 206));
        }

        private static void DrawMediaBtn(DrawingContext dc, Rect rect, string iconKind, bool hovered, bool activeAccent, Color accentColor)
        {
            if (hovered) dc.DrawRoundedRectangle(PixelArt.GetBrush(Color.FromArgb(110, 130, 148, 210)), null, rect, 5.0, 5.0);
            else if (activeAccent) dc.DrawRoundedRectangle(PixelArt.GetBrush(Color.FromArgb(55, accentColor.R, accentColor.G, accentColor.B)), null, rect, 5.0, 5.0);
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
                case PetActivity.Offline:        intensity = (pet.IsMusicDancing || IsFeedingSnack) ? 0.55 : 0.0; break;
                case PetActivity.Idle:           intensity = pet.IsMusicDancing ? 0.65 : (pet.IsLoafing ? 0.14 : 0.25); break;
                case PetActivity.Thinking:       intensity = 0.65; break;
                case PetActivity.Working:        intensity = 0.92; beam = true; break;
                case PetActivity.NeedsAttention: intensity = 0.95; beam = true; break;
                case PetActivity.Completed:      intensity = 0.80; break;
            }
            if (pet.IsMusicDancing && pet.Activity == PetActivity.Idle)
            {
                double beatPulse = 0.72 + 0.28 * Math.Abs(Math.Sin(AnimTime * 1.96 * Math.PI));
                PixelArt.DrawFloorAura(dc, pet.X, FloorY + 1.0, 9.8 * s * beatPulse, 2.2 * s, accentColor, 0.58, AnimTime, false);
            }
            if ((pet.HappyTimer > 0 || IsFeedingSnack) && intensity < 0.55) intensity = 0.55;
            PixelArt.DrawFloorAura(dc, pet.X, FloorY + 1.0, 9.5 * s, 2.2 * s, c, intensity, AnimTime + pet.SlotIndex * 1.1, beam);
        }

        private void DrawShadow(DrawingContext dc, PetEntity pet, double s)
        {
            if (pet.IsStackedOnPartner) return;
            double shrink = Math.Max(0.45, 1.0 - pet.Elevation / (26.0 * s));
            dc.DrawEllipse(PixelArt.GetBrush(Color.FromArgb(75, 10, 12, 22)), null, new Point(pet.X, FloorY + 0.5), 6.5 * s * shrink, 1.3 * s * shrink);
        }

        private void DrawPet(DrawingContext dc, PetEntity pet, AppSettings settings, double s, int totalOnStage)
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
            bool cape = IsStackingNow && (pet.StackTier == totalOnStage - 1) && pet.IsStackedOnPartner;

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

            bool wearingTheatreHat = IsDualSynergy &&
                (Theatre.ActiveScene == SynergyScene.BugBattle ||
                 Theatre.ActiveScene == SynergyScene.RocketBuild ||
                 Theatre.ActiveScene == SynergyScene.ObsidianAlchemy);

            if (pet.Kind == AgentKind.Antigravity)
            {
                PixelArt.DrawPurpleCat(dc, originX, originY, s, pet.FacingRight, pose, eyes, AnimTime, blush, cape, opacity);
            }
            else if (pet.Kind == AgentKind.Claude)
            {
                PixelArt.DrawOrangeCrab(dc, originX, originY, s, pet.FacingRight, pose, eyes, AnimTime, blush, cape, opacity);
            }
            else if (pet.Kind == AgentKind.DeepSeek)
            {
                bool spoutBoost = !wearingTheatreHat && (pet.Activity == PetActivity.Working || IsDualSynergy || fullDance || pet.HappyTimer > 0);
                PixelArt.DrawBlueWhale(dc, originX, originY, s, pet.FacingRight, pose, eyes, AnimTime, blush, spoutBoost, cape, opacity);
            }
            else
            {
                bool flameBoost = (pet.Activity == PetActivity.Working || IsDualSynergy || fullDance);
                PixelArt.DrawWhiteDragon(dc, originX, originY, s, pet.FacingRight, pose, eyes, AnimTime, blush, flameBoost, cape, opacity);
            }

            if (settings.AccessoryMode != (int)AccessoryStyle.None && !wearingTheatreHat)
            {
                double accFootY = footY + ((pose == PetPose.Loaf) ? 2.0 * s : 0.0);
                if (opacity < 0.999) dc.PushOpacity(opacity);
                PixelArtExtras.DrawAccessory(dc, pet.X, accFootY, s, pet.FacingRight, pet.Kind, (AccessoryStyle)settings.AccessoryMode, AnimTime);
                if (opacity < 0.999) dc.Pop();
            }

            while (pushes-- > 0) dc.Pop();
        }

        private void DrawOverheadBadge(DrawingContext dc, PetEntity pet, Color campColor, double s, int totalOnStage)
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
                    dc.DrawRectangle(PixelArt.GetBrush(dcColor), null,
                        new Rect(Math.Round(pet.X + (i - 1) * dotSize * 1.9 - dotSize * 0.5), Math.Round(headY + dy), dotSize, dotSize));
                }
            }
            else if (IsDualSynergy && pet.IsStackedOnPartner && pet.StackTier == totalOnStage - 1)
            {
                double bob = Math.Sin(AnimTime * 5.0) * 2.2;
                PixelArt.DrawPixelIcon(dc, pet.X, headY - 1.2 * s + bob, Math.Max(1.8, s * 0.65), "star", Color.FromRgb(255, 224, 110), 0.98);
            }
        }

        private void RenderParticles(DrawingContext dc, double s)
        {
            for (int i = 0; i < _particles.Count; i++)
            {
                var p = _particles[i];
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
                    double fSize = Math.Round(Math.Max(9.0, p.Size > 5 ? p.Size : s * 2.5));
                    string cacheKey = p.Text + "|" + p.Color.R + "," + p.Color.G + "," + p.Color.B + "|" + fSize;
                    FormattedText ft;
                    if (!_particleTextCache.TryGetValue(cacheKey, out ft))
                    {
                        if (_particleTextCache.Count > 64) _particleTextCache.Clear();
                        ft = new FormattedText(p.Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, PixelTypeface, fSize, PixelArt.GetBrush(p.Color), 1.0);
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
                _cachedPomoFt = new FormattedText(txt, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, PixelTypeface, 10.5, PixelArt.GetBrush(Color.FromRgb(255, 224, 214)), 1.0);
            }
            double padX = 6.0, padY = 2.5;
            double w = Math.Round(_cachedPomoFt.Width + padX * 2);
            double h = Math.Round(_cachedPomoFt.Height + padY * 2);
            double x = Math.Round(StageWidth - w - 6.0);
            double y = 5.0;

            dc.DrawRoundedRectangle(PixelArt.GetBrush(Color.FromArgb(196, 22, 22, 34)), PixelArt.GetPen(Color.FromArgb(165, 255, 134, 114), 1.0), new Rect(x, y, w, h), 6, 6);
            dc.DrawText(_cachedPomoFt, new Point(Math.Round(x + padX), Math.Round(y + padY)));
        }

        private void RenderHealthBanner(DrawingContext dc, Color accentCol)
        {
            if (_bannerFt == null)
            {
                _bannerFt = new FormattedText(_bannerText, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, TrackTypeface, 11.5, Brushes.White, 1.0);
            }
            double alpha = (_bannerTimer < 1.2) ? Math.Max(0.0, _bannerTimer / 1.2) : 1.0;
            double bob = Math.Sin(AnimTime * 3.2) * 2.0;
            double padX = 10.0, padY = 4.0;
            double w = _bannerFt.Width + padX * 2;
            double h = _bannerFt.Height + padY * 2;
            double x = Math.Round((StageWidth - w) * 0.5);
            double y = Math.Round(6.0 + bob);

            dc.PushOpacity(alpha);
            dc.DrawRoundedRectangle(PixelArt.GetBrush(Color.FromArgb(228, 18, 22, 34)), PixelArt.GetPen(Color.FromArgb(210, accentCol.R, accentCol.G, accentCol.B), 1.2), new Rect(x, y, Math.Round(w), Math.Round(h)), 8, 8);
            dc.DrawText(_bannerFt, new Point(Math.Round(x + padX), Math.Round(y + padY)));
            dc.Pop();
        }
    }
}
