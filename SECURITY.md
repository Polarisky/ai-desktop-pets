# Security & Privacy Policy

## Privacy Policy

This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

Specifically, **AI Desktop Pets** is designed to be **local, offline-by-default, and privacy-first**:

- **Zero Telemetry & Zero Background Network Requests**: The application never sends analytics, telemetry, or automatic background update pings.
  - The only local socket opened by default is a loopback-only UDP listener bound strictly to `127.0.0.1:47831` for receiving local lifecycle hook notifications from `pet-hook.exe`.
  - The optional **Check for Updates** action is **strictly manual**: it queries `https://api.github.com/repos/Polarisky/ai-desktop-pets/releases/latest` only when explicitly clicked by the user.
- **No Chat, Window Title, or Screen Inspection**:
  - Passive log watchers for Antigravity, Codex, Claude Code, and DeepSeekHarness inspect only high-level event/step metadata (e.g., `PreToolUse`, `task_started`, `task_complete`, `tool_use`, `turn_end`, or file length growth) to drive idle/thinking/working animations. Prompt contents and code are never stored or transmitted.
  - Optional QQ / WeChat companion dwell visits inspect **only** the foreground window's executable process name (`QQ`, `TIM`, `Weixin`, `WeChat`). Window titles, chat contents, and screen pixels are never read or stored.
  - Music controls use Windows' official `GlobalSystemMediaTransportControls` (SMTC) API solely to display the current track title locally and invoke standard play/pause/previous/next transport actions.
- **Zero External Binary Dependencies**: Built 100% from readable C# source files in `src/` using Windows' built-in `.NET Framework 4.x` compiler (`csc.exe`).
- **Clean Uninstallation**: Portable directory with zero hidden services; optional AI hooks and Windows startup registry entry can be cleanly removed via `uninstall-hooks.ps1` and the in-app Preferences toggle.

## Code signing policy

Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

- **Committers and reviewers**: [@Polarisky](https://github.com/Polarisky)
- **Approvers**: [@Polarisky](https://github.com/Polarisky)
- **Trusted Build System**: Official releases are built transparently from source on GitHub-hosted runners via GitHub Actions (`.github/workflows/release.yml`), and every signing request requires manual approval.
- **Privacy guarantee**: This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.
- Users may also inspect or compile binaries directly from source at any time using `.\build.ps1`.

## Reporting a Vulnerability

If you discover a security or privacy issue, please open a private security advisory under the repository's **Security** tab (or open a GitHub issue for non-sensitive reports).
