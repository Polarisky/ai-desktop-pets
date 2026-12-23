using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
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
        BothSleeping = 6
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

        private readonly ConcurrentQueue<string> _dirtyAgyFiles = new ConcurrentQueue<string>();
        private readonly ConcurrentQueue<string> _dirtyCodexFiles = new ConcurrentQueue<string>();
        private readonly Dictionary<string, long> _fileLastLen = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

        private UdpClient _udp;
        private Thread _udpThread;
        private Thread _pollThread;
        private FileSystemWatcher _agyWatcher;
        private FileSystemWatcher _codexWatcher;
        private volatile bool _running;

        private bool _agyProcessAlive;
        private bool _codexProcessAlive;
        private DateTime _lastProcessCheckUtc = DateTime.MinValue;
        private DateTime _lastInitialScanUtc = DateTime.MinValue;

        public DemoOverrideMode DemoMode { get; set; }
        public int HookPacketsReceived { get; private set; }
        public bool UdpBoundSuccessfully { get; private set; }

        private readonly string _agyBrainRoot;
        private readonly string _codexSessionsRoot;

        public StateMonitor(int udpPort)
        {
            _udpPort = udpPort;
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            _agyBrainRoot = Path.Combine(home, ".gemini", "antigravity", "brain");
            _codexSessionsRoot = Path.Combine(home, ".codex", "sessions");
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
            }
        }

        private readonly JavaScriptSerializer _pollSerializer = new JavaScriptSerializer();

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

                    // 2. Periodic lightweight tail check & lazy watcher attachment (supports fresh installs!)
                    if ((now - _lastInitialScanUtc).TotalSeconds >= 6.0)
                    {
                        _lastInitialScanUtc = now;
                        if (_agyWatcher == null || _codexWatcher == null) StartFileWatchers();
                        if (_fileLastLen.Count > 256) _fileLastLen.Clear();
                        ScanRecentActiveLogs(now);
                    }

                    // 3. Drain FileSystemWatcher dirty queues
                    DrainAgyDirtyFiles(now);
                    DrainCodexDirtyFiles(now);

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
                            if (agy && codex) break;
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
            }
        }

        private void ScanRecentActiveLogs(DateTime nowUtc)
        {
            // Antigravity: inspect only brain dirs modified in the last 90 seconds
            try
            {
                if (Directory.Exists(_agyBrainRoot))
                {
                    foreach (string dir in Directory.GetDirectories(_agyBrainRoot))
                    {
                        try
                        {
                            string tp = Path.Combine(dir, ".system_generated", "logs", "transcript.jsonl");
                            if (File.Exists(tp))
                            {
                                var fi = new FileInfo(tp);
                                if ((nowUtc - fi.LastWriteTimeUtc).TotalSeconds <= 90)
                                {
                                    ProcessAgyTranscript(tp, fi, nowUtc);
                                }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }

            // Codex: inspect rollout files in today's & yesterday's folder (plus any recently active dir)
            try
            {
                if (Directory.Exists(_codexSessionsRoot))
                {
                    var checkDates = new[] { DateTime.Now, DateTime.Now.AddDays(-1) };
                    foreach (var d in checkDates)
                    {
                        string dayDir = Path.Combine(_codexSessionsRoot, d.ToString("yyyy"), d.ToString("MM"), d.ToString("dd"));
                        if (!Directory.Exists(dayDir)) continue;
                        foreach (string fp in Directory.GetFiles(dayDir, "rollout-*.jsonl"))
                        {
                            try
                            {
                                var fi = new FileInfo(fp);
                                if ((nowUtc - fi.LastWriteTimeUtc).TotalSeconds <= 90)
                                {
                                    ProcessCodexRollout(fp, fi, nowUtc);
                                }
                            }
                            catch { }
                        }
                    }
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
                    var fi = new FileInfo(p);
                    ProcessAgyTranscript(p, fi, nowUtc);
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
                    var fi = new FileInfo(p);
                    ProcessCodexRollout(p, fi, nowUtc);
                }
                catch { }
            }
        }

        private void ProcessAgyTranscript(string path, FileInfo fi, DateTime nowUtc)
        {
            long prevLen;
            if (_fileLastLen.TryGetValue(path, out prevLen) && prevLen == fi.Length)
            {
                return; // Unchanged
            }
            _fileLastLen[path] = fi.Length;

            // Extract conversationId from ...brain\<convId>\.system_generated\logs\transcript.jsonl
            string convId = ExtractAgyConversationId(path);
            double ageSec = (nowUtc - fi.LastWriteTimeUtc).TotalSeconds;
            if (ageSec > 75) return;

            string tail = ReadTailText(path, 12288);
            if (string.IsNullOrEmpty(tail)) return;

            string[] lines = tail.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = lines.Length - 1; i >= 0; i--)
            {
                string line = lines[i].Trim();
                if (!line.StartsWith("{")) continue;
                try
                {
                    var obj = _pollSerializer.DeserializeObject(line) as Dictionary<string, object>;
                    if (obj == null) continue;

                    string stepType = GetStr(obj, "type");
                    string status = GetStr(obj, "status");
                    object tcObj;
                    bool hasToolCalls = obj.TryGetValue("tool_calls", out tcObj) && tcObj is object[] && ((object[])tcObj).Length > 0;

                    PetActivity inferred;
                    if (stepType == "PLANNER_RESPONSE" && status == "DONE" && !hasToolCalls)
                    {
                        inferred = (ageSec < 4.0) ? PetActivity.Completed : PetActivity.Idle;
                    }
                    else if (hasToolCalls || stepType == "GENERIC")
                    {
                        inferred = (ageSec < 30.0) ? PetActivity.Working : PetActivity.Idle;
                    }
                    else
                    {
                        inferred = (ageSec < 30.0) ? PetActivity.Thinking : PetActivity.Idle;
                    }

                    ApplyLogInference(_agySessions, convId, inferred, stepType, nowUtc);
                    break;
                }
                catch { }
            }
        }

        private void ProcessCodexRollout(string path, FileInfo fi, DateTime nowUtc)
        {
            long prevLen;
            if (_fileLastLen.TryGetValue(path, out prevLen) && prevLen == fi.Length)
            {
                return;
            }
            _fileLastLen[path] = fi.Length;

            double ageSec = (nowUtc - fi.LastWriteTimeUtc).TotalSeconds;
            if (ageSec > 75) return;

            string sessionId = Path.GetFileNameWithoutExtension(path);
            string tail = ReadTailText(path, 16384);
            if (string.IsNullOrEmpty(tail)) return;

            string[] lines = tail.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            // Walk backwards to find the last meaningful turn event (skipping passive metadata/compaction)
            for (int i = lines.Length - 1; i >= 0; i--)
            {
                string line = lines[i].Trim();
                if (!line.StartsWith("{")) continue;
                try
                {
                    var obj = _pollSerializer.DeserializeObject(line) as Dictionary<string, object>;
                    if (obj == null) continue;

                    string evType = GetStr(obj, "type");
                    string pType = "";
                    object payloadObj;
                    if (obj.TryGetValue("payload", out payloadObj) && payloadObj is Dictionary<string, object>)
                    {
                        pType = GetStr((Dictionary<string, object>)payloadObj, "type");
                    }

                    // Ignore background metadata/compaction events so they never cause false positives
                    if (evType == "session_meta" || evType == "turn_context" || evType == "world_state" ||
                        pType == "compaction" || pType == "thread_settings_applied")
                    {
                        continue;
                    }

                    PetActivity inferred;
                    if (evType == "event_msg" && (pType == "task_complete" || pType == "turn_aborted"))
                    {
                        inferred = (ageSec < 4.0) ? PetActivity.Completed : PetActivity.Idle;
                    }
                    else if (evType == "response_item" &&
                             (pType == "custom_tool_call" || pType == "function_call" ||
                              pType == "custom_tool_call_output" || pType == "function_call_output"))
                    {
                        inferred = (ageSec < 35.0) ? PetActivity.Working : PetActivity.Idle;
                    }
                    else if ((evType == "event_msg" && pType == "task_started") ||
                             (evType == "response_item" && pType == "reasoning"))
                    {
                        inferred = (ageSec < 35.0) ? PetActivity.Thinking : PetActivity.Idle;
                    }
                    else
                    {
                        // Other active stream events (item_completed, raw_response_completed, token_count, message)
                        inferred = (ageSec < 22.0) ? PetActivity.Working : PetActivity.Idle;
                    }

                    ApplyLogInference(_codexSessions, sessionId, inferred, evType + ":" + pType, nowUtc);
                    break;
                }
                catch { }
            }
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
                    double timeout = (rec.Channel == "Hook") ? 95.0 : 28.0;
                    if (age > timeout) rec.Activity = PetActivity.Idle;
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
            if (DemoMode != DemoOverrideMode.Live)
            {
                BuildDemoSnapshots(out agy, out codex);
                return;
            }

            lock (_lock)
            {
                agy = Summarize(AgentKind.Antigravity, _agyProcessAlive, _agySessions);
                codex = Summarize(AgentKind.Codex, _codexProcessAlive, _codexSessions);
            }
        }

        private void BuildDemoSnapshots(out AgentSnapshot agy, out AgentSnapshot codex)
        {
            DateTime now = DateTime.UtcNow;
            agy = new AgentSnapshot { Kind = AgentKind.Antigravity, ProcessRunning = true, Channel = "Demo", LastUpdateUtc = now };
            codex = new AgentSnapshot { Kind = AgentKind.Codex, ProcessRunning = true, Channel = "Demo", LastUpdateUtc = now };

            switch (DemoMode)
            {
                case DemoOverrideMode.BothWorking:
                    agy.Activity = PetActivity.Working; agy.ActiveSessions = 1; agy.CurrentTool = "edit_file";
                    codex.Activity = PetActivity.Working; codex.ActiveSessions = 1; codex.CurrentTool = "apply_patch";
                    break;
                case DemoOverrideMode.AgyWorking:
                    agy.Activity = PetActivity.Working; agy.ActiveSessions = 1; agy.CurrentTool = "run_command";
                    codex.Activity = PetActivity.Idle;
                    break;
                case DemoOverrideMode.CodexWorking:
                    agy.Activity = PetActivity.Idle;
                    codex.Activity = PetActivity.Working; codex.ActiveSessions = 1; codex.CurrentTool = "shell";
                    break;
                case DemoOverrideMode.CodexNeedsAttention:
                    agy.Activity = PetActivity.Thinking; agy.ActiveSessions = 1;
                    codex.Activity = PetActivity.NeedsAttention; codex.ActiveSessions = 1; codex.CurrentTool = "PermissionRequest";
                    break;
                case DemoOverrideMode.BothCompleted:
                    agy.Activity = PetActivity.Completed;
                    codex.Activity = PetActivity.Completed;
                    break;
                case DemoOverrideMode.BothSleeping:
                    agy.Activity = PetActivity.Offline; agy.ProcessRunning = false;
                    codex.Activity = PetActivity.Offline; codex.ProcessRunning = false;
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

        private static string GetStr(Dictionary<string, object> d, string k)
        {
            object v;
            return (d.TryGetValue(k, out v) && v != null) ? v.ToString() : "";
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

        private static string ReadTailText(string path, int maxBytes)
        {
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (fs.Length == 0) return "";
                    long start = Math.Max(0, fs.Length - maxBytes);
                    fs.Seek(start, SeekOrigin.Begin);
                    int count = (int)(fs.Length - start);
                    byte[] buf = new byte[count];
                    int read = fs.Read(buf, 0, count);
                    return Encoding.UTF8.GetString(buf, 0, read);
                }
            }
            catch
            {
                return "";
            }
        }

        public void Dispose()
        {
            _running = false;
            try { if (_agyWatcher != null) _agyWatcher.Dispose(); } catch { }
            try { if (_codexWatcher != null) _codexWatcher.Dispose(); } catch { }
            try { if (_udp != null) _udp.Close(); } catch { }
        }
    }
}
