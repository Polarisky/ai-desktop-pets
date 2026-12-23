# Open Local Hook / UDP Protocol

Any AI coding assistant, IDE plugin, CLI agent (**Cursor**, **Gemini CLI**, **OpenCode**, **Aider**, **Windsurf**, etc.), or custom build script can animate **AI Desktop Pets** using either `pet-hook.exe` or a single local UDP JSON packet.

- **Endpoint**: `127.0.0.1:47831` (UDP, loopback only; override port via `settings.json` / `AI_PET_UDP_PORT`)
- **Latency**: Instant (`< 5 ms`), 100% offline, fail-open (never blocks your workflow if the pet app isn't running).

---

## Method 1: One-Line CLI (`pet-hook.exe`)

```powershell
# Syntax:
pet-hook.exe <source> <eventName> [toolName] [sessionId]

# Examples:
.\bin\pet-hook.exe generic Thinking
.\bin\pet-hook.exe generic Working "run_tests"
.\bin\pet-hook.exe generic NeedsAttention "ApproveDeploy"
.\bin\pet-hook.exe generic Completed
```

- Supported `source` values:
  - `antigravity` → drives **🐱 Antigravity Purple Cat**
  - `codex` → drives **🐉 Codex White Dragon**
  - `claude` → drives **🦀 Claude Orange Crab**
  - `deepseek` / `dsh` → drives **🐋 DeepSeek Blue Whale**
  - `generic` / `custom` → drives **🦀 Claude Orange Crab** by default (or route to `antigravity` / `codex` / `deepseek` via the JSON `detail` field)

---

## Method 2: Direct UDP JSON Packet

Send a UTF-8 JSON datagram to `127.0.0.1:47831`:

```json
{
  "source": "generic",
  "eventName": "Working",
  "sessionId": "my-agent-1",
  "toolName": "edit_file",
  "detail": "claude",
  "hasError": false,
  "timestampMs": 1766480000000
}
```

### Supported `eventName` Values

| `eventName` | Pet State | Visual Behavior |
| --- | --- | --- |
| `SessionStart` / `Idle` | `Idle` | Awake, gentle wandering or resting |
| `UserPromptSubmit` / `Thinking` / `PreInvocation` | `Thinking` | Animated thinking dots overhead |
| `PreToolUse` / `PostToolUse` / `SubagentStart` / `Working` | `Working` | Active coding / triggers 6-scene Co-Op Theatre |
| `PermissionRequest` / `NeedsAttention` | `NeedsAttention` | Red `!` badge + attention hopping |
| `Stop` / `Completed` / `SessionEnd` | `Completed` | 3.5s victory jump & star burst, then returns to `Idle` |

### Quick PowerShell Test

```powershell
$udp = New-Object System.Net.Sockets.UdpClient
$msg = [System.Text.Encoding]::UTF8.GetBytes('{"source":"generic","eventName":"Working","sessionId":"demo","toolName":"custom_script"}')
$udp.Send($msg, $msg.Length, "127.0.0.1", 47831) | Out-Null
$udp.Close()
```
