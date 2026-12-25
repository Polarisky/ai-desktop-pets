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
            Func<bool> getHoveringStage)
        {
            _engine = engine;
            _getSettings = getSettings;
            _getHoveredPet = getHoveredPet;
            _getHoveringStage = getHoveringStage;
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
                AgentSnapshot snap = null;
                var snaps = _engine.ActiveSnapshots;
                for (int i = 0; i < snaps.Count; i++)
                {
                    if (snaps[i].Kind == hovered.Kind) { snap = snaps[i]; break; }
                }
                if (snap == null) snap = new AgentSnapshot { Kind = hovered.Kind, Activity = hovered.Activity };
                string statusText = FormatHoverPill(hovered.Kind, snap, hovered.IsMusicDancing);
                DrawHoverPill(dc, hovered.X, _engine.FloorY - hovered.Elevation - 16.5 * settings.PixelScale, statusText, hovered.Kind);
            }
        }

        private static string FormatHoverPill(AgentKind kind, AgentSnapshot snap, bool dancing)
        {
            string name = L10n.AgentBrand(kind);
            string st;
            switch (snap.Activity)
            {
                case PetActivity.Offline: st = dancing ? L10n.T("听歌热舞中", "Dancing") : L10n.T("未运行", "Offline"); break;
                case PetActivity.Idle: st = dancing ? L10n.T("听歌热舞中", "Dancing") : L10n.T("待机中", "Idle"); break;
                case PetActivity.Thinking: st = L10n.T("思考中...", "Thinking..."); break;
                case PetActivity.Working:
                    st = string.IsNullOrEmpty(snap.CurrentTool) ? L10n.T("工作中", "Working") : (L10n.T("工作: ", "Tool: ") + snap.CurrentTool);
                    break;
                case PetActivity.NeedsAttention: st = L10n.T("需要确认/关注!", "Needs Approval!"); break;
                case PetActivity.Completed: st = L10n.T("已完成!", "Done!"); break;
                default: st = L10n.T("待机", "Idle"); break;
            }
            return name + " · " + st;
        }

        private void DrawHoverPill(DrawingContext dc, double cx, double cy, string text, AgentKind kind)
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

            Color border = AgentRegistry.Get(kind).HoverBorder;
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
        private static string GetHealthReminderText(int index)
        {
            string[] zh =
            {
                "💧 坐久啦，喝口温水润润喉吧~",
                "🌸 眨眨眼睛看看远处，保护视力哦~",
                "🐱 伸个大大的懒腰，放松一下肩膀吧~",
                "🍵 起来走两步吧，桌宠们帮你看屏幕~"
            };
            string[] en =
            {
                "💧 Time for a sip of warm water~",
                "🌸 Look away from the screen & rest your eyes~",
                "🐱 Stretch your shoulders & take a deep breath~",
                "🍵 Stand up for a minute — your pets got this~"
            };
            var list = L10n.IsEnglish ? en : zh;
            return list[index % list.Length];
        }
        private DateTime _lastLateNightNoticeUtc = DateTime.MinValue;
        private PetActivity _prevAgyActivity = PetActivity.Idle;
        private PetActivity _prevCodexActivity = PetActivity.Idle;
        private PetActivity _prevClaudeActivity = PetActivity.Idle;
        private PetActivity _prevDeepSeekActivity = PetActivity.Idle;
        private DateTime _lastPetClickUtc = DateTime.MinValue;
        private PetEntity _lastClickedPet;
        private StatsWindow _statsWindow;
        private SettingsWindow _settingsWindow;

        private AgentSnapshot _agySnap = new AgentSnapshot { Kind = AgentKind.Antigravity, Activity = PetActivity.Idle };
        private AgentSnapshot _codexSnap = new AgentSnapshot { Kind = AgentKind.Codex, Activity = PetActivity.Idle };
        private AgentSnapshot _claudeSnap = new AgentSnapshot { Kind = AgentKind.Claude, Activity = PetActivity.Offline };
        private AgentSnapshot _deepseekSnap = new AgentSnapshot { Kind = AgentKind.DeepSeek, Activity = PetActivity.Offline };
        private readonly System.Collections.Generic.List<AgentSnapshot> _rosterBuf = new System.Collections.Generic.List<AgentSnapshot>(4);
        private readonly int _installedAgentMask;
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

        // Tray icon & ultra-clean compact context menu
        private Forms.NotifyIcon _trayIcon;
        private Forms.ContextMenuStrip _trayMenu;
        private Forms.ToolStripMenuItem _statusMenuItem;
        private Forms.ToolStripMenuItem _musicStatusMenuItem;
        private Forms.ToolStripMenuItem _musicPlayPauseItem;
        private Forms.ToolStripMenuItem _musicCollapseItem;
        private Forms.ToolStripMenuItem _clickThroughMenuItem;
        private readonly System.Collections.Generic.List<Tuple<Forms.ToolStripMenuItem, Func<bool>>> _demoChecks =
            new System.Collections.Generic.List<Tuple<Forms.ToolStripMenuItem, Func<bool>>>();
        private DateTime _lastTrayTextUpdate = DateTime.MinValue;

        public MainWindow()
        {
            _settings = AppSettings.Load();
            L10n.Apply((AppLanguage)_settings.LanguageMode);
            _installedAgentMask = DetectInstalledAgentsMask();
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
                IsHoveringStageOrGrace);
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
            if (mins >= 5 * 60 && mins < 11 * 60 + 30) return L10n.T("☀️ 早安呀，今天也要元气满满~", "☀️ Good morning! Ready to ship today~");
            if (mins >= 11 * 60 + 30 && mins < 14 * 60) return L10n.T("🍱 中午好呀，记得好好吃午饭哦~", "🍱 Happy lunchtime! Don't skip lunch~");
            if (mins >= 14 * 60 && mins < 18 * 60 + 30) return L10n.T("🍵 下午好呀，累了就听听歌吧~", "🍵 Good afternoon! Put on some tunes~");
            if (mins >= 18 * 60 + 30 && mins < 23 * 60) return L10n.T("✨ 晚上好呀，今天也辛苦啦~", "✨ Good evening! Great work today~");
            return L10n.T("🌙 夜深啦，注意早点休息哦~", "🌙 Getting late — remember to rest soon~");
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
            if (_settingsWindow != null) { try { _settingsWindow.Close(); } catch { } }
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

            _monitor.GetAllSnapshots(out _agySnap, out _codexSnap, out _claudeSnap, out _deepseekSnap);
            BuildActiveRoster(_agySnap, _codexSnap, _claudeSnap, _deepseekSnap, _rosterBuf);
            _musicSnap = _musicMonitor.GetSnapshot();
            _guestSnap = _presenceMonitor.GetSnapshot();

            double oldW = Width, oldH = Height;
            bool stageResized = _engine.ApplyActiveRoster(_rosterBuf, _musicSnap, _guestSnap, _settings.PixelScale);
            if (stageResized || Math.Abs(Width - _engine.StageWidth) > 0.5 || Math.Abs(Height - _engine.StageHeight) > 0.5)
            {
                Width = _engine.StageWidth;
                Height = _engine.StageHeight;
                if ((DockAnchor)_settings.AnchorMode == DockAnchor.Custom)
                {
                    // Keep bottom-right grounded when expanding for 3-4 pets!
                    double dw = Width - oldW;
                    double dh = Height - oldH;
                    double vRight = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth;
                    if (Left + Width > vRight - 8) Left = Math.Max(SystemParameters.VirtualScreenLeft + 6, Left - dw);
                    Top -= dh;
                }
                else
                {
                    ApplyWindowDockPosition();
                }
            }

            if (_settings.EnablePomodoro && _settings.HealthRemindMinutes > 0)
            {
                double totalSec = _settings.HealthRemindMinutes * 60.0;
                _engine.PomodoroRemainingSeconds = Math.Max(0, (int)Math.Ceiling(totalSec - _healthRemindElapsedSec));
            }
            else
            {
                _engine.PomodoroRemainingSeconds = 0;
            }

            _engine.Update(dt, _settings);

            // Tally daily work & completion stats across all 4 agents (only in Live mode)
            if (_monitor.DemoMode == DemoOverrideMode.Live)
            {
                _stats.EnsureToday();
                if (_agySnap.IsBusy) _stats.AgyWorkSeconds += dt;
                if (_codexSnap.IsBusy) _stats.CodexWorkSeconds += dt;
                if (_claudeSnap.IsBusy) _stats.ClaudeWorkSeconds += dt;
                if (_deepseekSnap.IsBusy) _stats.DeepSeekWorkSeconds += dt;
                int busyCount = (_agySnap.IsBusy ? 1 : 0) + (_codexSnap.IsBusy ? 1 : 0) + (_claudeSnap.IsBusy ? 1 : 0) + (_deepseekSnap.IsBusy ? 1 : 0);
                if (busyCount >= 2) _stats.DualSynergySeconds += dt;
                if (_agySnap.Activity == PetActivity.Completed && _prevAgyActivity != PetActivity.Completed) _stats.AgyCompletedCount++;
                if (_codexSnap.Activity == PetActivity.Completed && _prevCodexActivity != PetActivity.Completed) _stats.CodexCompletedCount++;
                if (_claudeSnap.Activity == PetActivity.Completed && _prevClaudeActivity != PetActivity.Completed) _stats.ClaudeCompletedCount++;
                if (_deepseekSnap.Activity == PetActivity.Completed && _prevDeepSeekActivity != PetActivity.Completed) _stats.DeepSeekCompletedCount++;
                _prevAgyActivity = _agySnap.Activity;
                _prevCodexActivity = _codexSnap.Activity;
                _prevClaudeActivity = _claudeSnap.Activity;
                _prevDeepSeekActivity = _deepseekSnap.Activity;
                _stats.SaveIfDue(false);
            }

            // Gentle Health / Drink-Water / Stretch / Pomodoro Reminder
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
                (_agySnap.IsBusy || _codexSnap.IsBusy || _claudeSnap.IsBusy || _deepseekSnap.IsBusy) &&
                (utcNow - _lastLateNightNoticeUtc).TotalMinutes >= 60.0)
            {
                _lastLateNightNoticeUtc = utcNow;
                _engine.ShowBanner(L10n.T("🌙 夜深啦，注意早点休息哦~", "🌙 Late night! Remember to get some rest~"), 10.0);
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

        private static int DetectInstalledAgentsMask()
        {
            int mask = 0;
            try
            {
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (Directory.Exists(Path.Combine(home, ".gemini", "antigravity"))) mask |= (1 << (int)AgentKind.Antigravity);
                if (Directory.Exists(Path.Combine(home, ".codex"))) mask |= (1 << (int)AgentKind.Codex);
                if (Directory.Exists(Path.Combine(home, ".claude"))) mask |= (1 << (int)AgentKind.Claude);
                string dshEnv = Environment.GetEnvironmentVariable("DSH_HOME");
                string dshRoot = (!string.IsNullOrWhiteSpace(dshEnv)) ? dshEnv.Trim() : Path.Combine(home, ".dsh");
                if (Directory.Exists(dshRoot)) mask |= (1 << (int)AgentKind.DeepSeek);
            }
            catch { }
            return mask;
        }

        private void BuildActiveRoster(
            AgentSnapshot agy, AgentSnapshot codex, AgentSnapshot claude, AgentSnapshot deepseek,
            System.Collections.Generic.List<AgentSnapshot> result)
        {
            result.Clear();

            if (_monitor.DemoMode == DemoOverrideMode.AllFourWorking)
            {
                result.Add(agy); result.Add(codex); result.Add(claude); result.Add(deepseek);
                return;
            }
            if (_monitor.DemoMode == DemoOverrideMode.CodexWorking)
            {
                result.Add(codex);
                return;
            }
            if (_monitor.DemoMode == DemoOverrideMode.AgyWorking)
            {
                result.Add(agy);
                return;
            }
            if (_monitor.DemoMode == DemoOverrideMode.ClaudeWorking)
            {
                result.Add(claude); result.Add(codex);
                return;
            }
            if (_monitor.DemoMode == DemoOverrideMode.DeepSeekWorking)
            {
                result.Add(agy); result.Add(deepseek);
                return;
            }

            var preset = (PetCastPreset)_settings.CastMode;
            if (preset == PetCastPreset.AllFour)
            {
                result.Add(agy); result.Add(codex); result.Add(claude); result.Add(deepseek);
                return;
            }
            if (preset == PetCastPreset.CatAndDragon)
            {
                result.Add(agy); result.Add(codex); return;
            }
            if (preset == PetCastPreset.CrabAndDragon)
            {
                result.Add(claude); result.Add(codex); return;
            }
            if (preset == PetCastPreset.CatAndWhale)
            {
                result.Add(agy); result.Add(deepseek); return;
            }
            if (preset == PetCastPreset.CrabAndWhale)
            {
                result.Add(claude); result.Add(deepseek); return;
            }

            // AutoSmart (随用随现): strictly 1 running AI -> 1 pet, N running AIs -> N pets (up to all 4 together)!
            if (_monitor.DemoMode != DemoOverrideMode.Live)
            {
                result.Add(agy); result.Add(codex);
                return;
            }

            if (agy.ProcessRunning || agy.IsBusy || agy.Activity == PetActivity.Completed) result.Add(agy);
            if (codex.ProcessRunning || codex.IsBusy || codex.Activity == PetActivity.Completed) result.Add(codex);
            if (claude.ProcessRunning || claude.IsBusy || claude.Activity == PetActivity.Completed) result.Add(claude);
            if (deepseek.ProcessRunning || deepseek.IsBusy || deepseek.Activity == PetActivity.Completed) result.Add(deepseek);

            if (result.Count == 0)
            {
                // When 0 AI tools are running right now, show sleeping mascot(s) matching what's installed on this PC!
                if ((_installedAgentMask & (1 << (int)AgentKind.Antigravity)) != 0) result.Add(agy);
                if ((_installedAgentMask & (1 << (int)AgentKind.Codex)) != 0) result.Add(codex);
                if ((_installedAgentMask & (1 << (int)AgentKind.Claude)) != 0) result.Add(claude);
                if ((_installedAgentMask & (1 << (int)AgentKind.DeepSeek)) != 0) result.Add(deepseek);
                // If user has none detected yet, show 1 cozy sleeping Purple Cat
                if (result.Count == 0) result.Add(agy);
            }
            else if (result.Count == 1 && _settings.SoloCompanionMode)
            {
                // Optional opt-in Solo Co-Pilot: pair solo AI with a cheerful companion partner!
                AgentKind solo = result[0].Kind;
                if (solo == AgentKind.Codex) { result.Insert(0, agy); }
                else if (solo == AgentKind.Antigravity) { result.Add(codex); }
                else if (solo == AgentKind.Claude) { result.Add(codex); }
                else { result.Insert(0, agy); }
            }
        }

        private void TriggerHealthReminder()
        {
            string msg = GetHealthReminderText(_healthRemindIndex);
            _healthRemindIndex++;
            _engine.ShowBanner(msg, 12.0);
            for (int i = 0; i < _engine.ActivePets.Count; i++) _engine.ActivePets[i].Jump(145.0);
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
                _claudeSnap,
                _deepseekSnap,
                _musicSnap,
                _monitor,
                _settings,
                () => RunCompanionScript("install-hooks.ps1"),
                TrimMemoryNow,
                TriggerManualUpdateCheck);
            _statsWindow.Closed += (s, a) => { _statsWindow = null; };
            _statsWindow.Show();
        }

        private void OpenSettingsWindow()
        {
            if (_settingsWindow != null && _settingsWindow.IsVisible)
            {
                _settingsWindow.Activate();
                return;
            }
            _settingsWindow = new SettingsWindow(
                _settings,
                ApplyLiveSettingsFromWindow,
                () =>
                {
                    _engine.ResizeForScale(_settings.PixelScale, false);
                    Width = _engine.StageWidth;
                    Height = _engine.StageHeight;
                    ApplyWindowDockPosition();
                    RebuildTrayMenu();
                },
                () =>
                {
                    RebuildTrayMenu();
                    UpdateTrayTooltipAndStatus();
                },
                IsAutoStartEnabled,
                en => { SetAutoStart(en); RebuildTrayMenu(); },
                TriggerHealthReminder,
                () => RunCompanionScript("install-hooks.ps1"),
                () => RunCompanionScript("uninstall-hooks.ps1"),
                OpenStatsWindow,
                TriggerManualUpdateCheck);
            _settingsWindow.Closed += (s, a) => { _settingsWindow = null; };
            _settingsWindow.Show();
        }

        private void ApplyLiveSettingsFromWindow()
        {
            Topmost = _settings.Topmost;
            _musicMonitor.AllowAnyMediaPlayer = _settings.AllowAnyMediaPlayer;
            _presenceMonitor.TriggerSeconds = _settings.GuestTriggerSeconds;
            if (!_settings.AutoHideFullscreen && _pausedForFullscreen)
            {
                _pausedForFullscreen = false;
                Visibility = Visibility.Visible;
                _timer.Interval = TimeSpan.FromMilliseconds(33);
                _lastTickSeconds = _clock.Elapsed.TotalSeconds;
            }
            RebuildTrayMenu();
            UpdateTrayTooltipAndStatus();
        }

        private void TriggerManualUpdateCheck()
        {
            _engine.ShowBanner(L10n.T("🔄 正在检查 GitHub 新版本...", "🔄 Checking GitHub releases..."), 3.0);
            UpdateChecker.CheckAsync(res =>
            {
                _engine.DismissBanner();
                UpdateChecker.ShowInteractiveResult(res);
            });
        }

        private PetEntity HitTestInteractive(Point local)
        {
            double s = _settings.PixelScale;
            var pets = _engine.ActivePets;
            // Check higher stacked pets first, then right-to-left
            PetEntity best = null;
            int bestTier = -1;
            for (int i = pets.Count - 1; i >= 0; i--)
            {
                var p = pets[i];
                if (p.GetHitBounds(_engine.FloorY, s).Contains(local) && p.StackTier >= bestTier)
                {
                    best = p;
                    bestTier = p.StackTier;
                }
            }
            return best;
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
                            Color burstColor = AgentRegistry.GetAuraColor(clickedPet.Kind, (AuraTheme)_settings.AuraThemeMode);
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
                for (int pi = 0; pi < _engine.ActivePets.Count; pi++) _engine.ActivePets[pi].TriggerSquash(0.86);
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
                _musicCollapseItem.Text = _settings.MusicBarCollapsed
                    ? L10n.T("🔼 展开为迷你切歌条", "🔼 Expand Music Bar")
                    : L10n.T("🔽 缩小为像素音符方块", "🔽 Collapse to Note Cube");
            }
        }

        private void OnStageMouseRightUp(object sender, MouseButtonEventArgs e)
        {
            UpdateTrayTooltipAndStatus();
            var pt = Forms.Control.MousePosition;
            _trayMenu.Show(pt);
        }

        private void RebuildTrayMenu()
        {
            var old = _trayMenu;
            BuildTrayMenu();
            if (_trayIcon != null) _trayIcon.ContextMenuStrip = _trayMenu;
            if (old != null)
            {
                try { old.Dispose(); } catch { }
            }
        }

        private void SetupTrayIcon()
        {
            BuildTrayMenu();

            _trayIcon = new Forms.NotifyIcon
            {
                Icon = CreatePixelCatTrayIcon(),
                Text = L10n.T("AI 桌宠 (紫猫 · 白龙 · 小螃蟹 · 蓝鲸)", "AI Desktop Pets (Cat · Dragon · Crab · Whale)"),
                Visible = true,
                ContextMenuStrip = _trayMenu
            };
            _trayIcon.DoubleClick += (s, a) =>
            {
                if (_settings.ClickThrough)
                {
                    _settings.ClickThrough = false;
                    if (_clickThroughMenuItem != null) _clickThroughMenuItem.Checked = false;
                    _settings.Save();
                }
                for (int pi = 0; pi < _engine.ActivePets.Count; pi++) _engine.ActivePets[pi].OnClicked();
            };
        }

        private void BuildTrayMenu()
        {
            _demoChecks.Clear();
            _trayMenu = new Forms.ContextMenuStrip();

            // 1. Live Status Header (compact, scannable)
            _statusMenuItem = new Forms.ToolStripMenuItem(L10n.T("状态初始化中...", "Initializing...")) { Enabled = false };
            _trayMenu.Items.Add(_statusMenuItem);
            _trayMenu.Items.Add(new Forms.ToolStripSeparator());

            // 2. Quick Fun Actions: Snacks, Music Controls, Preview, Position
            var snackMenu = new Forms.ToolStripMenuItem(L10n.T("🍓 投喂小零食", "🍓 Feed Snacks"));
            snackMenu.DropDownItems.Add(L10n.T("🍓 甜草莓", "🍓 Sweet Strawberry"), null, (s, a) => FeedPetSnack(SnackKind.Strawberry));
            snackMenu.DropDownItems.Add(L10n.T("🧋 珍珠奶茶", "🧋 Boba Milk Tea"), null, (s, a) => FeedPetSnack(SnackKind.MilkTea));
            snackMenu.DropDownItems.Add(L10n.T("🐟 小鱼干", "🐟 Crispy Dried Fish"), null, (s, a) => FeedPetSnack(SnackKind.DriedFish));
            _trayMenu.Items.Add(snackMenu);

            var musicMenu = new Forms.ToolStripMenuItem(L10n.T("🎵 音乐控制", "🎵 Music"));
            _musicStatusMenuItem = new Forms.ToolStripMenuItem(L10n.T("🎵 音乐: 检测中...", "🎵 Music: Checking...")) { Enabled = false };
            musicMenu.DropDownItems.Add(_musicStatusMenuItem);
            musicMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
            musicMenu.DropDownItems.Add(L10n.T("⏮ 上一首", "⏮ Previous"), null, (s, a) => HandleMusicButtonClick(MusicButtonHit.Prev));
            _musicPlayPauseItem = new Forms.ToolStripMenuItem(L10n.T("⏯ 播放 / 暂停", "⏯ Play / Pause"), null, (s, a) => HandleMusicButtonClick(MusicButtonHit.PlayPause));
            musicMenu.DropDownItems.Add(_musicPlayPauseItem);
            musicMenu.DropDownItems.Add(L10n.T("⏭ 下一首", "⏭ Next"), null, (s, a) => HandleMusicButtonClick(MusicButtonHit.Next));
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
            _trayMenu.Items.Add(musicMenu);

            var demoMenu = new Forms.ToolStripMenuItem(L10n.T("🎭 动画点播 / 预览", "🎭 Preview Scenes"));
            AddDemoItem(demoMenu, L10n.T("🟢 恢复实时监听 (默认)", "🟢 Back to Live"),
                () => SetPreview(DemoOverrideMode.Live, null, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.Live && !_engine.Theatre.ForcedScene.HasValue && !_musicMonitor.ForceDanceDemo && _presenceMonitor.DemoGuestOverride == GuestKind.None);
            demoMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
            AddDemoItem(demoMenu, L10n.T("🐉 单宠预览：仅 Codex 白龙工作", "🐉 Solo Demo: Codex Dragon Only"),
                () => SetPreview(DemoOverrideMode.CodexWorking, null, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.CodexWorking);
            AddDemoItem(demoMenu, L10n.T("🌟 四宠同台武装御敌 (猫+龙+蟹+鲸)", "🌟 All 4 Pets Bug Battle"),
                () => SetPreview(DemoOverrideMode.AllFourWorking, SynergyScene.BugBattle, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.AllFourWorking && _engine.Theatre.ForcedScene == SynergyScene.BugBattle);
            AddDemoItem(demoMenu, L10n.T("🗼 四宠叠叠乐高塔", "🗼 4-Pet Stacking Tower"),
                () => SetPreview(DemoOverrideMode.AllFourWorking, SynergyScene.PlayfulStacking, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.AllFourWorking && _engine.Theatre.ForcedScene == SynergyScene.PlayfulStacking);
            AddDemoItem(demoMenu, L10n.T("⚔️ 双宠御敌作战", "⚔️ Co-Op Bug Battle"),
                () => SetPreview(DemoOverrideMode.BothWorking, SynergyScene.BugBattle, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.BothWorking && _engine.Theatre.ForcedScene == SynergyScene.BugBattle);
            AddDemoItem(demoMenu, L10n.T("🏗️ 建造发射小火箭", "🏗️ Rocket Workshop"),
                () => SetPreview(DemoOverrideMode.BothWorking, SynergyScene.RocketBuild, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.BothWorking && _engine.Theatre.ForcedScene == SynergyScene.RocketBuild);
            AddDemoItem(demoMenu, L10n.T("🔮 黑曜魔法阵炼金", "🔮 Obsidian Alchemy"),
                () => SetPreview(DemoOverrideMode.BothWorking, SynergyScene.ObsidianAlchemy, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.BothWorking && _engine.Theatre.ForcedScene == SynergyScene.ObsidianAlchemy);
            AddDemoItem(demoMenu, L10n.T("🏓 Token 乒乓接力", "🏓 Token Ping-Pong"),
                () => SetPreview(DemoOverrideMode.BothWorking, SynergyScene.TokenPingPong, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.BothWorking && _engine.Theatre.ForcedScene == SynergyScene.TokenPingPong);
            demoMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
            AddDemoItem(demoMenu, L10n.T("🎵 音乐节拍热舞", "🎵 Music Beat Dance"),
                () => SetPreview(DemoOverrideMode.Live, null, true, GuestKind.None),
                () => _musicMonitor.ForceDanceDemo);
            AddDemoItem(demoMenu, L10n.T("🐧 召唤 QQ 小企鹅", "🐧 QQ Penguin Visit"),
                () => SetPreview(DemoOverrideMode.Live, null, false, GuestKind.QQPenguin),
                () => _presenceMonitor.DemoGuestOverride == GuestKind.QQPenguin);
            AddDemoItem(demoMenu, L10n.T("💬 召唤微信双气泡", "💬 WeChat Bubble Visit"),
                () => SetPreview(DemoOverrideMode.Live, null, false, GuestKind.WeChatBubble),
                () => _presenceMonitor.DemoGuestOverride == GuestKind.WeChatBubble);
            AddDemoItem(demoMenu, L10n.T("❗ 等待审批提醒", "❗ Approval Alert"),
                () => SetPreview(DemoOverrideMode.CodexNeedsAttention, null, false, GuestKind.None),
                () => _monitor.DemoMode == DemoOverrideMode.CodexNeedsAttention);
            _trayMenu.Items.Add(demoMenu);

            var dockMenu = new Forms.ToolStripMenuItem(L10n.T("📍 桌面位置", "📍 Position"));
            dockMenu.DropDownItems.Add(L10n.T("↗ 桌面右上角", "↗ Top Right"), null, (s, a) => SetAnchor(DockAnchor.TopRight));
            dockMenu.DropDownItems.Add(L10n.T("↖ 桌面左上角", "↖ Top Left"), null, (s, a) => SetAnchor(DockAnchor.TopLeft));
            dockMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
            dockMenu.DropDownItems.Add(L10n.T("↘ 任务栏右下角 (默认)", "↘ Bottom Right (Default)"), null, (s, a) => SetAnchor(DockAnchor.BottomRight));
            dockMenu.DropDownItems.Add(L10n.T("⬇ 任务栏居中", "⬇ Bottom Center"), null, (s, a) => SetAnchor(DockAnchor.BottomCenter));
            dockMenu.DropDownItems.Add(L10n.T("↙ 任务栏左下角", "↙ Bottom Left"), null, (s, a) => SetAnchor(DockAnchor.BottomLeft));
            dockMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
            dockMenu.DropDownItems.Add(L10n.T("🖥️ 切换下一个显示器", "🖥️ Next Monitor"), null, (s, a) =>
            {
                var screens = Forms.Screen.AllScreens;
                if (screens.Length > 1)
                {
                    int cur = _settings.MonitorIndex;
                    if (cur < 0 || cur >= screens.Length)
                    {
                        cur = 0;
                        for (int idx = 0; idx < screens.Length; idx++)
                            if (screens[idx].Primary) { cur = idx; break; }
                    }
                    _settings.MonitorIndex = (cur + 1) % screens.Length;
                    if (_settings.AnchorMode == (int)DockAnchor.Custom) _settings.AnchorMode = (int)DockAnchor.TopRight;
                    _settings.Save();
                    ApplyWindowDockPosition();
                }
            });
            _trayMenu.Items.Add(dockMenu);

            _trayMenu.Items.Add(new Forms.ToolStripSeparator());

            // 3. Dedicated Windows (Preferences & Stats) + 1-click Anti-Misclick + Exit
            _trayMenu.Items.Add(L10n.T("⚙️ 偏好设置 (阵容/衣橱/剧场/系统)...", "⚙️ Preferences..."), null, (s, a) => OpenSettingsWindow());
            _trayMenu.Items.Add(L10n.T("📊 今日战报与体检...", "📊 Stats & Diagnostics..."), null, (s, a) => OpenStatsWindow());

            _clickThroughMenuItem = new Forms.ToolStripMenuItem(L10n.T("👻 点击穿透 (防误触)", "👻 Click-Through")) { Checked = _settings.ClickThrough };
            _clickThroughMenuItem.Click += (s, a) => { _settings.ClickThrough = !_settings.ClickThrough; _clickThroughMenuItem.Checked = _settings.ClickThrough; _settings.Save(); };
            _trayMenu.Items.Add(_clickThroughMenuItem);

            _trayMenu.Items.Add(new Forms.ToolStripSeparator());
            _trayMenu.Items.Add(L10n.T("❌ 退出桌宠", "❌ Exit"), null, (s, a) => Close());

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
            var snaps = _engine.ActiveSnapshots;
            string modeTag = (_monitor.DemoMode == DemoOverrideMode.Live && !_musicMonitor.ForceDanceDemo && _presenceMonitor.DemoGuestOverride == GuestKind.None) ? "" : L10n.T(" [预览]", " [Demo]");
            string extra = _engine.IsDualSynergy ? L10n.T(" ⚔️作战", " ⚔️Co-Op") : (_engine.IsMusicDancing ? L10n.T(" 🎵热舞", " 🎵Dance") : "");

            var statusParts = new System.Text.StringBuilder();
            var tipParts = new System.Text.StringBuilder("AI Pets ");
            for (int i = 0; i < snaps.Count; i++)
            {
                var sn = snaps[i];
                if (i > 0) { statusParts.Append(" | "); tipParts.Append(' '); }
                string st = L10n.ShortState(sn.Activity);
                statusParts.Append(L10n.AgentEmoji(sn.Kind)).Append(L10n.AgentShortLabel(sn.Kind)).Append(':').Append(st);
                if (snaps.Count <= 2) statusParts.Append(" (").Append(sn.Channel).Append(')');
                tipParts.Append(L10n.AgentShortLabel(sn.Kind)).Append(':').Append(st);
            }
            statusParts.Append(modeTag);
            tipParts.Append(extra).Append(modeTag);

            if (_statusMenuItem != null) _statusMenuItem.Text = statusParts.ToString();
            if (_musicStatusMenuItem != null)
            {
                if (!_musicSnap.IsAppRunning)
                {
                    _musicStatusMenuItem.Text = L10n.T("🎵 音乐: 未运行 (组件已自动隐藏)", "🎵 Music: Inactive (Auto-hidden)");
                }
                else
                {
                    string app = string.IsNullOrWhiteSpace(_musicSnap.AppName) ? L10n.T("音乐", "Music") : _musicSnap.AppName;
                    string track = _musicSnap.DisplayTrack;
                    if (track.Length > 26) track = track.Substring(0, 25) + "…";
                    if (!_musicSnap.HasSession || string.IsNullOrWhiteSpace(_musicSnap.Title))
                    {
                        _musicStatusMenuItem.Text = (_musicSnap.IsPlaying ? L10n.T("🎵 播放中: ", "🎵 Playing: ") : L10n.T("⏸ 音乐: ", "⏸ Music: ")) + track;
                    }
                    else
                    {
                        _musicStatusMenuItem.Text = (_musicSnap.IsPlaying ? ("🎵 " + app + ": ") : ("⏸ " + app + ": ")) + track;
                    }
                }
            }
            if (_musicPlayPauseItem != null)
            {
                _musicPlayPauseItem.Text = _musicSnap.IsPlaying ? L10n.T("⏸ 暂停播放", "⏸ Pause") : L10n.T("▶ 继续播放", "▶ Play");
            }

            string tip = tipParts.ToString();
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            if (_trayIcon != null) _trayIcon.Text = tip;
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

                // Row 1: Pink Bow + Sakura Macaron Aura + Strawberry Snack | Claude Orange Crab + DeepSeek Blue Whale Ping-Pong!
                RenderPreviewPanel(dc, 0, h + 10, PetActivity.Idle, PetActivity.Idle, null, neteaseMusic, false, GuestKind.None, 2.0,
                    "3. Pink Bow + Sakura + Snack", AccessoryStyle.PinkBow, AuraTheme.SakuraMacaron, SnackKind.Strawberry);
                RenderPreviewPanel(dc, w + 12, h + 10, PetActivity.Working, PetActivity.Working, SynergyScene.TokenPingPong, sodaMusic, true, GuestKind.None, 2.4,
                    "4. Claude Crab + DeepSeek Whale", AccessoryStyle.SproutFlower, AuraTheme.ObsidianClassic, SnackKind.None, AgentKind.Claude, AgentKind.DeepSeek);

                // Row 2: QQ Penguin + Mini Crown (Music Closed -> Hidden) | WeChat Twin-Bubble + BUSY Sign
                RenderPreviewPanel(dc, 0, (h + 10) * 2, PetActivity.Idle, PetActivity.Idle, null, closedMusic, false, GuestKind.QQPenguin, 3.2,
                    "5. QQ Penguin + Crown (Hidden)", AccessoryStyle.MiniCrown, AuraTheme.ObsidianClassic, SnackKind.None);
                RenderPreviewPanel(dc, w + 12, (h + 10) * 2, PetActivity.Working, PetActivity.Idle, null, neteaseMusic, true, GuestKind.WeChatBubble, 3.2,
                    "6. WeChat Twin-Bubble + BUSY", AccessoryStyle.None, AuraTheme.ObsidianClassic, SnackKind.None, AgentKind.DeepSeek, AgentKind.Codex);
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

        /// <summary>
        /// Exports crisp infinitely looping GIF89a demos directly using WPF's built-in GifBitmapEncoder (zero ffmpeg!).
        /// Generates docs/demo-battle.gif (ALL 4 Pets Knight Squad Bug Battle!) and docs/demo-crab-dance.gif (Claude Crab + DeepSeek Whale Dance &amp; Snack!).
        /// </summary>
        public static void RenderDemoGifs(string outputDir)
        {
            Directory.CreateDirectory(outputDir);

            var sodaMusic = new MusicSnapshot
            {
                IsAppRunning = true, HasSession = true, IsPlaying = true,
                PlayerKind = MusicPlayerKind.SodaMusic, AppName = "汽水音乐",
                Title = "Code & Chill", Artist = "AI Pets"
            };
            var neteaseMusic = new MusicSnapshot
            {
                IsAppRunning = true, HasSession = true, IsPlaying = true,
                PlayerKind = MusicPlayerKind.NetEaseCloudMusic, AppName = "网易云音乐",
                Title = "晴天", Artist = "周杰伦"
            };

            ExportLoopingGif(
                Path.Combine(outputDir, "demo-battle.gif"),
                new[] { AgentKind.Antigravity, AgentKind.Codex, AgentKind.Claude, AgentKind.DeepSeek },
                PetActivity.Working,
                SynergyScene.BugBattle, sodaMusic, true,
                AccessoryStyle.None, AuraTheme.ObsidianClassic, SnackKind.None,
                false, 36, 0.07, 7, "v2.4 All-4 Squad: Cat + Dragon + Crab + Whale");

            ExportLoopingGif(
                Path.Combine(outputDir, "demo-crab-dance.gif"),
                new[] { AgentKind.Claude, AgentKind.DeepSeek },
                PetActivity.Idle,
                null, neteaseMusic, false,
                AccessoryStyle.PinkBow, AuraTheme.SakuraMacaron, SnackKind.Strawberry,
                true, 40, 0.075, 8, "Claude Crab + DeepSeek Whale · Dance & Snack");
        }

        private static void ExportLoopingGif(
            string outputGifPath,
            AgentKind[] kinds,
            PetActivity act,
            SynergyScene? forcedScene, MusicSnapshot music, bool collapsedBar,
            AccessoryStyle accessory, AuraTheme auraTheme, SnackKind snack,
            bool enableDance, int frameCount, double dt, ushort delayCentisec, string caption)
        {
            var settings = new AppSettings
            {
                PixelScale = 4,
                ShowAura = true,
                AuraThemeMode = (int)auraTheme,
                AccessoryMode = (int)accessory,
                ShowStatusBadges = true,
                EnableMusicDance = enableDance,
                SoloCompanionMode = false,
                MusicBarMode = (int)MusicBarVisibility.Auto,
                MusicBarCollapsed = collapsedBar
            };
            var eng = new StageEngine(settings.PixelScale);
            eng.Theatre.ForcedScene = forcedScene;

            var roster = new System.Collections.Generic.List<AgentSnapshot>();
            for (int i = 0; i < kinds.Length; i++)
            {
                roster.Add(new AgentSnapshot { Kind = kinds[i], Activity = act, ProcessRunning = true, CurrentTool = "work" });
            }
            var guest = new GuestSnapshot { ActiveGuest = GuestKind.None };
            eng.ApplyActiveRoster(roster, music, guest, settings.PixelScale);

            // Warm up stage so pets are already in battle formation / groove
            for (int w = 0; w < 22; w++) eng.Update(0.05, settings);

            int pw = (int)eng.StageWidth;
            int ph = (int)eng.StageHeight;
            var encoder = new GifBitmapEncoder();

            for (int f = 0; f < frameCount; f++)
            {
                if (snack != SnackKind.None && f == 6) eng.FeedSnack(snack, settings.PixelScale);
                eng.Update(dt, settings);

                var dv = new DrawingVisual();
                using (var dc = dv.RenderOpen())
                {
                    dc.DrawRectangle(PixelArt.GetBrush(Color.FromRgb(18, 22, 32)), null, new Rect(0, 0, pw, ph));
                    dc.DrawLine(PixelArt.GetPen(Color.FromArgb(65, 120, 140, 190), 1),
                        new Point(0, eng.FloorY + 2), new Point(eng.StageWidth, eng.FloorY + 2));
                    eng.Render(dc, settings, false);
                    var ft = new FormattedText(caption, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                        new Typeface("Consolas"), 10.5, PixelArt.GetBrush(Color.FromRgb(185, 196, 224)), 1.0);
                    dc.DrawText(ft, new Point(8, 4));
                }

                var rtb = new RenderTargetBitmap(pw, ph, 96, 96, PixelFormats.Pbgra32);
                rtb.Render(dv);

                var meta = new BitmapMetadata("gif");
                try
                {
                    meta.SetQuery("/grctlext/Delay", delayCentisec);
                    meta.SetQuery("/grctlext/Disposal", (byte)2);
                }
                catch { }
                encoder.Frames.Add(BitmapFrame.Create(rtb, null, meta, null));
            }

            using (var rawMs = new MemoryStream())
            {
                encoder.Save(rawMs);
                byte[] gifBytes = InjectNetscapeLoopExtension(rawMs.ToArray());
                File.WriteAllBytes(outputGifPath, gifBytes);
            }
        }

        private static byte[] InjectNetscapeLoopExtension(byte[] gif)
        {
            if (gif == null || gif.Length < 14) return gif;
            // Insert 19-byte NETSCAPE2.0 infinite loop block right after GIF89a header (6) + LSD (7) + optional GCT
            int pos = 13;
            byte packed = gif[10];
            if ((packed & 0x80) != 0)
            {
                int gctSize = 3 * (1 << ((packed & 0x07) + 1));
                pos += gctSize;
            }
            if (pos > gif.Length) return gif;

            byte[] netscape =
            {
                0x21, 0xFF, 0x0B,
                (byte)'N', (byte)'E', (byte)'T', (byte)'S', (byte)'C', (byte)'A', (byte)'P', (byte)'E', (byte)'2', (byte)'.', (byte)'0',
                0x03, 0x01, 0x00, 0x00, 0x00
            };

            byte[] output = new byte[gif.Length + netscape.Length];
            Buffer.BlockCopy(gif, 0, output, 0, pos);
            Buffer.BlockCopy(netscape, 0, output, pos, netscape.Length);
            Buffer.BlockCopy(gif, pos, output, pos + netscape.Length, gif.Length - pos);
            return output;
        }

        private static void RenderPreviewPanel(
            DrawingContext dc, double offsetX, double offsetY,
            PetActivity agyAct, PetActivity codexAct,
            SynergyScene? forcedScene, MusicSnapshot music, bool collapsedBar,
            GuestKind guest, double simSeconds, string caption,
            AccessoryStyle accessory = AccessoryStyle.None,
            AuraTheme auraTheme = AuraTheme.ObsidianClassic,
            SnackKind feedSnack = SnackKind.None,
            AgentKind leftKind = AgentKind.Antigravity,
            AgentKind rightKind = AgentKind.Codex)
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

            var agy = new AgentSnapshot { Kind = leftKind, Activity = agyAct, ProcessRunning = true, CurrentTool = "edit_file" };
            var codex = new AgentSnapshot { Kind = rightKind, Activity = codexAct, ProcessRunning = true, CurrentTool = "apply_patch" };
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
