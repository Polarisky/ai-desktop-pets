# Security & Privacy Policy

## Privacy Guarantees

AI Desktop Pets is designed to be **100% local, offline, and privacy-first**:

- **Zero Telemetry & Zero Outbound Network**: The application never contacts any external server. The only network socket used is a loopback-only UDP listener bound strictly to `127.0.0.1:47831` for receiving local lifecycle hook pings from `pet-hook.exe`.
- **No Chat or Content Inspection**:
  - Antigravity & Codex log fallback watchers inspect only high-level event/step types (e.g. `PreToolUse`, `task_started`, `task_complete`) to determine idle vs. working animations.
  - Optional QQ / WeChat guest companion triggers inspect **only** the foreground window's executable process name (`QQ`, `TIM`, `Weixin`, `WeChat`). Window titles, chat contents, and screen pixels are never read or stored.
  - Music integration uses Windows' official `GlobalSystemMediaTransportControls` (SMTC) API strictly to display the current track title and invoke standard play/pause/skip transport actions.
- **Zero External Binary Dependencies**: Built 100% from readable C# source files in `src/` using Windows' built-in `.NET Framework 4.x` compiler (`csc.exe`).

## Code Signing Policy

- Official Releases are built transparently from source via GitHub Actions (`.github/workflows/release.yml`).
- Free code signing for open-source releases is planned via [SignPath.io](https://signpath.io/) with certificates issued by the SignPath Foundation (once approved).
- Users may also verify or compile binaries directly from source at any time using `.\build.ps1`.

## Reporting a Vulnerability

If you discover a security or privacy issue, please open a private security advisory on GitHub Security tab (or open an issue if non-sensitive).
