using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace AiDesktopPets
{
    public class StageCanvas : FrameworkElement
    {
        private readonly StageEngine _engine;
        private readonly Func<AppSettings> _getSettings;
        private readonly Func<PetEntity> _getHoveredPet;
        private readonly Func<bool> _getHoveringStage;
        private readonly Func<AgentSnapshot> _getAgySnap;
        private readonly Func<AgentSnapshot> _getCodexSnap;

        private static readonly Typeface PillTypeface = new Typeface(
            new FontFamily("Microsoft YaHei UI, Segoe UI"),
            FontStyles.Normal,
            FontWeights.SemiBold,
            FontStretches.Normal);

        private string _cachedPillText;
        private FormattedText _cachedPillFt;

        public StageCanvas(
            StageEngine engine,
            Func<AppSettings> getSettings,
            Func<PetEntity> getHoveredPet,
            Func<bool> getHoveringStage,
            Func<AgentSnapshot> getAgySnap,
            Func<AgentSnapshot> getCodexSnap)
        {
            _engine = engine;
            _getSettings = getSettings;
            _getHoveredPet = getHoveredPet;
            _getHoveringStage = getHoveringStage;
            _getAgySnap = getAgySnap;
            _getCodexSnap = getCodexSnap;
            SnapsToDevicePixels = true;
            RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            var settings = _getSettings();
            _engine.Render(dc, settings, _getHoveringStage());

            var hovered = _getHoveredPet();
            if (hovered != null && !hovered.IsDragged)
            {
                var snap = (hovered.Kind == AgentKind.Antigravity) ? _getAgySnap() : _getCodexSnap();
                string statusText = FormatHoverPill(hovered.Kind, snap, hovered.IsMusicDancing);
                DrawHoverPill(dc, hovered.X, _engine.FloorY - hovered.Elevation - 16.5 * settings.PixelScale, statusText, hovered.Kind == AgentKind.Antigravity);
            }
        }

        private static string FormatHoverPill(AgentKind kind, AgentSnapshot snap, bool dancing)
        {
            string name = (kind == AgentKind.Antigravity) ? "Antigravity" : "Codex";
            string st;
            switch (snap.Activity)
            {
                case PetActivity.Offline: st = dancing ? "听歌热舞中" : "未运行"; break;
                case PetActivity.Idle: st = dancing ? "听歌热舞中" : "待机中"; break;
                case PetActivity.Thinking: st = "思考中..."; break;
                case PetActivity.Working:
                    st = string.IsNullOrEmpty(snap.CurrentTool) ? "工作中" : ("工作: " + snap.CurrentTool);
                    break;
                case PetActivity.NeedsAttention: st = "需要确认/关注!"; break;
                case PetActivity.Completed: st = "已完成!"; break;
                default: st = "待机"; break;
            }
            return name + " · " + st;
        }

        private void DrawHoverPill(DrawingContext dc, double cx, double cy, string text, bool purpleAccent)
        {
            if (_cachedPillFt == null || _cachedPillText != text)
            {
                _cachedPillText = text;
                _cachedPillFt = new FormattedText(
                    text,
                    CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight,
                    PillTypeface,
                    11.0,
                    Brushes.White,
                    1.0);
            }

            double padX = 8.0;
            double padY = 3.5;
            double w = _cachedPillFt.Width + padX * 2;
            double h = _cachedPillFt.Height + padY * 2;
            double x = Math.Max(4.0, Math.Min(_engine.StageWidth - w - 4.0, cx - w * 0.5));
            double y = Math.Max(4.0, cy - h);

            Color border = purpleAccent ? Color.FromArgb(200, 166, 146, 250) : Color.FromArgb(200, 255, 208, 118);
            var bg = PixelArt.GetBrush(Color.FromArgb(212, 18, 20, 30));
            var pen = PixelArt.GetPen(border, 1.0);
            dc.DrawRoundedRectangle(bg, pen, new Rect(Math.Round(x), Math.Round(y), Math.Round(w), Math.Round(h)), 6, 6);
            dc.DrawText(_cachedPillFt, new Point(Math.Round(x + padX), Math.Round(y + padY)));
        }
    }

    public class MainWindow : Window
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WM_NCHITTEST = 0x0084;
        private const int HTTRANSPARENT = -1;
        private const int HTCLIENT = 1;

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("kernel32.dll")]
        private static extern bool SetProcessWorkingSetSize(IntPtr hProcess, IntPtr minSize, IntPtr maxSize);

        private readonly AppSettings _settings;
        private readonly DailyStats _stats;
        private readonly StageEngine _engine;
        private readonly StateMonitor _monitor;
        private readonly MusicMonitor _musicMonitor;
        private readonly AppPresenceMonitor _presenceMonitor;
        private readonly StageCanvas _canvas;
        private readonly DispatcherTimer _timer;
        private readonly Stopwatch _clock = new Stopwatch();
        private double _lastTickSeconds;
        private double _idleRenderAccum;

        // Stability, Fullscreen Pause, Startup Greeting & Gentle Health Reminder timers
        private DispatcherTimer _startupGreetTimer;
        private DateTime _lastFullscreenCheckUtc = DateTime.MinValue;
        private bool _pausedForFullscreen;
        private double _healthRemindElapsedSec;
        private int _healthRemindIndex;
        private static readonly string[] HealthReminders =
        {
            "💧 坐久啦，喝口温水润润喉吧~",
            "🌸 眨眨眼睛看看远处，保护视力哦~",
            "🐱 伸个大大的懒腰，放松一下肩膀吧~",
            "🍵 起来走两步吧，紫猫白龙帮你看屏幕~"
        };
        private DateTime _lastLateNightNoticeUtc = DateTime.MinValue;
        private PetActivity _prevAgyActivity = PetActivity.Idle;
        private PetActivity _prevCodexActivity = PetActivity.Idle;
        private DateTime _lastPetClickUtc = DateTime.MinValue;
        private PetEntity _lastClickedPet;
        private StatsWindow _statsWindow;

        private AgentSnapshot _agySnap = new AgentSnapshot { Kind = AgentKind.Antigravity, Activity = PetActivity.Idle };
        private AgentSnapshot _codexSnap = new AgentSnapshot { Kind = AgentKind.Codex, Activity = PetActivity.Idle };
        private MusicSnapshot _musicSnap = new MusicSnapshot { AppName = "音乐" };
        private GuestSnapshot _guestSnap = new GuestSnapshot { ActiveGuest = GuestKind.None };

        // Interaction state
        private PetEntity _hoveredPet;
        private bool _mouseInsideInteractive;
        private DateTime _hoverGraceUntilUtc = DateTime.MinValue;

        private PetEntity _draggedPet;
        private PetEntity _pressedPetForStageDrag;
        private bool _pressedGuest;
        private bool _draggingStage;
        private MusicButtonHit _pressedMusicBtn;
        private Point _dragStartScreen;
        private double _stageStartLeft;
        private double _stageStartTop;
        private Point _petDragOffset;
        private DateTime _mouseDownTime;

        // Tray icon & menus
        private Forms.NotifyIcon _trayIcon;
        private Forms.ContextMenuStrip _trayMenu;
        private Forms.ToolStripMenuItem _statusMenuItem;
        private Forms.ToolStripMenuItem _musicStatusMenuItem;
        private Forms.ToolStripMenuItem _musicPlayPauseItem;
        private Forms.ToolStripMenuItem _musicCollapseItem;
        private Forms.ToolStripMenuItem _danceMenuItem;
        private Forms.ToolStripMenuItem _anyPlayerMenuItem;
        private Forms.ToolStripMenuItem _fullscreenPauseMenuItem;
        private Forms.ToolStripMenuItem _auraMenuItem;
        private Forms.ToolStripMenuItem _badgeMenuItem;
        private Forms.ToolStripMenuItem _topmostMenuItem;
        private Forms.ToolStripMenuItem _clickThroughMenuItem;
        private Forms.ToolStripMenuItem _autoStartMenuItem;
        private Forms.ToolStripMenuItem[] _accessoryItems;
        private Forms.ToolStripMenuItem[] _auraThemeItems;
        private Forms.ToolStripMenuItem _soloCompanionMenuItem;
        private Forms.ToolStripMenuItem[] _musicBarModeItems;
        private Forms.ToolStripMenuItem[] _sceneToggleItems;
        private Forms.ToolStripMenuItem[] _guestDwellItems;
        private Forms.ToolStripMenuItem[] _healthRemindItems;
        private readonly System.Collections.Generic.List<Tuple<Forms.ToolStripMenuItem, Func<bool>>> _demoChecks =
            new System.Collections.Generic.List<Tuple<Forms.ToolStripMenuItem, Func<bool>>>();
        private DateTime _lastTrayTextUpdate = DateTime.MinValue;

        public MainWindow()
        {
            _settings = AppSettings.Load();
            _stats = DailyStats.Load();
            _engine = new StageEngine(_settings.PixelScale);
            _engine.Theatre.OnBugDefeated = () => { if (_monitor.DemoMode == DemoOverrideMode.Live) _stats.BugsDefeated++; };
            _engine.Theatre.OnRocketLaunched = () => { if (_monitor.DemoMode == DemoOverrideMode.Live) _stats.RocketsLaunched++; };
            _monitor = new StateMonitor(_settings.UdpPort);
            _musicMonitor = new MusicMonitor { AllowAnyMediaPlayer = _settings.AllowAnyMediaPlayer };
            _presenceMonitor = new AppPresenceMonitor(_settings.GuestTriggerSeconds);

            Title = "AI Desktop Pets";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            Topmost = _settings.Topmost;

            Width = _engine.StageWidth;
            Height = _engine.StageHeight;

            _canvas = new StageCanvas(
                _engine,
                () => _settings,
                () => _hoveredPet,
                IsHoveringStageOrGrace,
                () => _agySnap,
                () => _codexSnap);
            Content = _canvas;

            SourceInitialized += OnSourceInitialized;
            Loaded += OnLoaded;
            Closed += OnClosed;

            MouseMove += OnStageMouseMove;
            MouseLeave += OnStageMouseLeave;
            MouseLeftButtonDown += OnStageMouseLeftDown;
            MouseLeftButtonUp += OnStageMouseLeftUp;
            MouseRightButtonUp += OnStageMouseRightUp;
            LostMouseCapture += OnLostMouseCapture;

            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;

            SetupTrayIcon();

            _clock.Start();
            _timer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromMilliseconds(33)
            };
            _timer.Tick += OnFrameTick;
        }

        private bool IsHoveringStageOrGrace()
        {
            return _mouseInsideInteractive || _draggingStage || DateTime.UtcNow < _hoverGraceUntilUtc;
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW);

            var src = HwndSource.FromHwnd(hwnd);
            if (src != null)
            {
                src.AddHook(WndProc);
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_NCHITTEST)
            {
                if (_settings.ClickThrough)
                {
                    handled = true;
                    return new IntPtr(HTTRANSPARENT);
                }

                if (_draggedPet != null || _draggingStage)
                {
                    handled = true;
                    return new IntPtr(HTCLIENT);
                }

                int sx = (short)(lParam.ToInt64() & 0xFFFF);
                int sy = (short)((lParam.ToInt64() >> 16) & 0xFFFF);
                Point local = PointFromScreen(new Point(sx, sy));

                bool hitPet = HitTestInteractive(local) != null;
                bool hitGuest = _engine.GetGuestHitBounds(_settings.PixelScale).Contains(local);
                bool hitMusic = _engine.HitTestMusicWidget(local, _settings, IsHoveringStageOrGrace()) != MusicButtonHit.None;
                bool hitBridge = IsHoveringStageOrGrace() &&
                                 _engine.ShouldShowMusicWidget(_settings, true) &&
                                 !_settings.MusicBarCollapsed &&
                                 local.X >= _engine.MusicBarRect.Left && local.X <= _engine.MusicBarRect.Right &&
                                 local.Y >= _engine.FloorY - 4.0 && local.Y <= _engine.MusicBarRect.Bottom;

                handled = true;
                return new IntPtr((hitPet || hitGuest || hitMusic || hitBridge) ? HTCLIENT : HTTRANSPARENT);
            }
            return IntPtr.Zero;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ApplyWindowDockPosition();
            _monitor.Start();
            _musicMonitor.Start();
            _presenceMonitor.Start();
            _timer.Start();

            _startupGreetTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) };
            _startupGreetTimer.Tick += OnStartupGreetTick;
            _startupGreetTimer.Start();
        }

        private void OnStartupGreetTick(object sender, EventArgs e)
        {
            if (_startupGreetTimer != null)
            {
                _startupGreetTimer.Stop();
                _startupGreetTimer.Tick -= OnStartupGreetTick;
                _startupGreetTimer = null;
            }
            if (!_pausedForFullscreen)
            {
                _engine.ShowBanner(GetTimeGreeting(), 5.5);
            }
        }

        private static string GetTimeGreeting()
        {
            DateTime now = DateTime.Now;
            int mins = now.Hour * 60 + now.Minute;
            if (mins >= 5 * 60 && mins < 11 * 60 + 30) return "☀️ 早安呀，今天也要元气满满~";
            if (mins >= 11 * 60 + 30 && mins < 14 * 60) return "🍱 中午好呀，记得好好吃午饭哦~";
            if (mins >= 14 * 60 && mins < 18 * 60 + 30) return "🍵 下午好呀，累了就听听歌吧~";
            if (mins >= 18 * 60 + 30 && mins < 23 * 60) return "✨ 晚上好呀，今天也辛苦啦~";
            return "🌙 夜深啦，注意早点休息哦~";
        }

        private void OnClosed(object sender, EventArgs e)
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            if (_startupGreetTimer != null)
            {
                _startupGreetTimer.Stop();
                _startupGreetTimer.Tick -= OnStartupGreetTick;
                _startupGreetTimer = null;
            }
            _timer.Stop();
            _monitor.Dispose();
            _musicMonitor.Dispose();
            _presenceMonitor.Dispose();
            if (_statsWindow != null) { try { _statsWindow.Close(); } catch { } }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                if (_trayIcon.Icon != null) { try { _trayIcon.Icon.Dispose(); } catch { } }
                _trayIcon.Dispose();
            }
            if (_trayMenu != null)
            {
                try { _trayMenu.Dispose(); } catch { }
            }
            _stats.SaveIfDue(true);
            _settings.Save();
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    _lastTickSeconds = _clock.Elapsed.TotalSeconds;
                    ApplyWindowDockPosition();
                }));
            }
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(ApplyWindowDockPosition));
        }

        private void GetDpiFactors(out double dpiX, out double dpiY)
        {
            dpiX = 1.0;
            dpiY = 1.0;
            var source = PresentationSource.FromVisual(this);
            if (source != null && source.CompositionTarget != null)
            {
                dpiX = source.CompositionTarget.TransformFromDevice.M11;
                dpiY = source.CompositionTarget.TransformFromDevice.M22;
            }
        }

        private void ApplyWindowDockPosition()
        {
            double dpiX, dpiY;
            GetDpiFactors(out dpiX, out dpiY);

            DockAnchor mode = (DockAnchor)_settings.AnchorMode;

            if (mode == DockAnchor.Custom && !double.IsNaN(_settings.CustomLeft) && !double.IsNaN(_settings.CustomTop))
            {
                double vLeft = SystemParameters.VirtualScreenLeft;
                double vTop = SystemParameters.VirtualScreenTop;
                double vRight = vLeft + SystemParameters.VirtualScreenWidth;
                double vBottom = vTop + SystemParameters.VirtualScreenHeight;
                if (_settings.CustomLeft >= vLeft - Width * 0.6 && _settings.CustomLeft <= vRight - Width * 0.4 &&
                    _settings.CustomTop >= vTop - 20 && _settings.CustomTop <= vBottom - 20)
                {
                    Left = _settings.CustomLeft;
                    Top = _settings.CustomTop;
                    return;
                }
            }

            var screens = Forms.Screen.AllScreens;
            Forms.Screen target = Forms.Screen.PrimaryScreen;
            if (_settings.MonitorIndex >= 0 && _settings.MonitorIndex < screens.Length)
            {
                target = screens[_settings.MonitorIndex];
            }

            double waLeft = target.WorkingArea.Left * dpiX;
            double waTop = target.WorkingArea.Top * dpiY;
            double waWidth = target.WorkingArea.Width * dpiX;
            double waHeight = target.WorkingArea.Height * dpiY;

            double bottomAlignedTop = waTop + waHeight - Height + 2;
            double topAlignedTop = waTop + 6;

            switch (mode)
            {
                case DockAnchor.TopRight:
                    Left = waLeft + waWidth - Width - 18;
                    Top = topAlignedTop;
                    break;
                case DockAnchor.TopLeft:
                    Left = waLeft + 18;
                    Top = topAlignedTop;
                    break;
                case DockAnchor.BottomLeft:
                    Left = waLeft + 24;
                    Top = bottomAlignedTop;
                    break;
                case DockAnchor.BottomCenter:
                    Left = waLeft + (waWidth - Width) * 0.5;
                    Top = bottomAlignedTop;
                    break;
                default:
                    Left = waLeft + waWidth - Width - 24;
                    Top = bottomAlignedTop;
                    break;
            }
        }

        private void SnapToNearestScreenEdges()
        {
            double dpiX, dpiY;
            GetDpiFactors(out dpiX, out dpiY);
            double cxPx = (Left + Width * 0.5) / dpiX;
            double cyPx = (Top + Height * 0.5) / dpiY;
            var screen = Forms.Screen.FromPoint(new Drawing.Point((int)cxPx, (int)cyPx));

            double waLeft = screen.WorkingArea.Left * dpiX;
            double waTop = screen.WorkingArea.Top * dpiY;
            double waRight = waLeft + screen.WorkingArea.Width * dpiX;
            double waBottom = waTop + screen.WorkingArea.Height * dpiY;

            const double snapDist = 16.0;
            if (Math.Abs(Left - waLeft) < snapDist) Left = waLeft + 6;
            else if (Math.Abs((Left + Width) - waRight) < snapDist) Left = waRight - Width - 6;

            if (Math.Abs(Top - waTop) < snapDist) Top = waTop + 4;
            else if (Math.Abs((Top + Height) - waBottom) < snapDist) Top = waBottom - Height + 2;
        }

        private void OnFrameTick(object sender, EventArgs e)
        {
            DateTime utcNow = DateTime.UtcNow;

            // Fullscreen game/movie/presentation smart pause (0% CPU & auto-hide!)
            if (_settings.AutoHideFullscreen && (utcNow - _lastFullscreenCheckUtc).TotalSeconds >= 1.5)
            {
                _lastFullscreenCheckUtc = utcNow;
                bool isFs = FullscreenDetector.IsFullscreenAppActive();
                if (isFs && !_pausedForFullscreen)
                {
                    _pausedForFullscreen = true;
                    Visibility = Visibility.Hidden;
                    _timer.Interval = TimeSpan.FromMilliseconds(1000);
                    return;
                }
                else if (!isFs && _pausedForFullscreen)
                {
                    _pausedForFullscreen = false;
                    Visibility = Visibility.Visible;
                    _timer.Interval = TimeSpan.FromMilliseconds(33);
                    _lastTickSeconds = _clock.Elapsed.TotalSeconds;
                }
            }
            if (_pausedForFullscreen) return;

            double now = _clock.Elapsed.TotalSeconds;
            double dt = now - _lastTickSeconds;
            if (dt <= 0) dt = 0.033;
            if (dt > 0.1) dt = 0.1;
            _lastTickSeconds = now;

            _monitor.GetSnapshots(out _agySnap, out _codexSnap);
            _musicSnap = _musicMonitor.GetSnapshot();
            _guestSnap = _presenceMonitor.GetSnapshot();
            _engine.ApplySnapshots(_agySnap, _codexSnap, _musicSnap, _guestSnap);
            _engine.Update(dt, _settings);

            // Tally daily work & completion stats (only in Live mode)
            if (_monitor.DemoMode == DemoOverrideMode.Live)
            {
                _stats.EnsureToday();
                if (_agySnap.IsBusy) _stats.AgyWorkSeconds += dt;
                if (_codexSnap.IsBusy) _stats.CodexWorkSeconds += dt;
                if (_agySnap.IsBusy && _codexSnap.IsBusy) _stats.DualSynergySeconds += dt;
                if (_agySnap.Activity == PetActivity.Completed && _prevAgyActivity != PetActivity.Completed) _stats.AgyCompletedCount++;
                if (_codexSnap.Activity == PetActivity.Completed && _prevCodexActivity != PetActivity.Completed) _stats.CodexCompletedCount++;
                _prevAgyActivity = _agySnap.Activity;
                _prevCodexActivity = _codexSnap.Activity;
                _stats.SaveIfDue(false);
            }

            // Gentle Health / Drink-Water / Stretch Reminder
            if (_settings.HealthRemindMinutes > 0)
            {
                _healthRemindElapsedSec += dt;
                if (_healthRemindElapsedSec >= _settings.HealthRemindMinutes * 60.0)
                {
                    _healthRemindElapsedSec = 0;
                    TriggerHealthReminder();
                }
            }

            // Warm late-night gentle care reminder (once per hour after 23:30 while busy!)
            DateTime localNow = DateTime.Now;
            if ((localNow.Hour >= 23 && localNow.Minute >= 30 || localNow.Hour < 4) &&
                (_agySnap.IsBusy || _codexSnap.IsBusy) &&
                (utcNow - _lastLateNightNoticeUtc).TotalMinutes >= 60.0)
            {
                _lastLateNightNoticeUtc = utcNow;
                _engine.ShowBanner("🌙 夜深啦，注意早点休息哦~", 10.0);
            }

            double minFrameGap = (_engine.IsHighMotion || _engine.HasActiveBanner || IsHoveringStageOrGrace()) ? 0.0 : (_engine.IsQuietIdle ? 0.22 : 0.062);
            if (minFrameGap > 0.0)
            {
                _idleRenderAccum += dt;
                if (_idleRenderAccum < minFrameGap) return;
                _idleRenderAccum = 0;
            }
            else
            {
                _idleRenderAccum = 0;
            }

            _canvas.InvalidateVisual();

            if ((utcNow - _lastTrayTextUpdate).TotalSeconds >= 1.2)
            {
                _lastTrayTextUpdate = utcNow;
                UpdateTrayTooltipAndStatus();
            }
        }

        private void TriggerHealthReminder()
        {
            string msg = HealthReminders[_healthRemindIndex % HealthReminders.Length];
            _healthRemindIndex++;
            _engine.ShowBanner(msg, 12.0);
            _engine.Cat.Jump(145.0);
            _engine.Dragon.Jump(145.0);
            Color heartColor = (_settings.AuraThemeMode == (int)AuraTheme.SakuraMacaron)
                ? Color.FromRgb(255, 162, 198)
                : Color.FromRgb(94, 234, 212);
            _engine.SpawnBurst(_engine.StageWidth * 0.5, _engine.FloorY - 11.0 * _settings.PixelScale, "heart", heartColor, 5);
        }

        private void FeedPetSnack(SnackKind kind)
        {
            _stats.EnsureToday();
            _stats.SnacksFed++;
            _stats.SaveIfDue(false);
            _engine.FeedSnack(kind, _settings.PixelScale);
        }

        private static void TrimMemoryNow()
        {
            try
            {
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized, true);
                GC.WaitForPendingFinalizers();
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized, true);
                using (var p = Process.GetCurrentProcess())
                {
                    SetProcessWorkingSetSize(p.Handle, (IntPtr)(-1), (IntPtr)(-1));
                }
            }
            catch { }
        }

        private void OpenStatsWindow()
        {
            if (_statsWindow != null && _statsWindow.IsVisible)
            {
                _statsWindow.Activate();
                return;
            }
            _statsWindow = new StatsWindow(
                _stats,
                _agySnap,
                _codexSnap,
                _musicSnap,
                _monitor,
                () => RunCompanionScript("install-hooks.ps1"),
                TrimMemoryNow);
            _statsWindow.Closed += (s, a) => { _statsWindow = null; };
            _statsWindow.Show();
        }

        private PetEntity HitTestInteractive(Point local)
        {
            double s = _settings.PixelScale;
            PetEntity first = _engine.Cat.IsStackedOnPartner ? _engine.Cat : _engine.Dragon;
            PetEntity second = (first == _engine.Cat) ? _engine.Dragon : _engine.Cat;

            if (first.GetHitBounds(_engine.FloorY, s).Contains(local)) return first;
            if (second.GetHitBounds(_engine.FloorY, s).Contains(local)) return second;
            return null;
        }

        private void OnStageMouseMove(object sender, MouseEventArgs e)
        {
            Point local = e.GetPosition(_canvas);
            _mouseInsideInteractive = true;
            _hoverGraceUntilUtc = DateTime.UtcNow.AddMilliseconds(650);

            if (_draggingStage && e.LeftButton == MouseButtonState.Pressed)
            {
                Point screenNow = PointToScreen(local);
                double dx = screenNow.X - _dragStartScreen.X;
                double dy = screenNow.Y - _dragStartScreen.Y;
                double dpiX, dpiY;
                GetDpiFactors(out dpiX, out dpiY);
                Left = _stageStartLeft + dx * dpiX;
                Top = _stageStartTop + dy * dpiY;
                return;
            }

            if (_draggedPet != null && e.LeftButton == MouseButtonState.Pressed)
            {
                double s = _settings.PixelScale;
                double targetX = local.X - _petDragOffset.X;
                double targetElev = Math.Max(0, _engine.FloorY - (local.Y - _petDragOffset.Y));
                _draggedPet.X = Math.Max(8 * s, Math.Min(_engine.StageWidth - 8 * s, targetX));
                _draggedPet.Elevation = Math.Min(_engine.FloorY - 12 * s, targetElev);
                return;
            }

            var musicHit = _engine.HitTestMusicWidget(local, _settings, IsHoveringStageOrGrace());
            _engine.HoveredMusicBtn = musicHit;
            bool handBtn = (musicHit == MusicButtonHit.Prev || musicHit == MusicButtonHit.PlayPause ||
                            musicHit == MusicButtonHit.Next || musicHit == MusicButtonHit.Collapse ||
                            musicHit == MusicButtonHit.MiniCube);
            Cursor = handBtn ? Cursors.Hand : Cursors.Arrow;

            if (musicHit != MusicButtonHit.None)
            {
                _hoveredPet = null;
                return;
            }

            PetEntity hit = HitTestInteractive(local);
            _hoveredPet = hit;
            if (hit != null)
            {
                if (hit.RegisterHoverMove(local.X))
                {
                    _stats.HeadPats++;
                    Color heartColor = (hit.Kind == AgentKind.Antigravity)
                        ? Color.FromRgb(236, 152, 232)
                        : Color.FromRgb(255, 178, 152);
                    _engine.SpawnBurst(hit.X, _engine.FloorY - hit.Elevation - 11.0 * _settings.PixelScale, "heart", heartColor, 3);
                }
            }
        }

        private void OnStageMouseLeave(object sender, MouseEventArgs e)
        {
            _hoveredPet = null;
            _mouseInsideInteractive = false;
            _engine.HoveredMusicBtn = MusicButtonHit.None;
            Cursor = Cursors.Arrow;
            _hoverGraceUntilUtc = DateTime.UtcNow.AddMilliseconds(500);
        }

        private void OnLostMouseCapture(object sender, MouseEventArgs e)
        {
            // Defensive cleanup if UAC/Alt-Tab interrupts a drag mid-flight
            _draggingStage = false;
            _pressedMusicBtn = MusicButtonHit.None;
            _pressedPetForStageDrag = null;
            _pressedGuest = false;
            if (_draggedPet != null)
            {
                _draggedPet.IsDragged = false;
                _draggedPet = null;
            }
        }

        private void OnStageMouseLeftDown(object sender, MouseButtonEventArgs e)
        {
            Point local = e.GetPosition(_canvas);
            _mouseDownTime = DateTime.UtcNow;
            _pressedPetForStageDrag = null;
            _pressedGuest = false;
            _pressedMusicBtn = MusicButtonHit.None;

            // 1. Check Music Widget (Expanded bar buttons OR Collapsed Mini Pixel Note Cube!)
            var musicHit = _engine.HitTestMusicWidget(local, _settings, IsHoveringStageOrGrace());
            if (musicHit == MusicButtonHit.Prev || musicHit == MusicButtonHit.PlayPause ||
                musicHit == MusicButtonHit.Next || musicHit == MusicButtonHit.Collapse ||
                musicHit == MusicButtonHit.MiniCube)
            {
                _pressedMusicBtn = musicHit;
                CaptureMouse();
                return;
            }
            if (musicHit == MusicButtonHit.Body)
            {
                StartStageDrag(local);
                return;
            }

            // 2. Check Guest Companion (QQ Penguin / WeChat Bubble)
            if (_engine.GetGuestHitBounds(_settings.PixelScale).Contains(local))
            {
                _pressedGuest = true;
                StartStageDrag(local);
                return;
            }

            // 3. Check Cat / Dragon
            PetEntity hit = HitTestInteractive(local);
            if (hit != null)
            {
                if (Keyboard.Modifiers == ModifierKeys.Alt)
                {
                    _draggedPet = hit;
                    _draggedPet.IsDragged = true;
                    _petDragOffset = new Point(local.X - hit.X, local.Y - (_engine.FloorY - hit.Elevation));
                    CaptureMouse();
                }
                else
                {
                    _pressedPetForStageDrag = hit;
                    StartStageDrag(local);
                }
            }
        }

        private void StartStageDrag(Point local)
        {
            _draggingStage = true;
            _dragStartScreen = PointToScreen(local);
            _stageStartLeft = Left;
            _stageStartTop = Top;
            CaptureMouse();
        }

        private void OnStageMouseLeftUp(object sender, MouseButtonEventArgs e)
        {
            Point local = e.GetPosition(_canvas);

            if (_pressedMusicBtn != MusicButtonHit.None)
            {
                var btn = _pressedMusicBtn;
                _pressedMusicBtn = MusicButtonHit.None;
                ReleaseMouseCapture();

                if (_engine.HitTestMusicWidget(local, _settings, true) == btn)
                {
                    HandleMusicButtonClick(btn);
                }
                return;
            }

            if (_draggingStage)
            {
                _draggingStage = false;
                PetEntity clickedPet = _pressedPetForStageDrag;
                bool clickedGuest = _pressedGuest;
                _pressedPetForStageDrag = null;
                _pressedGuest = false;
                ReleaseMouseCapture();

                Point screenNow = PointToScreen(local);
                double movedPx = (screenNow - _dragStartScreen).Length;
                if (movedPx < 5.0 && (DateTime.UtcNow - _mouseDownTime).TotalMilliseconds < 280)
                {
                    if (_engine.HasActiveBanner) _engine.DismissBanner();

                    if (clickedGuest)
                    {
                        _engine.OnGuestClicked(_settings.PixelScale);
                    }
                    else if (clickedPet != null)
                    {
                        DateTime nowUtc = DateTime.UtcNow;
                        bool isDoubleClick = (_lastClickedPet == clickedPet) && ((nowUtc - _lastPetClickUtc).TotalMilliseconds < 400);
                        _lastClickedPet = clickedPet;
                        _lastPetClickUtc = nowUtc;

                        if (isDoubleClick)
                        {
                            _engine.TriggerDoubleClickTrick(clickedPet, _settings.PixelScale);
                            _lastClickedPet = null;
                        }
                        else
                        {
                            clickedPet.OnClicked();
                            Color burstColor = (clickedPet.Kind == AgentKind.Antigravity)
                                ? Color.FromRgb(186, 162, 255)
                                : Color.FromRgb(255, 218, 120);
                            _engine.SpawnBurst(clickedPet.X, _engine.FloorY - clickedPet.Elevation - 11.0 * _settings.PixelScale, "star", burstColor, 4);
                        }
                    }
                }
                else
                {
                    SnapToNearestScreenEdges();
                    _settings.AnchorMode = (int)DockAnchor.Custom;
                    _settings.CustomLeft = Left;
                    _settings.CustomTop = Top;
                    _settings.Save();
                }
                return;
            }

            if (_draggedPet != null)
            {
                PetEntity pet = _draggedPet;
                _draggedPet = null;
                pet.IsDragged = false;
                ReleaseMouseCapture();
            }
        }

        private void HandleMusicButtonClick(MusicButtonHit btn)
        {
            if (btn == MusicButtonHit.Collapse)
            {
                _settings.MusicBarCollapsed = true;
                _settings.Save();
                SyncMusicCollapseMenuText();
            }
            else if (btn == MusicButtonHit.MiniCube)
            {
                _settings.MusicBarCollapsed = false;
                _settings.Save();
                SyncMusicCollapseMenuText();
            }
            else if (btn == MusicButtonHit.Prev)
            {
                _musicMonitor.PreviousTrack();
                _engine.TriggerTrackSwitchCelebration(_settings.PixelScale);
            }
            else if (btn == MusicButtonHit.PlayPause)
            {
                _musicMonitor.TogglePlayPause();
                _engine.Cat.TriggerSquash(0.86);
                _engine.Dragon.TriggerSquash(0.86);
            }
            else if (btn == MusicButtonHit.Next)
            {
                _musicMonitor.NextTrack();
                _engine.TriggerTrackSwitchCelebration(_settings.PixelScale);
            }
        }

        private void SyncMusicCollapseMenuText()
        {
            if (_musicCollapseItem != null)
            {
                _musicCollapseItem.Text = _settings.MusicBarCollapsed ? "🔼 展开为迷你切歌条" : "🔽 缩小为像素音符方块";
            }
        }

        private void OnStageMouseRightUp(object sender, MouseButtonEventArgs e)
        {
            UpdateTrayTooltipAndStatus();
            var pt = Forms.Control.MousePosition;
            _trayMenu.Show(pt);
        }

        private void SetupTrayIcon()
        {
            _trayMenu = new Forms.ContextMenuStrip();

            _statusMenuItem = new Forms.ToolStripMenuItem("状态初始化中...") { Enabled = false };
            _musicStatusMenuItem = new Forms.ToolStripMenuItem("🎵 音乐: 检测中...") { Enabled = false };
            _trayMenu.Items.Add(_statusMenuItem);
            _trayMenu.Items.Add(_musicStatusMenuItem);
            _trayMenu.Items.Add("📊 今日战报与程序健康体检...", null, (s, a) => OpenStatsWindow());
            _trayMenu.Items.Add(new Forms.ToolStripSeparator());

            // 0a. Interactive Snack Feeding Submenu
            var snackMenu = new Forms.ToolStripMenuItem("🍓 投喂小零食");
            snackMenu.DropDownItems.Add("🍓 投喂一颗甜草莓", null, (s, a) => FeedPetSnack(SnackKind.Strawberry));
            snackMenu.DropDownItems.Add("🧋 投喂一杯珍珠奶茶", null, (s, a) => FeedPetSnack(SnackKind.MilkTea));
            snackMenu.DropDownItems.Add("🐟 投喂一条小鱼干", null, (s, a) => FeedPetSnack(SnackKind.DriedFish));
            _trayMenu.Items.Add(snackMenu);

            // 0b. Pet Wardrobe / Accessory Submenu
            var wardrobeMenu = new Forms.ToolStripMenuItem("🎀 宠物小衣橱");
            AccessoryStyle[] accStyles =
            {
                AccessoryStyle.None,
                AccessoryStyle.PinkBow,
                AccessoryStyle.SproutFlower,
                AccessoryStyle.MiniCrown,
                AccessoryStyle.CatEarHeadphones
            };
            string[] accLabels =
            {
                "无头饰 (原版经典)",
                "🎀 樱花粉蝴蝶结",
                "🌸 头顶嫩芽小花",
                "👑 迷你小皇冠",
                "🎧 萌宠耳麦"
            };
            _accessoryItems = new Forms.ToolStripMenuItem[accStyles.Length];
            for (int i = 0; i < accStyles.Length; i++)
            {
                int capturedIdx = i;
                AccessoryStyle capturedStyle = accStyles[i];
                var item = new Forms.ToolStripMenuItem(accLabels[i]) { Checked = (_settings.AccessoryMode == (int)capturedStyle) };
                item.Click += (s, a) =>
                {
                    _settings.AccessoryMode = (int)capturedStyle;
                    _settings.Save();
                    for (int k = 0; k < _accessoryItems.Length; k++) _accessoryItems[k].Checked = (k == capturedIdx);
                    _engine.Cat.TriggerSquash(0.86);
                    _engine.Dragon.TriggerSquash(0.86);
                };
                _accessoryItems[i] = item;
                wardrobeMenu.DropDownItems.Add(item);
            }
            _trayMenu.Items.Add(wardrobeMenu);

            // 0c. Aura Palette Theme Submenu
            var auraThemeMenu = new Forms.ToolStripMenuItem("🎨 氛围光环配色");
            AuraTheme[] auraThemes =
            {
                AuraTheme.ObsidianClassic,
                AuraTheme.SakuraMacaron
            };
            string[] auraLabels =
            {
                "✨ 黑曜紫金 (经典)",
                "🌸 樱花马卡龙 (温柔治愈)"
            };
            _auraThemeItems = new Forms.ToolStripMenuItem[auraThemes.Length];
            for (int i = 0; i < auraThemes.Length; i++)
            {
                int capturedIdx = i;
                AuraTheme capturedTheme = auraThemes[i];
                var item = new Forms.ToolStripMenuItem(auraLabels[i]) { Checked = (_settings.AuraThemeMode == (int)capturedTheme) };
                item.Click += (s, a) =>
                {
                    _settings.AuraThemeMode = (int)capturedTheme;
                    if (!_settings.ShowAura)
                    {
                        _settings.ShowAura = true;
                        if (_auraMenuItem != null) _auraMenuItem.Checked = true;
                    }
                    _settings.Save();
                    for (int k = 0; k < _auraThemeItems.Length; k++) _auraThemeItems[k].Checked = (k == capturedIdx);
                };
                _auraThemeItems[i] = item;
                auraThemeMenu.DropDownItems.Add(item);
            }
            _trayMenu.Items.Add(auraThemeMenu);
            _trayMenu.Items.Add(new Forms.ToolStripSeparator());

            // 1. Multi-Player Music Submenu (NetEase / Soda / QQ Music native!)
            var musicMenu = new Forms.ToolStripMenuItem("🎵 音乐控制 (网易云 / 汽水 / QQ)");
            musicMenu.DropDownItems.Add("⏮ 上一首", null, (s, a) => HandleMusicButtonClick(MusicButtonHit.Prev));
            _musicPlayPauseItem = new Forms.ToolStripMenuItem("⏯ 播放 / 暂停", null, (s, a) => HandleMusicButtonClick(MusicButtonHit.PlayPause));
            musicMenu.DropDownItems.Add(_musicPlayPauseItem);
            musicMenu.DropDownItems.Add("⏭ 下一首", null, (s, a) => HandleMusicButtonClick(MusicButtonHit.Next));
            musicMenu.DropDownItems.Add(new Forms.ToolStripSeparator());

            _musicCollapseItem = new Forms.ToolStripMenuItem("");
            _musicCollapseItem.Click += (s, a) =>
            {
                _settings.MusicBarCollapsed = !_settings.MusicBarCollapsed;
                _settings.Save();
                SyncMusicCollapseMenuText();
            };
            SyncMusicCollapseMenuText();
            musicMenu.DropDownItems.Add(_musicCollapseItem);

            _danceMenuItem = new Forms.ToolStripMenuItem("💃 放歌时宠物跳舞") { Checked = _settings.EnableMusicDance };
            _danceMenuItem.Click += (s, a) =>
            {
                _settings.EnableMusicDance = !_settings.EnableMusicDance;
                _danceMenuItem.Checked = _settings.EnableMusicDance;
                _settings.Save();
            };
            musicMenu.DropDownItems.Add(_danceMenuItem);

            _anyPlayerMenuItem = new Forms.ToolStripMenuItem("🌐 兼容浏览器/其他播放器 (Spotify等)") { Checked = _settings.AllowAnyMediaPlayer };
            _anyPlayerMenuItem.Click += (s, a) =>
            {
                _settings.AllowAnyMediaPlayer = !_settings.AllowAnyMediaPlayer;
                _musicMonitor.AllowAnyMediaPlayer = _settings.AllowAnyMediaPlayer;
                _anyPlayerMenuItem.Checked = _settings.AllowAnyMediaPlayer;
                _settings.Save();
            };
            musicMenu.DropDownItems.Add(_anyPlayerMenuItem);

            var barModeMenu = new Forms.ToolStripMenuItem("🎛️ 音乐组件显隐策略");
            string[] modeNames = { "随音乐软件自动显隐 (推荐)", "始终显示", "仅悬停时显示", "彻底隐藏" };
            _musicBarModeItems = new Forms.ToolStripMenuItem[modeNames.Length];
            for (int i = 0; i < modeNames.Length; i++)
            {
                int idx = i;
                var mi = new Forms.ToolStripMenuItem(modeNames[i]) { Checked = (_settings.MusicBarMode == idx) };
                mi.Click += (s, a) =>
                {
                    _settings.MusicBarMode = idx;
                    _settings.Save();
                    for (int k = 0; k < _musicBarModeItems.Length; k++) _musicBarModeItems[k].Checked = (k == idx);
                };
                _musicBarModeItems[i] = mi;
                barModeMenu.DropDownItems.Add(mi);
            }
            musicMenu.DropDownItems.Add(barModeMenu);
            _trayMenu.Items.Add(musicMenu);

            // 2. Dual-Work Synergy Theatre Scene Toggles
            var theatreMenu = new Forms.ToolStripMenuItem("⚔️ 双开作战剧目 (轮播开关)");
            string[] sceneNames =
            {
                "⚔️ 代码世界御敌作战 (盔甲+兵器打Bug)",
                "🏗️ 联手像素建造工坊 (发射小火箭)",
                "🔮 黑曜魔法阵炼金召唤 (棱镜水晶)",
                "🏓 极限 Token 乒乓接力",
                "💻 双核并排爆肝敲代码",
                "🌈 萌系叠叠乐 + 彩虹极光披风"
            };
            _sceneToggleItems = new Forms.ToolStripMenuItem[sceneNames.Length];
            for (int i = 0; i < sceneNames.Length; i++)
            {
                var sc = (SynergyScene)i;
                var item = new Forms.ToolStripMenuItem(sceneNames[i]) { Checked = _settings.IsSceneEnabled(sc) };
                item.Click += (s, a) =>
                {
                    _settings.ToggleScene(sc);
                    _settings.Save();
                    for (int k = 0; k < _sceneToggleItems.Length; k++)
                        _sceneToggleItems[k].Checked = _settings.IsSceneEnabled((SynergyScene)k);
                };
                _sceneToggleItems[i] = item;
                theatreMenu.DropDownItems.Add(item);
            }
            theatreMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
            _soloCompanionMenuItem = new Forms.ToolStripMenuItem("🤝 单助手伴跑组队 (仅装Codex也触发双宠大戏)")
            {
                Checked = _settings.SoloCompanionMode
            };
            _soloCompanionMenuItem.Click += (s, a) =>
            {
                _settings.SoloCompanionMode = !_settings.SoloCompanionMode;
                _soloCompanionMenuItem.Checked = _settings.SoloCompanionMode;
                _settings.Save();
            };
            theatreMenu.DropDownItems.Add(_soloCompanionMenuItem);
            _trayMenu.Items.Add(theatreMenu);

            // 3. QQ & WeChat Foreground Dwell Settings
            var guestMenu = new Forms.ToolStripMenuItem("🐧 QQ & 微信停留互动");
            int[] dwellChoices = { 10, 15, 30, 0 };
            string[] dwellLabels = { "连续停留 10 秒触发", "连续停留 15 秒触发 (默认)", "连续停留 30 秒触发", "关闭 QQ/微信互动" };
            _guestDwellItems = new Forms.ToolStripMenuItem[dwellChoices.Length];
            for (int i = 0; i < dwellChoices.Length; i++)
            {
                int sec = dwellChoices[i];
                var item = new Forms.ToolStripMenuItem(dwellLabels[i]) { Checked = (_settings.GuestTriggerSeconds == sec) };
                item.Click += (s, a) =>
                {
                    _settings.GuestTriggerSeconds = sec;
                    _presenceMonitor.TriggerSeconds = sec;
                    _settings.Save();
                    for (int k = 0; k < _guestDwellItems.Length; k++) _guestDwellItems[k].Checked = (dwellChoices[k] == sec);
                };
                _guestDwellItems[i] = item;
                guestMenu.DropDownItems.Add(item);
            }
            _trayMenu.Items.Add(guestMenu);

            // 3b. Gentle Health / Stretch Reminder Submenu
            var healthMenu = new Forms.ToolStripMenuItem("💧 久坐喝水 / 护眼提醒");
            int[] healthChoices = { 30, 45, 60, 0 };
            string[] healthLabels = { "每 30 分钟轻柔提醒", "每 45 分钟轻柔提醒 (默认)", "每 60 分钟轻柔提醒", "关闭喝水提醒" };
            _healthRemindItems = new Forms.ToolStripMenuItem[healthChoices.Length];
            for (int i = 0; i < healthChoices.Length; i++)
            {
                int mins = healthChoices[i];
                var item = new Forms.ToolStripMenuItem(healthLabels[i]) { Checked = (_settings.HealthRemindMinutes == mins) };
                item.Click += (s, a) =>
                {
                    _settings.HealthRemindMinutes = mins;
                    _healthRemindElapsedSec = 0;
                    _settings.Save();
                    for (int k = 0; k < _healthRemindItems.Length; k++) _healthRemindItems[k].Checked = (healthChoices[k] == mins);
                };
                _healthRemindItems[i] = item;
                healthMenu.DropDownItems.Add(item);
            }
            healthMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
            healthMenu.DropDownItems.Add("✨ 立即试看喝水提醒", null, (s, a) => TriggerHealthReminder());
            _trayMenu.Items.Add(healthMenu);

            // 4. Demo / Preview Mode Submenu
            var demoMenu = new Forms.ToolStripMenuItem("🎭 动画点播 / 预览模式");
            AddDemoItem(demoMenu, "🟢 恢复实时监听 (默认)",
                () => SetPreview(DemoOverrideMode.Live, null, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.Live && !_engine.Theatre.ForcedScene.HasValue && !_musicMonitor.ForceDanceDemo && _presenceMonitor.DemoGuestOverride == GuestKind.None);

            demoMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
            AddDemoItem(demoMenu, "⚔️ 预览：双开御敌作战 (穿盔甲打Bug)",
                () => SetPreview(DemoOverrideMode.BothWorking, SynergyScene.BugBattle, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.BothWorking && _engine.Theatre.ForcedScene == SynergyScene.BugBattle);
            AddDemoItem(demoMenu, "🏗️ 预览：联手建造像素小火箭",
                () => SetPreview(DemoOverrideMode.BothWorking, SynergyScene.RocketBuild, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.BothWorking && _engine.Theatre.ForcedScene == SynergyScene.RocketBuild);
            AddDemoItem(demoMenu, "🔮 预览：黑曜魔法阵炼金召唤",
                () => SetPreview(DemoOverrideMode.BothWorking, SynergyScene.ObsidianAlchemy, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.BothWorking && _engine.Theatre.ForcedScene == SynergyScene.ObsidianAlchemy);
            AddDemoItem(demoMenu, "🏓 预览：极限 Token 乒乓接力",
                () => SetPreview(DemoOverrideMode.BothWorking, SynergyScene.TokenPingPong, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.BothWorking && _engine.Theatre.ForcedScene == SynergyScene.TokenPingPong);
            AddDemoItem(demoMenu, "💻 预览：双核并排爆肝",
                () => SetPreview(DemoOverrideMode.BothWorking, SynergyScene.SideBySideCoding, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.BothWorking && _engine.Theatre.ForcedScene == SynergyScene.SideBySideCoding);
            AddDemoItem(demoMenu, "🌈 预览：萌系叠叠乐",
                () => SetPreview(DemoOverrideMode.BothWorking, SynergyScene.PlayfulStacking, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.BothWorking && _engine.Theatre.ForcedScene == SynergyScene.PlayfulStacking);

            demoMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
            AddDemoItem(demoMenu, "🐧 预览：召唤 QQ 小企鹅互动",
                () => SetPreview(DemoOverrideMode.Live, null, false, GuestKind.QQPenguin),
                () => _presenceMonitor.DemoGuestOverride == GuestKind.QQPenguin);
            AddDemoItem(demoMenu, "💬 预览：召唤微信小绿泡互动",
                () => SetPreview(DemoOverrideMode.Live, null, false, GuestKind.WeChatBubble),
                () => _presenceMonitor.DemoGuestOverride == GuestKind.WeChatBubble);
            AddDemoItem(demoMenu, "🎵 预览：音乐节拍热舞",
                () => SetPreview(DemoOverrideMode.Live, null, true, GuestKind.None),
                () => _musicMonitor.ForceDanceDemo);
            AddDemoItem(demoMenu, "❗ 预览：Codex 等待审批提醒",
                () => SetPreview(DemoOverrideMode.CodexNeedsAttention, null, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.CodexNeedsAttention);
            _trayMenu.Items.Add(demoMenu);

            // 5. Pixel Scale Submenu
            var scaleMenu = new Forms.ToolStripMenuItem("🔍 像素缩放倍率");
            foreach (int sc in new[] { 2, 3, 4, 5 })
            {
                int captured = sc;
                var item = new Forms.ToolStripMenuItem(sc + "x" + (sc == 4 ? " (推荐)" : ""))
                {
                    Checked = (_settings.PixelScale == sc)
                };
                item.Click += (s, a) =>
                {
                    _settings.PixelScale = captured;
                    _settings.Save();
                    _engine.ResizeForScale(captured, false);
                    Width = _engine.StageWidth;
                    Height = _engine.StageHeight;
                    ApplyWindowDockPosition();
                    foreach (Forms.ToolStripMenuItem sub in scaleMenu.DropDownItems)
                        sub.Checked = sub.Text.StartsWith(captured + "x");
                };
                scaleMenu.DropDownItems.Add(item);
            }
            _trayMenu.Items.Add(scaleMenu);

            // 6. Desktop Position Presets
            var dockMenu = new Forms.ToolStripMenuItem("📍 桌面位置预设 (也可直接拖动宠物)");
            dockMenu.DropDownItems.Add("↗ 桌面右上角", null, (s, a) => SetAnchor(DockAnchor.TopRight));
            dockMenu.DropDownItems.Add("↖ 桌面左上角", null, (s, a) => SetAnchor(DockAnchor.TopLeft));
            dockMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
            dockMenu.DropDownItems.Add("↘ 任务栏右下角 (默认)", null, (s, a) => SetAnchor(DockAnchor.BottomRight));
            dockMenu.DropDownItems.Add("⬇ 任务栏居中", null, (s, a) => SetAnchor(DockAnchor.BottomCenter));
            dockMenu.DropDownItems.Add("↙ 任务栏左下角", null, (s, a) => SetAnchor(DockAnchor.BottomLeft));
            dockMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
            dockMenu.DropDownItems.Add("🖥️ 切换下一个显示器", null, (s, a) =>
            {
                var screens = Forms.Screen.AllScreens;
                if (screens.Length > 1)
                {
                    int cur = _settings.MonitorIndex;
                    if (cur < 0 || cur >= screens.Length)
                    {
                        cur = 0;
                        for (int idx = 0; idx < screens.Length; idx++)
                        {
                            if (screens[idx].Primary) { cur = idx; break; }
                        }
                    }
                    _settings.MonitorIndex = (cur + 1) % screens.Length;
                    if (_settings.AnchorMode == (int)DockAnchor.Custom) _settings.AnchorMode = (int)DockAnchor.TopRight;
                    _settings.Save();
                    ApplyWindowDockPosition();
                }
            });
            _trayMenu.Items.Add(dockMenu);

            _trayMenu.Items.Add(new Forms.ToolStripSeparator());

            _auraMenuItem = new Forms.ToolStripMenuItem("✨ 显示脚底光环特效") { Checked = _settings.ShowAura };
            _auraMenuItem.Click += (s, a) => { _settings.ShowAura = !_settings.ShowAura; _auraMenuItem.Checked = _settings.ShowAura; _settings.Save(); };

            _badgeMenuItem = new Forms.ToolStripMenuItem("💬 显示头顶状态图标") { Checked = _settings.ShowStatusBadges };
            _badgeMenuItem.Click += (s, a) => { _settings.ShowStatusBadges = !_settings.ShowStatusBadges; _badgeMenuItem.Checked = _settings.ShowStatusBadges; _settings.Save(); };

            _topmostMenuItem = new Forms.ToolStripMenuItem("📌 始终置顶") { Checked = _settings.Topmost };
            _topmostMenuItem.Click += (s, a) => { _settings.Topmost = !_settings.Topmost; Topmost = _settings.Topmost; _topmostMenuItem.Checked = _settings.Topmost; _settings.Save(); };

            _clickThroughMenuItem = new Forms.ToolStripMenuItem("👻 点击穿透 (防误触)") { Checked = _settings.ClickThrough };
            _clickThroughMenuItem.Click += (s, a) => { _settings.ClickThrough = !_settings.ClickThrough; _clickThroughMenuItem.Checked = _settings.ClickThrough; _settings.Save(); };

            _fullscreenPauseMenuItem = new Forms.ToolStripMenuItem("🎮 全屏游戏/电影时自动隐藏省电") { Checked = _settings.AutoHideFullscreen };
            _fullscreenPauseMenuItem.Click += (s, a) =>
            {
                _settings.AutoHideFullscreen = !_settings.AutoHideFullscreen;
                _fullscreenPauseMenuItem.Checked = _settings.AutoHideFullscreen;
                if (!_settings.AutoHideFullscreen && _pausedForFullscreen)
                {
                    _pausedForFullscreen = false;
                    Visibility = Visibility.Visible;
                    _timer.Interval = TimeSpan.FromMilliseconds(33);
                    _lastTickSeconds = _clock.Elapsed.TotalSeconds;
                }
                _settings.Save();
            };

            _autoStartMenuItem = new Forms.ToolStripMenuItem("🚀 开机自动启动") { Checked = IsAutoStartEnabled() };
            _autoStartMenuItem.Click += (s, a) => { SetAutoStart(!IsAutoStartEnabled()); _autoStartMenuItem.Checked = IsAutoStartEnabled(); };

            _trayMenu.Items.AddRange(new Forms.ToolStripItem[]
            {
                _auraMenuItem, _badgeMenuItem, _topmostMenuItem, _clickThroughMenuItem, _fullscreenPauseMenuItem, _autoStartMenuItem
            });

            _trayMenu.Items.Add(new Forms.ToolStripSeparator());

            var hooksMenu = new Forms.ToolStripMenuItem("🔧 Hooks 监听配置");
            hooksMenu.DropDownItems.Add("安装 / 更新 Antigravity + Codex Hooks", null, (s, a) => RunCompanionScript("install-hooks.ps1"));
            hooksMenu.DropDownItems.Add("卸载 Hooks (恢复原配置)", null, (s, a) => RunCompanionScript("uninstall-hooks.ps1"));
            _trayMenu.Items.Add(hooksMenu);

            _trayMenu.Items.Add(new Forms.ToolStripSeparator());
            _trayMenu.Items.Add("❌ 退出桌宠", null, (s, a) => Close());

            _trayIcon = new Forms.NotifyIcon
            {
                Icon = CreatePixelCatTrayIcon(),
                Text = "AI 桌宠 (Antigravity 紫猫 & Codex 白龙)",
                Visible = true,
                ContextMenuStrip = _trayMenu
            };
            _trayIcon.DoubleClick += (s, a) =>
            {
                if (_settings.ClickThrough)
                {
                    _settings.ClickThrough = false;
                    _clickThroughMenuItem.Checked = false;
                    _settings.Save();
                }
                _engine.Cat.OnClicked();
                _engine.Dragon.OnClicked();
            };

            SyncDemoMenuChecks();
        }

        private void AddDemoItem(Forms.ToolStripMenuItem parent, string label, Action onClick, Func<bool> isChecked)
        {
            var item = new Forms.ToolStripMenuItem(label);
            item.Click += (s, a) =>
            {
                onClick();
                SyncDemoMenuChecks();
                UpdateTrayTooltipAndStatus();
            };
            parent.DropDownItems.Add(item);
            _demoChecks.Add(Tuple.Create(item, isChecked));
        }

        private void SetPreview(DemoOverrideMode mode, SynergyScene? forcedScene, bool danceDemo, GuestKind guestDemo)
        {
            _monitor.DemoMode = mode;
            _engine.Theatre.ForcedScene = forcedScene;
            _musicMonitor.ForceDanceDemo = danceDemo;
            _presenceMonitor.DemoGuestOverride = guestDemo;
        }

        private void SyncDemoMenuChecks()
        {
            foreach (var pair in _demoChecks)
            {
                pair.Item1.Checked = pair.Item2();
            }
        }

        private void SetAnchor(DockAnchor anchor)
        {
            _settings.AnchorMode = (int)anchor;
            _settings.Save();
            ApplyWindowDockPosition();
        }

        private void UpdateTrayTooltipAndStatus()
        {
            string agyText = ShortState(_agySnap.Activity);
            string codexText = ShortState(_codexSnap.Activity);
            string modeTag = (_monitor.DemoMode == DemoOverrideMode.Live && !_musicMonitor.ForceDanceDemo && _presenceMonitor.DemoGuestOverride == GuestKind.None) ? "" : " [预览]";
            string extra = _engine.IsDualSynergy ? " ⚔️联手作战" : (_engine.IsMusicDancing ? " 🎵热舞" : "");

            if (_statusMenuItem != null)
            {
                _statusMenuItem.Text = string.Format("🐱 紫猫:{0} ({1}) | 🐉 白龙:{2} ({3}){4}",
                    agyText, _agySnap.Channel, codexText, _codexSnap.Channel, modeTag);
            }
            if (_musicStatusMenuItem != null)
            {
                if (!_musicSnap.IsAppRunning)
                {
                    _musicStatusMenuItem.Text = "🎵 音乐: 未运行 (组件已自动隐藏)";
                }
                else
                {
                    string app = string.IsNullOrWhiteSpace(_musicSnap.AppName) ? "音乐" : _musicSnap.AppName;
                    string track = _musicSnap.DisplayTrack;
                    if (track.Length > 26) track = track.Substring(0, 25) + "…";
                    if (!_musicSnap.HasSession || string.IsNullOrWhiteSpace(_musicSnap.Title))
                    {
                        _musicStatusMenuItem.Text = (_musicSnap.IsPlaying ? "🎵 播放中: " : "⏸ 音乐: ") + track;
                    }
                    else
                    {
                        _musicStatusMenuItem.Text = (_musicSnap.IsPlaying ? "🎵 播放中 (" + app + "): " : "⏸ " + app + ": ") + track;
                    }
                }
            }
            if (_musicPlayPauseItem != null)
            {
                _musicPlayPauseItem.Text = _musicSnap.IsPlaying ? "⏸ 暂停播放" : "▶ 继续播放";
            }

            string tip = string.Format("AI桌宠 紫猫:{0} 白龙:{1}{2}{3}", agyText, codexText, extra, modeTag);
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            if (_trayIcon != null) _trayIcon.Text = tip;
        }

        private static string ShortState(PetActivity a)
        {
            switch (a)
            {
                case PetActivity.Offline: return "休眠";
                case PetActivity.Idle: return "待机";
                case PetActivity.Thinking: return "思考";
                case PetActivity.Working: return "工作";
                case PetActivity.NeedsAttention: return "待确认!";
                case PetActivity.Completed: return "完成";
                default: return "待机";
            }
        }

        private static bool IsAutoStartEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    return key != null && key.GetValue("AiDesktopPets") != null;
                }
            }
            catch { return false; }
        }

        private static void SetAutoStart(bool enable)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        string exe = Process.GetCurrentProcess().MainModule.FileName;
                        key.SetValue("AiDesktopPets", "\"" + exe + "\"");
                    }
                    else
                    {
                        key.DeleteValue("AiDesktopPets", false);
                    }
                }
            }
            catch { }
        }

        private static void RunCompanionScript(string scriptName)
        {
            try
            {
                string exeDir = Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName);
                string scriptPath = Path.Combine(exeDir, scriptName);
                if (!File.Exists(scriptPath))
                {
                    string parent = Path.GetDirectoryName(exeDir);
                    if (parent != null) scriptPath = Path.Combine(parent, scriptName);
                }
                if (!File.Exists(scriptPath))
                {
                    MessageBox.Show("未找到脚本: " + scriptName, "AI Desktop Pets", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-ExecutionPolicy Bypass -File \"" + scriptPath + "\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                using (var p = Process.Start(psi))
                {
                    string outText = p.StandardOutput.ReadToEnd();
                    string errText = p.StandardError.ReadToEnd();
                    p.WaitForExit(10000);
                    string msg = string.IsNullOrWhiteSpace(errText) ? outText : (outText + "\n" + errText);
                    MessageBox.Show(string.IsNullOrWhiteSpace(msg) ? "执行完成!" : msg.Trim(),
                        "AI Desktop Pets - Hooks", MessageBoxButton.OK,
                        p.ExitCode == 0 ? MessageBoxImage.Information : MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("执行失败: " + ex.Message, "AI Desktop Pets", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static Drawing.Icon CreatePixelCatTrayIcon()
        {
            using (var bmp = new Drawing.Bitmap(16, 16))
            using (var g = Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(Drawing.Color.Transparent);
                using (var purple = new Drawing.SolidBrush(Drawing.Color.FromArgb(162, 146, 236)))
                using (var dark = new Drawing.SolidBrush(Drawing.Color.FromArgb(28, 24, 42)))
                using (var mint = new Drawing.SolidBrush(Drawing.Color.FromArgb(94, 234, 212)))
                {
                    g.FillRectangle(purple, 2, 2, 2, 2);
                    g.FillRectangle(purple, 11, 2, 2, 2);
                    g.FillRectangle(purple, 2, 4, 11, 8);
                    g.FillRectangle(dark, 4, 6, 2, 3);
                    g.FillRectangle(dark, 9, 6, 2, 3);
                    g.FillRectangle(purple, 3, 12, 2, 2);
                    g.FillRectangle(purple, 10, 12, 2, 2);
                    g.FillRectangle(mint, 13, 3, 2, 2);
                }
                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (var temp = Drawing.Icon.FromHandle(hIcon))
                    {
                        return (Drawing.Icon)temp.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }

        /// <summary>
        /// Renders a 6-panel 2x3 visual showcase PNG covering v2.2 features:
        /// Bug Battle + Soda Mini Cube, Rocket Build + NetEase Sakura-Red Bar,
        /// Pink Bow + Sakura Macaron Aura + Strawberry Snack + NetEase Bar,
        /// Sprout Flower + Token Ping-Pong + Mini Cube, QQ Penguin + Mini Crown (Music Hidden),
        /// and WeChat Twin-Bubble + BUSY Sign.
        /// </summary>
        public static void RenderPreviewSheet(string outputPngPath)
        {
            var probe = new StageEngine(4);
            int w = (int)probe.StageWidth;
            int h = (int)probe.StageHeight;
            int totalW = w * 2 + 12;
            int totalH = h * 3 + 24;

            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(PixelArt.GetBrush(Color.FromRgb(18, 22, 32)), null, new Rect(0, 0, totalW, totalH));

                var sodaMusic = new MusicSnapshot
                {
                    IsAppRunning = true,
                    HasSession = true,
                    IsPlaying = true,
                    PlayerKind = MusicPlayerKind.SodaMusic,
                    AppName = "汽水音乐",
                    Title = "人只有快乐 运气才会好",
                    Artist = "爱睡觉觉"
                };
                var neteaseMusic = new MusicSnapshot
                {
                    IsAppRunning = true,
                    HasSession = true,
                    IsPlaying = true,
                    PlayerKind = MusicPlayerKind.NetEaseCloudMusic,
                    AppName = "网易云音乐",
                    Title = "晴天",
                    Artist = "周杰伦"
                };
                var closedMusic = new MusicSnapshot
                {
                    IsAppRunning = false,
                    HasSession = false,
                    IsPlaying = false,
                    PlayerKind = MusicPlayerKind.None
                };

                // Row 0: Bug Battle (Soda Mini Cube) | Rocket Build (Expanded NetEase Cloud Music Bar)
                RenderPreviewPanel(dc, 0, 0, PetActivity.Working, PetActivity.Working, SynergyScene.BugBattle, sodaMusic, true, GuestKind.None, 3.8,
                    "1. Bug Battle + Soda Mini Cube");
                RenderPreviewPanel(dc, w + 12, 0, PetActivity.Working, PetActivity.Working, SynergyScene.RocketBuild, neteaseMusic, false, GuestKind.None, 6.2,
                    "2. Rocket Build + NetEase Bar");

                // Row 1: Pink Bow + Sakura Macaron Aura + Strawberry Snack + NetEase Bar | Sprout Flower + Token Ping-Pong + Mini Cube
                RenderPreviewPanel(dc, 0, h + 10, PetActivity.Idle, PetActivity.Idle, null, neteaseMusic, false, GuestKind.None, 2.0,
                    "3. Pink Bow + Sakura + Snack", AccessoryStyle.PinkBow, AuraTheme.SakuraMacaron, SnackKind.Strawberry);
                RenderPreviewPanel(dc, w + 12, h + 10, PetActivity.Working, PetActivity.Working, SynergyScene.TokenPingPong, sodaMusic, true, GuestKind.None, 2.4,
                    "4. Sprout Flower + Ping-Pong", AccessoryStyle.SproutFlower, AuraTheme.ObsidianClassic, SnackKind.None);

                // Row 2: QQ Penguin + Mini Crown (Music Closed -> Hidden) | WeChat Twin-Bubble + BUSY Sign
                RenderPreviewPanel(dc, 0, (h + 10) * 2, PetActivity.Idle, PetActivity.Idle, null, closedMusic, false, GuestKind.QQPenguin, 3.2,
                    "5. QQ Penguin + Crown (Hidden)", AccessoryStyle.MiniCrown, AuraTheme.ObsidianClassic, SnackKind.None);
                RenderPreviewPanel(dc, w + 12, (h + 10) * 2, PetActivity.Working, PetActivity.Idle, null, neteaseMusic, true, GuestKind.WeChatBubble, 3.2,
                    "6. WeChat Twin-Bubble + BUSY");
            }

            var rtb = new RenderTargetBitmap(totalW, totalH, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(rtb));
            Directory.CreateDirectory(Path.GetDirectoryName(outputPngPath));
            using (var fs = new FileStream(outputPngPath, FileMode.Create))
            {
                encoder.Save(fs);
            }
        }

        private static void RenderPreviewPanel(
            DrawingContext dc, double offsetX, double offsetY,
            PetActivity agyAct, PetActivity codexAct,
            SynergyScene? forcedScene, MusicSnapshot music, bool collapsedBar,
            GuestKind guest, double simSeconds, string caption,
            AccessoryStyle accessory = AccessoryStyle.None,
            AuraTheme auraTheme = AuraTheme.ObsidianClassic,
            SnackKind feedSnack = SnackKind.None)
        {
            var settings = new AppSettings
            {
                PixelScale = 4,
                ShowAura = true,
                AuraThemeMode = (int)auraTheme,
                AccessoryMode = (int)accessory,
                ShowStatusBadges = true,
                EnableMusicDance = false,
                SoloCompanionMode = false,
                MusicBarMode = (int)MusicBarVisibility.Auto,
                MusicBarCollapsed = collapsedBar
            };
            var fresh = new StageEngine(settings.PixelScale);
            fresh.Theatre.ForcedScene = forcedScene;

            var agy = new AgentSnapshot { Kind = AgentKind.Antigravity, Activity = agyAct, ProcessRunning = true, CurrentTool = "edit_file" };
            var codex = new AgentSnapshot { Kind = AgentKind.Codex, Activity = codexAct, ProcessRunning = true, CurrentTool = "apply_patch" };
            var gSnap = new GuestSnapshot { ActiveGuest = guest, IsLeaving = false };

            fresh.ApplySnapshots(agy, codex, music, gSnap);
            int steps = (int)(simSeconds / 0.05);
            int feedAtStep = (feedSnack != SnackKind.None) ? Math.Max(0, steps - 11) : -1;
            for (int i = 0; i < steps; i++)
            {
                if (i == feedAtStep) fresh.FeedSnack(feedSnack, settings.PixelScale);
                fresh.Update(0.05, settings);
            }

            dc.PushTransform(new TranslateTransform(offsetX, offsetY));
            dc.DrawLine(PixelArt.GetPen(Color.FromArgb(65, 120, 140, 190), 1),
                new Point(0, fresh.FloorY + 2), new Point(fresh.StageWidth, fresh.FloorY + 2));
            fresh.Render(dc, settings, false);

            var ft = new FormattedText(caption, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface("Consolas"), 10.5, PixelArt.GetBrush(Color.FromRgb(185, 196, 224)), 1.0);
            dc.DrawText(ft, new Point(8, 4));
            dc.Pop();
        }
    }
}
