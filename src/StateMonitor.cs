using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace AiDesktopPets
{
    public enum DemoOverrideMode
    {
        Live = 0,
        BothWorking = 1,
        AgyWorking = 2,
        CodexWorking = 3,
        CodexNeedsAttention = 4,
        BothCompleted = 5,
        BothSleeping = 6,
        ClaudeWorking = 7,
        DeepSeekWorking = 8,
        AllFourWorking = 9
    }

    internal class SessionRecord
    {
        public string Id;
        public PetActivity Activity;
        public string ToolName;
        public string Channel; // "Hook" | "Log"
        public string LastEventLabel;
        public DateTime LastUpdateUtc;
        public DateTime? CompletedUntilUtc;
    }

    /// <summary>
    /// Dual-channel monitoring engine for Antigravity and Codex:
    /// 1) Real-time UDP Hook receiver (instant transitions, tool awareness, Codex PermissionRequest alerts)
    /// 2) Passive FileSystemWatcher on local JSONL logs (Antigravity brain transcripts + Codex rollout logs)
    /// 3) Lightweight process detection + anti-stuck watchdog timers
    /// </summary>
    public class StateMonitor : IDisposable
    {
        private readonly int _udpPort;
        private readonly object _lock = new object();
        private readonly Dictionary<string, SessionRecord> _agySessions = new Dictionary<string, SessionRecord>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SessionRecord> _codexSessions = new Dictionary<string, SessionRecord>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SessionRecord> _claudeSessions = new Dictionary<string, SessionRecord>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SessionRecord> _deepseekSessions = new Dictionary<string, SessionRecord>(StringComparer.OrdinalIgnoreCase);

        private readonly ConcurrentQueue<string> _dirtyAgyFiles = new ConcurrentQueue<string>();
        private readonly ConcurrentQueue<string> _dirtyCodexFiles = new ConcurrentQueue<string>();
        private readonly ConcurrentQueue<string> _dirtyClaudeFiles = new ConcurrentQueue<string>();
        private readonly ConcurrentQueue<string> _dirtyDeepSeekFiles = new ConcurrentQueue<string>();
        private readonly Dictionary<string, long> _fileLastLen = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _lockUuidCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _scannedCodexSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly byte[] _tailBuf = new byte[65536];

        private UdpClient _udp;
        private Thread _udpThread;
        private Thread _pollThread;
        private FileSystemWatcher _agyWatcher;
        private FileSystemWatcher _codexWatcher;
        private FileSystemWatcher _claudeWatcher;
        private FileSystemWatcher _deepseekWatcher;
        private volatile bool _running;

        private bool _agyProcessAlive;
        private bool _codexProcessAlive;
        private bool _claudeProcessAlive;
        private bool _deepseekProcessAlive;
        private DateTime _lastProcessCheckUtc = DateTime.MinValue;
        private DateTime _lastInitialScanUtc = DateTime.MinValue;

        public DemoOverrideMode DemoMode { get; set; }
        public int HookPacketsReceived { get; private set; }
        public bool UdpBoundSuccessfully { get; private set; }

        private readonly string _agyBrainRoot;
        private readonly string _codexSessionsRoot;
        private readonly string _codexLocksRoot;
        private readonly string _claudeProjectsRoot;
        private readonly string _dshRoot;
        private readonly List<string> _extraCodexPaths = new List<string>();
        private DateTime _lastLockResolveUtc = DateTime.MinValue;

        public StateMonitor(int udpPort)
        {
            _udpPort = udpPort;
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            _agyBrainRoot = Path.Combine(home, ".gemini", "antigravity", "brain");
            _codexSessionsRoot = Path.Combine(home, ".codex", "sessions");
            _codexLocksRoot = Path.Combine(home, ".codex", "thread-writer-locks");
            _claudeProjectsRoot = Path.Combine(home, ".claude", "projects");
            string dshEnv = Environment.GetEnvironmentVariable("DSH_HOME");
            _dshRoot = (!string.IsNullOrWhiteSpace(dshEnv)) ? dshEnv.Trim() : Path.Combine(home, ".dsh");
            DemoMode = DemoOverrideMode.Live;
        }

        public void Start()
        {
            if (_running) return;
            _running = true;

            StartUdpListener();
            StartFileWatchers();

            _pollThread = new Thread(PollLoop)
            {
                IsBackground = true,
                Name = "StateMonitorPoll"
            };
            _pollThread.Start();
        }

        private void StartUdpListener()
        {
            try
            {
                _udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, _udpPort));
                UdpBoundSuccessfully = true;
                _udpThread = new Thread(UdpLoop)
                {
                    IsBackground = true,
                    Name = "StateMonitorUdp"
                };
                _udpThread.Start();
            }
            catch
            {
                UdpBoundSuccessfully = false;
            }
        }

        private void StartFileWatchers()
        {
            try
            {
                if (_agyWatcher == null && Directory.Exists(_agyBrainRoot))
                {
                    _agyWatcher = new FileSystemWatcher(_agyBrainRoot, "transcript.jsonl")
                    {
                        IncludeSubdirectories = true,
                        NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime
                    };
                    _agyWatcher.Changed += (s, e) => EnqueueBounded(_dirtyAgyFiles, e.FullPath);
                    _agyWatcher.Created += (s, e) => EnqueueBounded(_dirtyAgyFiles, e.FullPath);
                    _agyWatcher.EnableRaisingEvents = true;
                }
            }
            catch { }

            try
            {
                if (_codexWatcher == null && Directory.Exists(_codexSessionsRoot))
                {
                    _codexWatcher = new FileSystemWatcher(_codexSessionsRoot, "rollout-*.jsonl")
                    {
                        IncludeSubdirectories = true,
                        NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime
                    };
                    _codexWatcher.Changed += (s, e) => EnqueueBounded(_dirtyCodexFiles, e.FullPath);
                    _codexWatcher.Created += (s, e) => EnqueueBounded(_dirtyCodexFiles, e.FullPath);
                    _codexWatcher.EnableRaisingEvents = true;
                }
            }
            catch { }

            try
            {
                if (_claudeWatcher == null && Directory.Exists(_claudeProjectsRoot))
                {
                    _claudeWatcher = new FileSystemWatcher(_claudeProjectsRoot, "*.jsonl")
                    {
                        IncludeSubdirectories = true,
                        NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime
                    };
                    _claudeWatcher.Changed += (s, e) => EnqueueBounded(_dirtyClaudeFiles, e.FullPath);
                    _claudeWatcher.Created += (s, e) => EnqueueBounded(_dirtyClaudeFiles, e.FullPath);
                    _claudeWatcher.EnableRaisingEvents = true;
                }
            }
            catch { }

            try
            {
                if (_deepseekWatcher == null && Directory.Exists(_dshRoot))
                {
                    // DeepSeekHarness (dsh) stores append-only .jsonl or .jsonl.zst session trajectories under ~/.dsh
                    _deepseekWatcher = new FileSystemWatcher(_dshRoot, "*.jsonl*")
                    {
                        IncludeSubdirectories = true,
                        NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime
                    };
                    _deepseekWatcher.Changed += (s, e) => EnqueueBounded(_dirtyDeepSeekFiles, e.FullPath);
                    _deepseekWatcher.Created += (s, e) => EnqueueBounded(_dirtyDeepSeekFiles, e.FullPath);
                    _deepseekWatcher.EnableRaisingEvents = true;
                }
            }
            catch { }
        }

        private static void EnqueueBounded(ConcurrentQueue<string> q, string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (q.Count < 64) q.Enqueue(path);
        }

        private void UdpLoop()
        {
            var serializer = new JavaScriptSerializer();
            var ep = new IPEndPoint(IPAddress.Any, 0);
            while (_running)
            {
                try
                {
                    byte[] data = _udp.Receive(ref ep);
                    string json = Encoding.UTF8.GetString(data);
                    var ev = serializer.Deserialize<PetEventPayload>(json);
                    if (ev != null)
                    {
                        HookPacketsReceived++;
                        HandleHookEvent(ev);
                    }
                }
                catch (SocketException)
                {
                    if (!_running) break;
                }
                catch
                {
                    // Ignore malformed packet
                }
            }
        }

        private void HandleHookEvent(PetEventPayload ev)
        {
            string src = (ev.source ?? "").ToLowerInvariant();
            string name = ev.eventName ?? "";
            string sid = string.IsNullOrEmpty(ev.sessionId) ? "default" : ev.sessionId;
            DateTime now = DateTime.UtcNow;

            lock (_lock)
            {
                if (src == "antigravity")
                {
                    _agyProcessAlive = true;
                    var rec = GetOrCreate(_agySessions, sid);
                    rec.Channel = "Hook";
                    rec.LastUpdateUtc = now;
                    rec.LastEventLabel = name + (string.IsNullOrEmpty(ev.toolName) ? "" : ":" + ev.toolName);
                    rec.CompletedUntilUtc = null;

                    if (Eq(name, "SessionStart"))
                    {
                        if (rec.Activity == PetActivity.Offline) rec.Activity = PetActivity.Idle;
                    }
                    else if (Eq(name, "PreInvocation") || Eq(name, "PostInvocation"))
                    {
                        rec.Activity = PetActivity.Thinking;
                        rec.ToolName = "";
                    }
                    else if (Eq(name, "PreToolUse"))
                    {
                        rec.Activity = PetActivity.Working;
                        rec.ToolName = ev.toolName ?? "";
                    }
                    else if (Eq(name, "PostToolUse"))
                    {
                        if (ev.hasError)
                        {
                            rec.Activity = PetActivity.NeedsAttention;
                        }
                        else
                        {
                            rec.Activity = PetActivity.Thinking;
                        }
                        rec.ToolName = ev.toolName ?? "";
                    }
                    else if (Eq(name, "Stop"))
                    {
                        if (ev.hasError)
                        {
                            rec.Activity = PetActivity.NeedsAttention;
                            rec.CompletedUntilUtc = now.AddSeconds(4.5);
                        }
                        else
                        {
                            rec.Activity = PetActivity.Completed;
                            rec.CompletedUntilUtc = now.AddSeconds(3.5);
                        }
                        rec.ToolName = "";
                    }
                }
                else if (src == "codex")
                {
                    _codexProcessAlive = true;
                    var rec = GetOrCreate(_codexSessions, sid);
                    rec.Channel = "Hook";
                    rec.LastUpdateUtc = now;
                    rec.LastEventLabel = name + (string.IsNullOrEmpty(ev.toolName) ? "" : ":" + ev.toolName);
                    rec.CompletedUntilUtc = null;

                    if (Eq(name, "SessionStart"))
                    {
                        if (rec.Activity == PetActivity.Offline) rec.Activity = PetActivity.Idle;
                    }
                    else if (Eq(name, "UserPromptSubmit") || Eq(name, "PreModelRequest") || Eq(name, "PostModelRequest") || Eq(name, "PreCompact"))
                    {
                        rec.Activity = PetActivity.Thinking;
                        rec.ToolName = "";
                    }
                    else if (Eq(name, "PreToolUse") || Eq(name, "PostToolUse") || Eq(name, "SubagentStart"))
                    {
                        rec.Activity = PetActivity.Working;
                        rec.ToolName = ev.toolName ?? "";
                    }
                    else if (Eq(name, "PermissionRequest"))
                    {
                        rec.Activity = PetActivity.NeedsAttention;
                        rec.ToolName = ev.toolName ?? "Approval";
                    }
                    else if (Eq(name, "Stop") || Eq(name, "Interrupt") || Eq(name, "SessionEnd"))
                    {
                        rec.Activity = PetActivity.Completed;
                        rec.CompletedUntilUtc = now.AddSeconds(3.5);
                        rec.ToolName = "";
                    }
                }
                else if (src == "claude" || src == "claude-code" ||
                         src == "deepseek" || src == "dsh" || src == "deepseek-harness" ||
                         src == "generic" || src == "custom")
                {
                    // Claude Code, DeepSeekHarness (dsh) hooks, OR Open Generic Webhook/UDP protocol!
                    Dictionary<string, SessionRecord> targetMap = _claudeSessions;
                    if (src == "deepseek" || src == "dsh" || src == "deepseek-harness")
                    {
                        _deepseekProcessAlive = true;
                        targetMap = _deepseekSessions;
                    }
                    else if (src == "generic" || src == "custom")
                    {
                        string det = (ev.detail ?? "").ToLowerInvariant();
                        if (det == "antigravity" || det == "cat")
                        {
                            _agyProcessAlive = true;
                            targetMap = _agySessions;
                        }
                        else if (det == "codex" || det == "dragon")
                        {
                            _codexProcessAlive = true;
                            targetMap = _codexSessions;
                        }
                        else if (det == "deepseek" || det == "dsh" || det == "whale")
                        {
                            _deepseekProcessAlive = true;
                            targetMap = _deepseekSessions;
                        }
                        else
                        {
                            _claudeProcessAlive = true;
                            targetMap = _claudeSessions;
                        }
                    }
                    else
                    {
                        _claudeProcessAlive = true;
                    }

                    var rec = GetOrCreate(targetMap, sid);
                    rec.Channel = (src == "generic" || src == "custom") ? "Generic" : "Hook";
                    rec.LastUpdateUtc = now;
                    rec.LastEventLabel = name + (string.IsNullOrEmpty(ev.toolName) ? "" : ":" + ev.toolName);
                    rec.CompletedUntilUtc = null;

                    if (Eq(name, "SessionStart") || Eq(name, "Idle"))
                    {
                        rec.Activity = PetActivity.Idle;
                        rec.ToolName = "";
                    }
                    else if (Eq(name, "UserPromptSubmit") || Eq(name, "Thinking") || Eq(name, "PreCompact"))
                    {
                        rec.Activity = PetActivity.Thinking;
                        rec.ToolName = "";
                    }
                    else if (Eq(name, "PreToolUse") || Eq(name, "PostToolUse") || Eq(name, "SubagentStart") || Eq(name, "Working"))
                    {
                        rec.Activity = PetActivity.Working;
                        rec.ToolName = ev.toolName ?? "";
                    }
                    else if (Eq(name, "PermissionRequest") || Eq(name, "NeedsAttention") ||
                             (Eq(name, "Notification") && (ev.detail ?? "").IndexOf("permission", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        rec.Activity = PetActivity.NeedsAttention;
                        rec.ToolName = string.IsNullOrEmpty(ev.toolName) ? "Approval" : ev.toolName;
                    }
                    else if (Eq(name, "Stop") || Eq(name, "SubagentStop") || Eq(name, "SessionEnd") || Eq(name, "Completed"))
                    {
                        rec.Activity = PetActivity.Completed;
                        rec.CompletedUntilUtc = now.AddSeconds(3.5);
                        rec.ToolName = "";
                    }
                }
            }
        }

        private void PollLoop()
        {
            while (_running)
            {
                try
                {
                    DateTime now = DateTime.UtcNow;

                    // 1. Check live processes every 5s (Hooks + FileSystemWatcher handle active work instantly)
                    if ((now - _lastProcessCheckUtc).TotalSeconds >= 5.0)
                    {
                        _lastProcessCheckUtc = now;
                        RefreshProcesses();
                    }

                    // 2. Fast active log tail poll every 1.2s (reads true kernel FileStream.Length + JSON timestamps,
                    //    completely immune to Windows NTFS caching stale LastWriteTimeUtc on open write handles!)
                    if ((now - _lastInitialScanUtc).TotalSeconds >= 1.2)
                    {
                        _lastInitialScanUtc = now;
                        if (_agyWatcher == null || _codexWatcher == null || _claudeWatcher == null || _deepseekWatcher == null) StartFileWatchers();
                        if (_fileLastLen.Count > 256) _fileLastLen.Clear();
                        ScanRecentActiveLogs(now);
                    }

                    // 3. Drain FileSystemWatcher dirty queues
                    DrainAgyDirtyFiles(now);
                    DrainCodexDirtyFiles(now);
                    DrainClaudeDirtyFiles(now);
                    DrainDeepSeekDirtyFiles(now);

                    // 4. Expire completed animations & watchdog stuck sessions
                    PruneSessions(now);
                }
                catch
                {
                    // Stay resilient
                }

                Thread.Sleep(350);
            }
        }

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

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Process32FirstW(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Process32NextW(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        private void RefreshProcesses()
        {
            bool agy = false;
            bool codex = false;
            bool claude = false;
            bool deepseek = false;
            IntPtr snap = IntPtr.Zero;
            try
            {
                // Zero-managed-wrapper Win32 process scan (avoids allocating ~250 Process objects every 5s!)
                snap = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
                if (snap != IntPtr.Zero && snap.ToInt64() != -1)
                {
                    var pe = new PROCESSENTRY32W { dwSize = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32W)) };
                    if (Process32FirstW(snap, ref pe))
                    {
                        do
                        {
                            string exe = pe.szExeFile ?? "";
                            if (!agy && (exe.IndexOf("Antigravity", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                         exe.Equals("language_server.exe", StringComparison.OrdinalIgnoreCase)))
                            {
                                agy = true;
                            }
                            if (!codex && (exe.Equals("codex.exe", StringComparison.OrdinalIgnoreCase) ||
                                           exe.IndexOf("codex-computer-use", StringComparison.OrdinalIgnoreCase) >= 0))
                            {
                                codex = true;
                            }
                            if (!claude && (exe.Equals("claude.exe", StringComparison.OrdinalIgnoreCase) ||
                                            exe.Equals("claude-code.exe", StringComparison.OrdinalIgnoreCase)))
                            {
                                claude = true;
                            }
                            if (!deepseek && (exe.Equals("dsh.exe", StringComparison.OrdinalIgnoreCase) ||
                                              exe.IndexOf("deepseek", StringComparison.OrdinalIgnoreCase) >= 0))
                            {
                                deepseek = true;
                            }
                            if (agy && codex && claude && deepseek) break;
                        } while (Process32NextW(snap, ref pe));
                    }
                }
            }
            catch { }
            finally
            {
                if (snap != IntPtr.Zero && snap.ToInt64() != -1) CloseHandle(snap);
            }

            lock (_lock)
            {
                _agyProcessAlive = agy;
                _codexProcessAlive = codex;
                _claudeProcessAlive = claude;
                _deepseekProcessAlive = deepseek;
            }
        }

        private void ScanRecentActiveLogs(DateTime nowUtc)
        {
            // Antigravity: inspect recently created/updated brain transcripts (check true FileStream length!)
            try
            {
                if (Directory.Exists(_agyBrainRoot))
                {
                    foreach (string dir in Directory.GetDirectories(_agyBrainRoot))
                    {
                        try
                        {
                            // Skip obviously ancient brain dirs (> 24h untouched dir metadata) to stay ultra-fast
                            var di = new DirectoryInfo(dir);
                            if ((nowUtc - di.LastWriteTimeUtc).TotalHours > 24.0) continue;

                            string tp = Path.Combine(dir, ".system_generated", "logs", "transcript.jsonl");
                            if (File.Exists(tp))
                            {
                                ProcessAgyTranscript(tp, nowUtc);
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }

            // Codex: inspect ALL rollout files in today's & yesterday's folders + any locked older resumed threads!
            try
            {
                if (Directory.Exists(_codexSessionsRoot))
                {
                    if ((nowUtc - _lastLockResolveUtc).TotalSeconds >= 20.0)
                    {
                        _lastLockResolveUtc = nowUtc;
                        RefreshLockedOlderCodexRollouts();
                    }

                    _scannedCodexSet.Clear();
                    var checkDates = new[] { DateTime.Now, DateTime.Now.AddDays(-1) };
                    foreach (var d in checkDates)
                    {
                        string dayDir = Path.Combine(_codexSessionsRoot, d.ToString("yyyy"), d.ToString("MM"), d.ToString("dd"));
                        if (!Directory.Exists(dayDir)) continue;
                        foreach (string fp in Directory.GetFiles(dayDir, "rollout-*.jsonl"))
                        {
                            _scannedCodexSet.Add(fp);
                            try { ProcessCodexRollout(fp, nowUtc); } catch { }
                        }
                    }

                    for (int i = 0; i < _extraCodexPaths.Count; i++)
                    {
                        try
                        {
                            string fp = _extraCodexPaths[i];
                            if (!_scannedCodexSet.Contains(fp) && File.Exists(fp)) ProcessCodexRollout(fp, nowUtc);
                        }
                        catch { }
                    }
                }
            }
            catch { }

            // Claude Code: inspect recently active ~/.claude/projects/<project>/*.jsonl transcripts
            try
            {
                if (Directory.Exists(_claudeProjectsRoot))
                {
                    foreach (string projDir in Directory.GetDirectories(_claudeProjectsRoot))
                    {
                        try
                        {
                            var di = new DirectoryInfo(projDir);
                            if ((nowUtc - di.LastWriteTimeUtc).TotalHours > 24.0) continue;
                            foreach (string fp in Directory.GetFiles(projDir, "*.jsonl"))
                            {
                                try { ProcessClaudeTranscript(fp, nowUtc); } catch { }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }

            // DeepSeekHarness (dsh): inspect recently active ~/.dsh session trajectories (.jsonl and .jsonl.zst!)
            try
            {
                if (Directory.Exists(_dshRoot))
                {
                    ScanDeepSeekDir(_dshRoot, nowUtc, 0);
                }
            }
            catch { }
        }

        private void ScanDeepSeekDir(string dir, DateTime nowUtc, int depth)
        {
            if (depth > 3) return;
            try
            {
                foreach (string fp in Directory.GetFiles(dir, "*.jsonl*"))
                {
                    if (fp.EndsWith(".jsonl", StringComparison.OrdinalIgnoreCase) ||
                        fp.EndsWith(".jsonl.zst", StringComparison.OrdinalIgnoreCase))
                    {
                        try { ProcessDeepSeekSession(fp, nowUtc); } catch { }
                    }
                }
                foreach (string sub in Directory.GetDirectories(dir))
                {
                    string name = Path.GetFileName(sub) ?? "";
                    if (name.Equals("node_modules", StringComparison.OrdinalIgnoreCase) || name.StartsWith(".git", StringComparison.OrdinalIgnoreCase)) continue;
                    var di = new DirectoryInfo(sub);
                    if (depth >= 1 && (nowUtc - di.LastWriteTimeUtc).TotalHours > 48.0) continue;
                    ScanDeepSeekDir(sub, nowUtc, depth + 1);
                }
            }
            catch { }
        }

        private void RefreshLockedOlderCodexRollouts()
        {
            _extraCodexPaths.Clear();
            try
            {
                if (!Directory.Exists(_codexLocksRoot) || !Directory.Exists(_codexSessionsRoot)) return;
                if (_lockUuidCache.Count > 64) _lockUuidCache.Clear();

                string[] lockFiles = Directory.GetFiles(_codexLocksRoot, "*.lock");
                for (int i = 0; i < lockFiles.Length; i++)
                {
                    string uuid = Path.GetFileNameWithoutExtension(lockFiles[i]);
                    if (string.IsNullOrEmpty(uuid) || uuid.StartsWith(".")) continue;

                    string cachedPath;
                    if (_lockUuidCache.TryGetValue(uuid, out cachedPath))
                    {
                        if (!string.IsNullOrEmpty(cachedPath) && !_extraCodexPaths.Contains(cachedPath))
                        {
                            _extraCodexPaths.Add(cachedPath);
                        }
                        continue;
                    }

                    try
                    {
                        string[] matches = Directory.GetFiles(_codexSessionsRoot, "rollout-*" + uuid + ".jsonl", SearchOption.AllDirectories);
                        string resolved = (matches.Length > 0) ? matches[0] : "";
                        _lockUuidCache[uuid] = resolved;
                        if (!string.IsNullOrEmpty(resolved) && !_extraCodexPaths.Contains(resolved))
                        {
                            _extraCodexPaths.Add(resolved);
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        private void DrainAgyDirtyFiles(DateTime nowUtc)
        {
            if (_dirtyAgyFiles.IsEmpty) return;
            var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string path;
            while (_dirtyAgyFiles.TryDequeue(out path)) unique.Add(path);

            foreach (string p in unique)
            {
                try
                {
                    if (!File.Exists(p)) continue;
                    ProcessAgyTranscript(p, nowUtc);
                }
                catch { }
            }
        }

        private void DrainCodexDirtyFiles(DateTime nowUtc)
        {
            if (_dirtyCodexFiles.IsEmpty) return;
            var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string path;
            while (_dirtyCodexFiles.TryDequeue(out path)) unique.Add(path);

            foreach (string p in unique)
            {
                try
                {
                    if (!File.Exists(p)) continue;
                    ProcessCodexRollout(p, nowUtc);
                }
                catch { }
            }
        }

        private void DrainClaudeDirtyFiles(DateTime nowUtc)
        {
            if (_dirtyClaudeFiles.IsEmpty) return;
            var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string path;
            while (_dirtyClaudeFiles.TryDequeue(out path)) unique.Add(path);

            foreach (string p in unique)
            {
                try
                {
                    if (!File.Exists(p)) continue;
                    ProcessClaudeTranscript(p, nowUtc);
                }
                catch { }
            }
        }

        private void ProcessClaudeTranscript(string path, DateTime nowUtc)
        {
            long trueLen;
            bool grewLive;
            string tail = ReadTailIfChanged(path, 65536, out trueLen, out grewLive);
            if (tail == null) return;

            string sessionId = Path.GetFileNameWithoutExtension(path);
            string[] lines = tail.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            bool matchedLine = false;

            for (int i = lines.Length - 1; i >= 0; i--)
            {
                string line = lines[i].Trim();
                if (!line.StartsWith("{")) continue;

                string evType = ExtractJsonStr(line, "type");
                if (string.IsNullOrEmpty(evType)) continue;
                if (evType == "summary" || evType == "file-history-snapshot" || evType == "queue-operation") continue;

                matchedLine = true;
                string tsStr = ExtractJsonStr(line, "timestamp");
                DateTime evTime;
                double ageSec;
                if (TryParseIsoUtc(tsStr, out evTime))
                {
                    ageSec = (nowUtc - evTime).TotalSeconds;
                }
                else
                {
                    ageSec = (nowUtc - File.GetLastWriteTimeUtc(path)).TotalSeconds;
                }

                if (ageSec > 130.0) return;

                bool hasToolUse = line.IndexOf("\"tool_use\"", StringComparison.Ordinal) >= 0;
                bool hasToolResult = line.IndexOf("\"tool_result\"", StringComparison.Ordinal) >= 0;
                bool hasThinking = line.IndexOf("\"thinking\"", StringComparison.Ordinal) >= 0;
                bool endTurn = line.IndexOf("\"end_turn\"", StringComparison.Ordinal) >= 0;

                PetActivity inferred;
                if (evType == "assistant" && endTurn && !hasToolUse)
                {
                    inferred = (ageSec < 5.0) ? PetActivity.Completed : PetActivity.Idle;
                }
                else if (hasToolUse || hasToolResult || evType == "progress")
                {
                    inferred = (ageSec < 110.0) ? PetActivity.Working : PetActivity.Idle;
                }
                else if (hasThinking || evType == "user")
                {
                    inferred = (ageSec < 110.0) ? PetActivity.Thinking : PetActivity.Idle;
                }
                else
                {
                    inferred = (ageSec < 95.0) ? PetActivity.Working : PetActivity.Idle;
                }

                lock (_lock) { _claudeProcessAlive = true; }
                ApplyLogInference(_claudeSessions, sessionId, inferred, "claude:" + evType, nowUtc);
                break;
            }

            if (!matchedLine && grewLive)
            {
                lock (_lock) { _claudeProcessAlive = true; }
                ApplyLogInference(_claudeSessions, sessionId, PetActivity.Working, "claude:large_output", nowUtc);
            }
        }

        private void DrainDeepSeekDirtyFiles(DateTime nowUtc)
        {
            if (_dirtyDeepSeekFiles.IsEmpty) return;
            var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string path;
            while (_dirtyDeepSeekFiles.TryDequeue(out path)) unique.Add(path);

            foreach (string p in unique)
            {
                try
                {
                    if (!File.Exists(p)) continue;
                    ProcessDeepSeekSession(p, nowUtc);
                }
                catch { }
            }
        }

        private void ProcessDeepSeekSession(string path, DateTime nowUtc)
        {
            long trueLen;
            bool grewLive;
            bool isZst = path.EndsWith(".zst", StringComparison.OrdinalIgnoreCase);

            // For .jsonl.zst (Zstd-compressed trajectories), track live kernel FileStream.Length growth with zero external deps!
            if (isZst)
            {
                if (!CheckLengthChanged(path, out trueLen, out grewLive)) return;
                if (grewLive)
                {
                    string sid = Path.GetFileNameWithoutExtension(path);
                    lock (_lock) { _deepseekProcessAlive = true; }
                    ApplyLogInference(_deepseekSessions, sid, PetActivity.Working, "dsh:zst_stream", nowUtc);
                }
                return;
            }

            string tail = ReadTailIfChanged(path, 65536, out trueLen, out grewLive);
            if (tail == null) return;

            string sessionId = Path.GetFileNameWithoutExtension(path);
            string[] lines = tail.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            bool matchedLine = false;

            for (int i = lines.Length - 1; i >= 0; i--)
            {
                string line = lines[i].Trim();
                if (!line.StartsWith("{")) continue;

                string evType = ExtractJsonStr(line, "type");
                if (string.IsNullOrEmpty(evType)) continue;
                matchedLine = true;

                string tsStr = ExtractJsonStr(line, "time");
                if (string.IsNullOrEmpty(tsStr)) tsStr = ExtractJsonStr(line, "timestamp");

                DateTime evTime;
                double ageSec;
                if (TryParseIsoUtc(tsStr, out evTime))
                {
                    ageSec = (nowUtc - evTime).TotalSeconds;
                }
                else
                {
                    ageSec = (nowUtc - File.GetLastWriteTimeUtc(path)).TotalSeconds;
                }
                if (ageSec > 130.0) return;

                string low = evType.ToLowerInvariant();
                PetActivity inferred;
                if (low.Contains("complete") || low.Contains("turn_end") || low.Contains("session_end") || low == "stop" || low == "idle")
                {
                    inferred = (ageSec < 5.0) ? PetActivity.Completed : PetActivity.Idle;
                }
                else if (low.Contains("tool") || low.Contains("exec") || low.Contains("call") || low.Contains("patch") || low.Contains("command"))
                {
                    inferred = (ageSec < 110.0) ? PetActivity.Working : PetActivity.Idle;
                }
                else if (low.Contains("think") || low.Contains("reason") || low.Contains("start") || low.Contains("prompt") || low.Contains("user"))
                {
                    inferred = (ageSec < 110.0) ? PetActivity.Thinking : PetActivity.Idle;
                }
                else
                {
                    inferred = (ageSec < 95.0) ? PetActivity.Working : PetActivity.Idle;
                }

                lock (_lock) { _deepseekProcessAlive = true; }
                ApplyLogInference(_deepseekSessions, sessionId, inferred, "dsh:" + evType, nowUtc);
                break;
            }

            if (!matchedLine && grewLive)
            {
                lock (_lock) { _deepseekProcessAlive = true; }
                ApplyLogInference(_deepseekSessions, sessionId, PetActivity.Working, "dsh:stream", nowUtc);
            }
        }

        private bool CheckLengthChanged(string path, out long trueLen, out bool grewLive)
        {
            trueLen = 0;
            grewLive = false;
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    trueLen = fs.Length;
                    if (trueLen == 0) return false;
                    long prevLen;
                    bool hadPrev = _fileLastLen.TryGetValue(path, out prevLen);
                    if (hadPrev && prevLen == trueLen) return false;
                    grewLive = hadPrev && trueLen > prevLen;
                    _fileLastLen[path] = trueLen;
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private void ProcessAgyTranscript(string path, DateTime nowUtc)
        {
            long trueLen;
            bool grewLive;
            string tail = ReadTailIfChanged(path, 32768, out trueLen, out grewLive);
            if (tail == null) return;

            string convId = ExtractAgyConversationId(path);
            string[] lines = tail.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            bool matchedLine = false;
            for (int i = lines.Length - 1; i >= 0; i--)
            {
                string line = lines[i].Trim();
                if (!line.StartsWith("{")) continue;

                string stepType = ExtractJsonStr(line, "type");
                if (string.IsNullOrEmpty(stepType)) continue;
                matchedLine = true;
                string status = ExtractJsonStr(line, "status");
                string createdAt = ExtractJsonStr(line, "created_at");

                DateTime evTime;
                double ageSec;
                if (TryParseIsoUtc(createdAt, out evTime))
                {
                    ageSec = (nowUtc - evTime).TotalSeconds;
                }
                else
                {
                    ageSec = (nowUtc - File.GetLastWriteTimeUtc(path)).TotalSeconds;
                }
                if (ageSec > 120.0) return;

                bool hasToolCalls = line.IndexOf("\"tool_calls\":[{", StringComparison.Ordinal) >= 0 ||
                                    line.IndexOf("\"tool_calls\": [{", StringComparison.Ordinal) >= 0;

                PetActivity inferred;
                if (stepType == "PLANNER_RESPONSE" && status == "DONE" && !hasToolCalls)
                {
                    inferred = (ageSec < 5.0) ? PetActivity.Completed : PetActivity.Idle;
                }
                else if (hasToolCalls || stepType == "GENERIC")
                {
                    inferred = (ageSec < 90.0) ? PetActivity.Working : PetActivity.Idle;
                }
                else
                {
                    inferred = (ageSec < 90.0) ? PetActivity.Thinking : PetActivity.Idle;
                }

                ApplyLogInference(_agySessions, convId, inferred, stepType, nowUtc);
                break;
            }

            if (!matchedLine && grewLive)
            {
                ApplyLogInference(_agySessions, convId, PetActivity.Working, "log:large_step", nowUtc);
            }
        }

        private void ProcessCodexRollout(string path, DateTime nowUtc)
        {
            long trueLen;
            bool grewLive;
            // Read true live kernel FileStream.Length and up to 64KB tail (immune to stale NTFS LastWriteTimeUtc!)
            string tail = ReadTailIfChanged(path, 65536, out trueLen, out grewLive);
            if (tail == null) return;

            string sessionId = Path.GetFileNameWithoutExtension(path);
            string[] lines = tail.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            bool matchedLine = false;

            // Walk backwards using fast zero-crash JSON field extractor (immune to duplicate-key/large-line PARSE_ERR!)
            for (int i = lines.Length - 1; i >= 0; i--)
            {
                string line = lines[i].Trim();
                if (!line.StartsWith("{")) continue;

                string evType = ExtractJsonStr(line, "type");
                if (string.IsNullOrEmpty(evType)) continue;

                string pType = ExtractPayloadType(line);

                // Ignore passive background metadata/compaction events so they never trigger false positives
                if (evType == "session_meta" || evType == "turn_context" || evType == "world_state" ||
                    pType == "compaction" || pType == "thread_settings_applied")
                {
                    continue;
                }

                matchedLine = true;

                // Use the REAL JSON event timestamp inside the line (never rely on stale NTFS LastWriteTimeUtc!)
                string tsStr = ExtractJsonStr(line, "timestamp");
                DateTime evTime;
                double ageSec;
                if (TryParseIsoUtc(tsStr, out evTime))
                {
                    ageSec = (nowUtc - evTime).TotalSeconds;
                }
                else
                {
                    ageSec = (nowUtc - File.GetLastWriteTimeUtc(path)).TotalSeconds;
                }

                if (ageSec > 130.0) return;

                PetActivity inferred;
                if (evType == "event_msg" && (pType == "task_complete" || pType == "turn_aborted"))
                {
                    inferred = (ageSec < 5.0) ? PetActivity.Completed : PetActivity.Idle;
                }
                else if (evType == "response_item" &&
                         (pType == "custom_tool_call" || pType == "function_call" ||
                          pType == "custom_tool_call_output" || pType == "function_call_output"))
                {
                    inferred = (ageSec < 110.0) ? PetActivity.Working : PetActivity.Idle;
                }
                else if ((evType == "event_msg" && pType == "task_started") ||
                         (evType == "response_item" && pType == "reasoning"))
                {
                    inferred = (ageSec < 110.0) ? PetActivity.Thinking : PetActivity.Idle;
                }
                else
                {
                    // Other active streaming events (item_completed, raw_response_completed, token_count, token_usage_record, message)
                    inferred = (ageSec < 95.0) ? PetActivity.Working : PetActivity.Idle;
                }

                ApplyLogInference(_codexSessions, sessionId, inferred, evType + ":" + pType, nowUtc);
                break;
            }

            // If Codex just appended a single >64KB JSON line (e.g. large tool output), live byte growth proves active work!
            if (!matchedLine && grewLive)
            {
                ApplyLogInference(_codexSessions, sessionId, PetActivity.Working, "log:large_output", nowUtc);
            }
        }

        private string ReadTailIfChanged(string path, int maxBytes, out long trueLen, out bool grewLive)
        {
            trueLen = 0;
            grewLive = false;
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    trueLen = fs.Length;
                    if (trueLen == 0) return null;

                    long prevLen;
                    bool hadPrev = _fileLastLen.TryGetValue(path, out prevLen);
                    if (hadPrev && prevLen == trueLen)
                    {
                        return null; // Unchanged — zero heap allocation!
                    }
                    grewLive = hadPrev && trueLen > prevLen;
                    _fileLastLen[path] = trueLen;

                    int cap = Math.Min(maxBytes, _tailBuf.Length);
                    long start = Math.Max(0, trueLen - cap);
                    fs.Seek(start, SeekOrigin.Begin);
                    int count = (int)(trueLen - start);
                    int read = fs.Read(_tailBuf, 0, count);
                    return Encoding.UTF8.GetString(_tailBuf, 0, read);
                }
            }
            catch
            {
                return null;
            }
        }

        private static string ExtractPayloadType(string json)
        {
            int pIdx = json.IndexOf("\"payload\"", StringComparison.Ordinal);
            if (pIdx < 0) return "";
            int brace = json.IndexOf('{', pIdx + 9);
            if (brace < 0 || brace - pIdx > 20) return "";
            int searchLen = Math.Min(260, json.Length - brace);
            return ExtractJsonStr(json.Substring(brace, searchLen), "type");
        }

        private static string ExtractJsonStr(string json, string key)
        {
            string needle = "\"" + key + "\"";
            int idx = json.IndexOf(needle, StringComparison.Ordinal);
            if (idx < 0) return "";
            int colon = json.IndexOf(':', idx + needle.Length);
            if (colon < 0) return "";
            int i = colon + 1;
            while (i < json.Length && (json[i] == ' ' || json[i] == '\t')) i++;
            if (i >= json.Length || json[i] != '"') return "";
            i++;
            int start = i;
            while (i < json.Length && json[i] != '"')
            {
                if (json[i] == '\\') i++;
                i++;
            }
            if (i > json.Length) i = json.Length;
            return json.Substring(start, Math.Max(0, i - start));
        }

        private static bool TryParseIsoUtc(string iso, out DateTime utc)
        {
            utc = DateTime.MinValue;
            if (string.IsNullOrEmpty(iso)) return false;
            DateTimeOffset dto;
            if (DateTimeOffset.TryParse(iso, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out dto))
            {
                utc = dto.UtcDateTime;
                return true;
            }
            return false;
        }

        private void ApplyLogInference(Dictionary<string, SessionRecord> map, string sid, PetActivity inferred, string label, DateTime nowUtc)
        {
            lock (_lock)
            {
                SessionRecord existing;
                if (map.TryGetValue(sid, out existing))
                {
                    // Give recent Hook events precedence for 5 seconds unless log signals clean completion
                    if (existing.Channel == "Hook" &&
                        (nowUtc - existing.LastUpdateUtc).TotalSeconds < 5.0 &&
                        inferred != PetActivity.Completed && inferred != PetActivity.Idle)
                    {
                        return;
                    }
                }
                else
                {
                    existing = new SessionRecord { Id = sid };
                    map[sid] = existing;
                }

                existing.Channel = "Log";
                existing.LastUpdateUtc = nowUtc;
                existing.LastEventLabel = label;
                existing.Activity = inferred;
                existing.CompletedUntilUtc = (inferred == PetActivity.Completed) ? (DateTime?)nowUtc.AddSeconds(3.5) : null;
            }
        }

        private void PruneSessions(DateTime nowUtc)
        {
            lock (_lock)
            {
                PruneDict(_agySessions, nowUtc);
                PruneDict(_codexSessions, nowUtc);
                PruneDict(_claudeSessions, nowUtc);
                PruneDict(_deepseekSessions, nowUtc);
            }
        }

        private static void PruneDict(Dictionary<string, SessionRecord> dict, DateTime nowUtc)
        {
            if (dict.Count == 0) return;
            List<string> toRemove = null;
            foreach (var kv in dict)
            {
                var rec = kv.Value;
                if (rec.CompletedUntilUtc.HasValue && nowUtc >= rec.CompletedUntilUtc.Value)
                {
                    rec.Activity = PetActivity.Idle;
                    rec.CompletedUntilUtc = null;
                    continue;
                }

                double age = (nowUtc - rec.LastUpdateUtc).TotalSeconds;
                if (rec.Activity == PetActivity.NeedsAttention)
                {
                    if (age > 180) rec.Activity = PetActivity.Idle;
                }
                else if (rec.Activity == PetActivity.Thinking || rec.Activity == PetActivity.Working)
                {
                    double limit = (rec.LastEventLabel == "dsh:zst_stream") ? 28.0 : 115.0;
                    if (age > limit) rec.Activity = PetActivity.Idle;
                }
                else if (rec.Activity == PetActivity.Idle && age > 300)
                {
                    if (toRemove == null) toRemove = new List<string>();
                    toRemove.Add(kv.Key);
                }
            }
            if (toRemove != null)
            {
                for (int i = 0; i < toRemove.Count; i++) dict.Remove(toRemove[i]);
            }
        }

        public void GetSnapshots(out AgentSnapshot agy, out AgentSnapshot codex)
        {
            AgentSnapshot claude, deepseek;
            GetAllSnapshots(out agy, out codex, out claude, out deepseek);
        }

        public void GetAllSnapshots(out AgentSnapshot agy, out AgentSnapshot codex, out AgentSnapshot claude, out AgentSnapshot deepseek)
        {
            if (DemoMode != DemoOverrideMode.Live)
            {
                BuildDemoSnapshots(out agy, out codex, out claude, out deepseek);
                return;
            }

            lock (_lock)
            {
                agy = Summarize(AgentKind.Antigravity, _agyProcessAlive, _agySessions);
                codex = Summarize(AgentKind.Codex, _codexProcessAlive, _codexSessions);
                claude = Summarize(AgentKind.Claude, _claudeProcessAlive, _claudeSessions);
                deepseek = Summarize(AgentKind.DeepSeek, _deepseekProcessAlive, _deepseekSessions);
            }
        }

        private void BuildDemoSnapshots(out AgentSnapshot agy, out AgentSnapshot codex, out AgentSnapshot claude, out AgentSnapshot deepseek)
        {
            DateTime now = DateTime.UtcNow;
            agy = new AgentSnapshot { Kind = AgentKind.Antigravity, ProcessRunning = true, Channel = "Demo", LastUpdateUtc = now };
            codex = new AgentSnapshot { Kind = AgentKind.Codex, ProcessRunning = true, Channel = "Demo", LastUpdateUtc = now };
            claude = new AgentSnapshot { Kind = AgentKind.Claude, ProcessRunning = true, Channel = "Demo", LastUpdateUtc = now };
            deepseek = new AgentSnapshot { Kind = AgentKind.DeepSeek, ProcessRunning = true, Channel = "Demo", LastUpdateUtc = now };

            switch (DemoMode)
            {
                case DemoOverrideMode.BothWorking:
                    agy.Activity = PetActivity.Working; agy.ActiveSessions = 1; agy.CurrentTool = "edit_file";
                    codex.Activity = PetActivity.Working; codex.ActiveSessions = 1; codex.CurrentTool = "apply_patch";
                    claude.Activity = PetActivity.Working; claude.ActiveSessions = 1; claude.CurrentTool = "Bash";
                    deepseek.Activity = PetActivity.Working; deepseek.ActiveSessions = 1; deepseek.CurrentTool = "dsh_tool";
                    break;
                case DemoOverrideMode.AllFourWorking:
                    agy.Activity = PetActivity.Working; agy.ActiveSessions = 1; agy.CurrentTool = "edit_file";
                    codex.Activity = PetActivity.Working; codex.ActiveSessions = 1; codex.CurrentTool = "apply_patch";
                    claude.Activity = PetActivity.Working; claude.ActiveSessions = 1; claude.CurrentTool = "Bash";
                    deepseek.Activity = PetActivity.Working; deepseek.ActiveSessions = 1; deepseek.CurrentTool = "dsh_exec";
                    break;
                case DemoOverrideMode.AgyWorking:
                    agy.Activity = PetActivity.Working; agy.ActiveSessions = 1; agy.CurrentTool = "run_command";
                    codex.Activity = PetActivity.Idle;
                    claude.Activity = PetActivity.Idle;
                    deepseek.Activity = PetActivity.Idle;
                    break;
                case DemoOverrideMode.CodexWorking:
                    agy.Activity = PetActivity.Idle;
                    codex.Activity = PetActivity.Working; codex.ActiveSessions = 1; codex.CurrentTool = "shell";
                    claude.Activity = PetActivity.Idle;
                    deepseek.Activity = PetActivity.Idle;
                    break;
                case DemoOverrideMode.ClaudeWorking:
                    agy.Activity = PetActivity.Idle;
                    codex.Activity = PetActivity.Working; codex.ActiveSessions = 1; codex.CurrentTool = "apply_patch";
                    claude.Activity = PetActivity.Working; claude.ActiveSessions = 1; claude.CurrentTool = "Edit";
                    deepseek.Activity = PetActivity.Idle;
                    break;
                case DemoOverrideMode.DeepSeekWorking:
                    agy.Activity = PetActivity.Working; agy.ActiveSessions = 1; agy.CurrentTool = "edit_file";
                    codex.Activity = PetActivity.Idle;
                    claude.Activity = PetActivity.Idle;
                    deepseek.Activity = PetActivity.Working; deepseek.ActiveSessions = 1; deepseek.CurrentTool = "dsh_exec";
                    break;
                case DemoOverrideMode.CodexNeedsAttention:
                    agy.Activity = PetActivity.Thinking; agy.ActiveSessions = 1;
                    codex.Activity = PetActivity.NeedsAttention; codex.ActiveSessions = 1; codex.CurrentTool = "PermissionRequest";
                    claude.Activity = PetActivity.Thinking; claude.ActiveSessions = 1;
                    deepseek.Activity = PetActivity.Thinking; deepseek.ActiveSessions = 1;
                    break;
                case DemoOverrideMode.BothCompleted:
                    agy.Activity = PetActivity.Completed;
                    codex.Activity = PetActivity.Completed;
                    claude.Activity = PetActivity.Completed;
                    deepseek.Activity = PetActivity.Completed;
                    break;
                case DemoOverrideMode.BothSleeping:
                    agy.Activity = PetActivity.Offline; agy.ProcessRunning = false;
                    codex.Activity = PetActivity.Offline; codex.ProcessRunning = false;
                    claude.Activity = PetActivity.Offline; claude.ProcessRunning = false;
                    deepseek.Activity = PetActivity.Offline; deepseek.ProcessRunning = false;
                    break;
            }
        }

        private static AgentSnapshot Summarize(AgentKind kind, bool procAlive, Dictionary<string, SessionRecord> sessions)
        {
            var snap = new AgentSnapshot
            {
                Kind = kind,
                ProcessRunning = procAlive,
                Activity = procAlive ? PetActivity.Idle : PetActivity.Offline,
                ActiveSessions = 0,
                CurrentTool = "",
                LastEventLabel = "",
                Channel = procAlive ? "Process" : "Offline",
                LastUpdateUtc = DateTime.MinValue
            };

            // Priority: NeedsAttention > Working > Thinking > Completed > Idle
            int bestRank = 0;
            foreach (var rec in sessions.Values)
            {
                int rank = ActivityRank(rec.Activity);
                if (rec.Activity == PetActivity.Thinking || rec.Activity == PetActivity.Working || rec.Activity == PetActivity.NeedsAttention)
                {
                    snap.ActiveSessions++;
                }
                if (rank > bestRank || (rank == bestRank && rec.LastUpdateUtc > snap.LastUpdateUtc))
                {
                    bestRank = rank;
                    snap.Activity = rec.Activity;
                    snap.CurrentTool = rec.ToolName ?? "";
                    snap.LastEventLabel = rec.LastEventLabel ?? "";
                    snap.Channel = rec.Channel ?? snap.Channel;
                    snap.LastUpdateUtc = rec.LastUpdateUtc;
                }
            }

            if (bestRank == 0)
            {
                snap.Activity = procAlive ? PetActivity.Idle : PetActivity.Offline;
            }

            return snap;
        }

        private static int ActivityRank(PetActivity a)
        {
            switch (a)
            {
                case PetActivity.NeedsAttention: return 5;
                case PetActivity.Working: return 4;
                case PetActivity.Thinking: return 3;
                case PetActivity.Completed: return 2;
                case PetActivity.Idle: return 1;
                default: return 0;
            }
        }

        private static SessionRecord GetOrCreate(Dictionary<string, SessionRecord> dict, string sid)
        {
            SessionRecord r;
            if (!dict.TryGetValue(sid, out r))
            {
                r = new SessionRecord { Id = sid, Activity = PetActivity.Idle };
                dict[sid] = r;
            }
            return r;
        }

        private static bool Eq(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        private static string ExtractAgyConversationId(string transcriptPath)
        {
            try
            {
                // ...brain\<convId>\.system_generated\logs\transcript.jsonl
                var logsDir = Path.GetDirectoryName(transcriptPath);
                var sysDir = Path.GetDirectoryName(logsDir);
                var convDir = Path.GetDirectoryName(sysDir);
                return Path.GetFileName(convDir) ?? "default";
            }
            catch
            {
                return "default";
            }
        }

        public void Dispose()
        {
            _running = false;
            try { if (_agyWatcher != null) _agyWatcher.Dispose(); } catch { }
            try { if (_codexWatcher != null) _codexWatcher.Dispose(); } catch { }
            try { if (_claudeWatcher != null) _claudeWatcher.Dispose(); } catch { }
            try { if (_deepseekWatcher != null) _deepseekWatcher.Dispose(); } catch { }
            try { if (_udp != null) _udp.Close(); } catch { }
        }
    }
}
