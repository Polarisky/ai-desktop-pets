using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace AiDesktopPets
{
    /// <summary>
    /// Privacy-safe foreground app dwell detector for QQ (QQ/TIM) and WeChat (Weixin/WeChat).
    /// Checks ONLY the active foreground window's executable process name (never reads titles or chat text!).
    /// </summary>
    public class AppPresenceMonitor : IDisposable
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        private readonly object _lock = new object();
        private Thread _pollThread;
        private volatile bool _running;

        private GuestKind _currentForegroundApp = GuestKind.None;
        private double _dwellSeconds;
        private double _awaySeconds;
        private GuestKind _activeGuest = GuestKind.None;
        private bool _isLeaving;
        private IntPtr _lastHwnd = IntPtr.Zero;
        private GuestKind _lastHwndGuest = GuestKind.None;

        public int TriggerSeconds { get; set; }
        public GuestKind DemoGuestOverride { get; set; }

        public AppPresenceMonitor(int triggerSeconds)
        {
            TriggerSeconds = triggerSeconds;
            DemoGuestOverride = GuestKind.None;
        }

        public void Start()
        {
            if (_running) return;
            _running = true;
            _pollThread = new Thread(PollLoop)
            {
                IsBackground = true,
                Name = "AppPresenceMonitorPoll"
            };
            _pollThread.Start();
        }

        public GuestSnapshot GetSnapshot()
        {
            if (DemoGuestOverride != GuestKind.None)
            {
                return new GuestSnapshot
                {
                    ActiveGuest = DemoGuestOverride,
                    IsLeaving = false,
                    DwellSeconds = Math.Max(15, TriggerSeconds),
                    SourceLabel = "演示"
                };
            }

            lock (_lock)
            {
                return new GuestSnapshot
                {
                    ActiveGuest = _activeGuest,
                    IsLeaving = _isLeaving,
                    DwellSeconds = _dwellSeconds,
                    SourceLabel = (_activeGuest == GuestKind.QQPenguin) ? "QQ 前台" : ((_activeGuest == GuestKind.WeChatBubble) ? "微信前台" : "")
                };
            }
        }

        private void PollLoop()
        {
            const double stepSec = 1.0;
            while (_running)
            {
                try
                {
                    int threshold = TriggerSeconds;
                    if (threshold <= 0)
                    {
                        lock (_lock)
                        {
                            _activeGuest = GuestKind.None;
                            _isLeaving = false;
                            _dwellSeconds = 0;
                            _awaySeconds = 0;
                        }
                    }
                    else
                    {
                        GuestKind fg = DetectForegroundGuest();
                        lock (_lock)
                        {
                            if (fg != GuestKind.None)
                            {
                                _awaySeconds = 0;
                                _isLeaving = false;
                                if (fg == _currentForegroundApp)
                                {
                                    _dwellSeconds += stepSec;
                                }
                                else
                                {
                                    _currentForegroundApp = fg;
                                    _dwellSeconds = stepSec;
                                }

                                if (_dwellSeconds >= threshold)
                                {
                                    _activeGuest = fg;
                                }
                            }
                            else
                            {
                                _currentForegroundApp = GuestKind.None;
                                _dwellSeconds = 0;

                                if (_activeGuest != GuestKind.None)
                                {
                                    _awaySeconds += stepSec;
                                    // Wave goodbye for ~2.5s after 6s away, then dismiss cleanly at 8.5s
                                    if (_awaySeconds >= 8.5)
                                    {
                                        _activeGuest = GuestKind.None;
                                        _isLeaving = false;
                                        _awaySeconds = 0;
                                    }
                                    else if (_awaySeconds >= 6.0)
                                    {
                                        _isLeaving = true;
                                    }
                                }
                            }
                        }
                    }
                }
                catch { }

                Thread.Sleep(1000);
            }
        }

        private GuestKind DetectForegroundGuest()
        {
            try
            {
                IntPtr hwnd = GetForegroundWindow();
                if (hwnd == IntPtr.Zero)
                {
                    _lastHwnd = IntPtr.Zero;
                    _lastHwndGuest = GuestKind.None;
                    return GuestKind.None;
                }

                // Fast path: same foreground window as 1s ago => zero process lookup allocations!
                if (hwnd == _lastHwnd)
                {
                    return _lastHwndGuest;
                }

                uint pid;
                GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0)
                {
                    _lastHwnd = hwnd;
                    _lastHwndGuest = GuestKind.None;
                    return GuestKind.None;
                }

                GuestKind detected = GuestKind.None;
                using (var proc = Process.GetProcessById((int)pid))
                {
                    string name = proc.ProcessName ?? "";
                    if (string.Equals(name, "QQ", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(name, "TIM", StringComparison.OrdinalIgnoreCase))
                    {
                        detected = GuestKind.QQPenguin;
                    }
                    else if (string.Equals(name, "Weixin", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(name, "WeChat", StringComparison.OrdinalIgnoreCase))
                    {
                        detected = GuestKind.WeChatBubble;
                    }
                }
                _lastHwnd = hwnd;
                _lastHwndGuest = detected;
                return detected;
            }
            catch { }
            return GuestKind.None;
        }

        public void Dispose()
        {
            _running = false;
        }
    }
}
