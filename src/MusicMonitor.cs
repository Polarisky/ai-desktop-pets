using System;
using System.Runtime.InteropServices;
using System.Threading;
using Windows.Foundation;
using Windows.Media.Control;

namespace AiDesktopPets
{
    /// <summary>
    /// Native Windows SMTC integration supporting 汽水音乐, 网易云音乐, and QQ音乐 out-of-the-box!
    /// Automatically hides when the music player closes, and optionally supports any browser/media player.
    /// </summary>
    public class MusicMonitor : IDisposable
    {
        private const byte VK_MEDIA_NEXT_TRACK = 0xB0;
        private const byte VK_MEDIA_PREV_TRACK = 0xB1;
        private const byte VK_MEDIA_PLAY_PAUSE = 0xB3;
        private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint TH32CS_SNAPPROCESS = 0x00000002;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct PROCESSENTRY32W
        {
            public uint dwSize;
            public uint cntUsage;
            public uint th32ProcessID;
            public IntPtr th32DefaultHeapID;
            public uint th32ModuleID;
            public uint cntThreads;
            public uint th32ParentProcessID;
            public int pcPriClassBase;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szExeFile;
        }

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Process32FirstW(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Process32NextW(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        private readonly object _lock = new object();
        private readonly object _refreshLock = new object();
        private GlobalSystemMediaTransportControlsSessionManager _manager;
        private GlobalSystemMediaTransportControlsSession _preferredSession;
        private MusicSnapshot _snapshot = new MusicSnapshot { AppName = "音乐" };
        private Thread _pollThread;
        private volatile bool _running;
        private bool _forceDanceDemo;
        private volatile bool _allowAnyPlayer;
        private string _lastSessionId = "";
        private DateTime _lastPropsFetchUtc = DateTime.MinValue;
        private DateTime _lastProcCheckUtc = DateTime.MinValue;

        private bool _sodaProcAlive;
        private bool _neteaseProcAlive;
        private bool _qqMusicProcAlive;
        private GlobalSystemMediaTransportControlsSessionPlaybackStatus _lastStatus = GlobalSystemMediaTransportControlsSessionPlaybackStatus.Closed;

        public bool ForceDanceDemo
        {
            get { return _forceDanceDemo; }
            set { _forceDanceDemo = value; }
        }

        public bool AllowAnyMediaPlayer
        {
            get { return _allowAnyPlayer; }
            set { _allowAnyPlayer = value; }
        }

        public void Start()
        {
            if (_running) return;
            _running = true;
            _pollThread = new Thread(PollLoop)
            {
                IsBackground = true,
                Name = "MusicMonitorPoll"
            };
            _pollThread.Start();
        }

        public MusicSnapshot GetSnapshot()
        {
            if (_forceDanceDemo)
            {
                return new MusicSnapshot
                {
                    IsAppRunning = true,
                    HasSession = true,
                    IsPlaying = true,
                    PlayerKind = _neteaseProcAlive ? MusicPlayerKind.NetEaseCloudMusic : MusicPlayerKind.SodaMusic,
                    AppName = _neteaseProcAlive ? "网易云音乐" : "汽水音乐",
                    Title = "快乐节拍演示 · 开心办公中",
                    Artist = "AI 桌宠 DJ"
                };
            }

            lock (_lock)
            {
                return new MusicSnapshot
                {
                    IsAppRunning = _snapshot.IsAppRunning,
                    HasSession = _snapshot.HasSession,
                    IsPlaying = _snapshot.IsPlaying,
                    PlayerKind = _snapshot.PlayerKind,
                    AppName = _snapshot.AppName,
                    Title = _snapshot.Title,
                    Artist = _snapshot.Artist
                };
            }
        }

        public void TogglePlayPause()
        {
            ExecuteMediaAction(s => s.TryTogglePlayPauseAsync(), VK_MEDIA_PLAY_PAUSE);
        }

        public void NextTrack()
        {
            ExecuteMediaAction(s => s.TrySkipNextAsync(), VK_MEDIA_NEXT_TRACK);
        }

        public void PreviousTrack()
        {
            ExecuteMediaAction(s => s.TrySkipPreviousAsync(), VK_MEDIA_PREV_TRACK);
        }

        private static T AwaitWinRt<T>(IAsyncOperation<T> op, int timeoutMs)
        {
            if (op == null) return default(T);
            int disposed = 0;
            using (var done = new ManualResetEventSlim(false))
            {
                op.Completed = (info, status) =>
                {
                    if (Interlocked.CompareExchange(ref disposed, 0, 0) == 0)
                    {
                        try { done.Set(); } catch (ObjectDisposedException) { }
                    }
                };
                try
                {
                    if (op.Status == AsyncStatus.Started)
                    {
                        if (!done.Wait(timeoutMs)) return default(T);
                    }
                    if (op.Status == AsyncStatus.Completed)
                    {
                        return op.GetResults();
                    }
                }
                finally
                {
                    Interlocked.Exchange(ref disposed, 1);
                }
            }
            return default(T);
        }

        private void ExecuteMediaAction(Func<GlobalSystemMediaTransportControlsSession, IAsyncOperation<bool>> winrtAction, byte fallbackVk)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                bool handled = false;
                try
                {
                    GlobalSystemMediaTransportControlsSession target = null;
                    lock (_lock) { target = _preferredSession; }

                    if (target == null && _manager != null)
                    {
                        target = PickBestSession(_manager, _allowAnyPlayer);
                    }

                    if (target != null)
                    {
                        handled = AwaitWinRt(winrtAction(target), 1200);
                    }
                }
                catch
                {
                    handled = false;
                }

                if (!handled)
                {
                    SendMediaKey(fallbackVk);
                }

                _lastPropsFetchUtc = DateTime.MinValue;
                Thread.Sleep(260);
                RefreshOnce();
                Thread.Sleep(450);
                RefreshOnce();
            });
        }

        private static void SendMediaKey(byte vk)
        {
            try
            {
                keybd_event(vk, 0, KEYEVENTF_EXTENDEDKEY, UIntPtr.Zero);
                keybd_event(vk, 0, KEYEVENTF_EXTENDEDKEY | KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
            catch { }
        }

        private void PollLoop()
        {
            TryInitManager();

            while (_running)
            {
                try
                {
                    if (_manager == null) TryInitManager();
                    RefreshOnce();
                }
                catch { }

                Thread.Sleep(750);
            }
        }

        private void TryInitManager()
        {
            try
            {
                _manager = AwaitWinRt(GlobalSystemMediaTransportControlsSessionManager.RequestAsync(), 2500);
            }
            catch
            {
                _manager = null;
            }
        }

        private void RefreshOnce()
        {
            if (!Monitor.TryEnter(_refreshLock)) return;
            try
            {
                RefreshOnceCore();
            }
            catch (COMException)
            {
                _manager = null;
            }
            catch { }
            finally
            {
                Monitor.Exit(_refreshLock);
            }
        }

        private void RefreshOnceCore()
        {
            DateTime now = DateTime.UtcNow;
            if ((now - _lastProcCheckUtc).TotalSeconds >= 2.2)
            {
                _lastProcCheckUtc = now;
                ScanMusicProcesses();
            }

            GlobalSystemMediaTransportControlsSession session = (_manager != null) ? PickBestSession(_manager, _allowAnyPlayer) : null;
            MusicPlayerKind sessionKind = (session != null) ? ClassifyAppId(session.SourceAppUserModelId) : MusicPlayerKind.None;

            // Verify the detected player is actually alive (so closing SodaMusic or NetEase Cloud Music hides the bar!)
            bool sessionAlive = false;
            if (sessionKind == MusicPlayerKind.SodaMusic) sessionAlive = _sodaProcAlive || IsSessionPlaying(session);
            else if (sessionKind == MusicPlayerKind.NetEaseCloudMusic) sessionAlive = _neteaseProcAlive || IsSessionPlaying(session);
            else if (sessionKind == MusicPlayerKind.QQMusic) sessionAlive = _qqMusicProcAlive || IsSessionPlaying(session);
            else if (sessionKind == MusicPlayerKind.Other && _allowAnyPlayer) sessionAlive = true;

            if (!sessionAlive || session == null)
            {
                // Fallback if a native music app is open but hasn't started an SMTC session yet
                MusicPlayerKind openKind = _neteaseProcAlive ? MusicPlayerKind.NetEaseCloudMusic
                    : (_sodaProcAlive ? MusicPlayerKind.SodaMusic
                    : (_qqMusicProcAlive ? MusicPlayerKind.QQMusic : MusicPlayerKind.None));

                lock (_lock)
                {
                    _preferredSession = null;
                    _snapshot.IsAppRunning = (openKind != MusicPlayerKind.None);
                    _snapshot.HasSession = false;
                    _snapshot.IsPlaying = false;
                    _snapshot.PlayerKind = openKind;
                    _snapshot.AppName = FriendlyPlayerName(openKind, "");
                    _snapshot.Title = "";
                    _snapshot.Artist = "";
                }
                _lastSessionId = "";
                return;
            }

            string appId = session.SourceAppUserModelId ?? "";
            var pb = session.GetPlaybackInfo();
            var status = (pb != null) ? pb.PlaybackStatus : GlobalSystemMediaTransportControlsSessionPlaybackStatus.Closed;
            bool playing = (status == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing);

            bool needProps = (appId != _lastSessionId) ||
                             (status != _lastStatus) ||
                             (now - _lastPropsFetchUtc).TotalSeconds >= 2.2;

            string title = null;
            string artist = null;
            if (needProps)
            {
                _lastSessionId = appId;
                _lastStatus = status;
                _lastPropsFetchUtc = now;
                try
                {
                    var props = AwaitWinRt(session.TryGetMediaPropertiesAsync(), 1200);
                    if (props != null)
                    {
                        title = props.Title ?? "";
                        artist = props.Artist ?? "";
                    }
                }
                catch { }
            }

            lock (_lock)
            {
                _preferredSession = session;
                _snapshot.IsAppRunning = true;
                _snapshot.HasSession = true;
                _snapshot.IsPlaying = playing;
                _snapshot.PlayerKind = sessionKind;
                _snapshot.AppName = FriendlyPlayerName(sessionKind, appId);
                if (title != null) _snapshot.Title = title;
                if (artist != null) _snapshot.Artist = artist;
            }
        }

        private static bool IsSessionPlaying(GlobalSystemMediaTransportControlsSession s)
        {
            if (s == null) return false;
            var pb = s.GetPlaybackInfo();
            return pb != null && pb.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        }

        private static GlobalSystemMediaTransportControlsSession PickBestSession(GlobalSystemMediaTransportControlsSessionManager mgr, bool allowAny)
        {
            try
            {
                var sessions = mgr.GetSessions();
                if (sessions == null || sessions.Count == 0) return null;

                GlobalSystemMediaTransportControlsSession nativePlaying = null;
                GlobalSystemMediaTransportControlsSession nativePaused = null;
                GlobalSystemMediaTransportControlsSession otherPlaying = null;

                for (int i = 0; i < sessions.Count; i++)
                {
                    var s = sessions[i];
                    if (s == null) continue;
                    MusicPlayerKind kind = ClassifyAppId(s.SourceAppUserModelId);
                    bool playing = IsSessionPlaying(s);

                    if (kind == MusicPlayerKind.SodaMusic || kind == MusicPlayerKind.NetEaseCloudMusic || kind == MusicPlayerKind.QQMusic)
                    {
                        if (playing && nativePlaying == null) nativePlaying = s;
                        if (nativePaused == null) nativePaused = s;
                    }
                    else if (allowAny && playing && otherPlaying == null)
                    {
                        otherPlaying = s;
                    }
                }

                if (nativePlaying != null) return nativePlaying;
                if (nativePaused != null) return nativePaused;
                if (allowAny) return otherPlaying ?? mgr.GetCurrentSession();
                return null;
            }
            catch
            {
                return null;
            }
        }

        private static MusicPlayerKind ClassifyAppId(string appId)
        {
            if (string.IsNullOrEmpty(appId)) return MusicPlayerKind.None;
            if (appId.IndexOf("汽水", StringComparison.OrdinalIgnoreCase) >= 0 ||
                appId.IndexOf("soda", StringComparison.OrdinalIgnoreCase) >= 0 ||
                appId.IndexOf("qishui", StringComparison.OrdinalIgnoreCase) >= 0 ||
                appId.IndexOf("luna", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return MusicPlayerKind.SodaMusic;
            }
            if (appId.IndexOf("cloudmusic", StringComparison.OrdinalIgnoreCase) >= 0 ||
                appId.IndexOf("netease", StringComparison.OrdinalIgnoreCase) >= 0 ||
                appId.IndexOf("网易云", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return MusicPlayerKind.NetEaseCloudMusic;
            }
            if (appId.IndexOf("qqmusic", StringComparison.OrdinalIgnoreCase) >= 0 ||
                appId.IndexOf("qq音乐", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return MusicPlayerKind.QQMusic;
            }
            return MusicPlayerKind.Other;
        }

        private static string FriendlyPlayerName(MusicPlayerKind kind, string rawAppId)
        {
            switch (kind)
            {
                case MusicPlayerKind.SodaMusic: return "汽水音乐";
                case MusicPlayerKind.NetEaseCloudMusic: return "网易云音乐";
                case MusicPlayerKind.QQMusic: return "QQ音乐";
                case MusicPlayerKind.Other: return CleanAppName(rawAppId);
                default: return "";
            }
        }

        private static string CleanAppName(string appId)
        {
            if (string.IsNullOrEmpty(appId)) return "音乐";
            int ex = appId.IndexOf('!');
            if (ex > 0) appId = appId.Substring(0, ex);
            int dot = appId.LastIndexOf('.');
            if (dot >= 0 && dot < appId.Length - 1) return appId.Substring(dot + 1);
            return appId;
        }

        private void ScanMusicProcesses()
        {
            bool soda = false, netease = false, qq = false;
            IntPtr snap = IntPtr.Zero;
            try
            {
                snap = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
                if (snap != IntPtr.Zero && snap.ToInt64() != -1)
                {
                    var pe = new PROCESSENTRY32W { dwSize = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32W)) };
                    if (Process32FirstW(snap, ref pe))
                    {
                        do
                        {
                            string exe = pe.szExeFile ?? "";
                            if (!soda && exe.Equals("SodaMusic.exe", StringComparison.OrdinalIgnoreCase)) soda = true;
                            if (!netease && exe.Equals("cloudmusic.exe", StringComparison.OrdinalIgnoreCase)) netease = true;
                            if (!qq && exe.Equals("QQMusic.exe", StringComparison.OrdinalIgnoreCase)) qq = true;
                            if (soda && netease && qq) break;
                        } while (Process32NextW(snap, ref pe));
                    }
                }
            }
            catch { }
            finally
            {
                if (snap != IntPtr.Zero && snap.ToInt64() != -1) CloseHandle(snap);
            }

            _sodaProcAlive = soda;
            _neteaseProcAlive = netease;
            _qqMusicProcAlive = qq;
        }

        public void Dispose()
        {
            _running = false;
        }
    }
}
