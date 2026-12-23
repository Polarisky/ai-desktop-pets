# Changelog

All notable changes to **AI Desktop Pets** are documented in this file.

## [v2.3.0] - 2026-12-23

### Added
- **Claude Code Support + 3rd Playable Mascot (`🦀 Claude Orange Crab`)**:
  - Passive JSONL transcript watcher (`~/.claude/projects/**/*.jsonl`, NTFS live-length aware, zero steady-state allocations) + process detection (`claude.exe`);
  - Optional official Claude Code Hooks installation & clean uninstall in `install-hooks.ps1` / `uninstall-hooks.ps1` (`~/.claude/settings.json` with automatic backup);
  - Custom pixel art for Claude Crab with animated snapping pincers, scuttling legs, terracotta knight gear, wardrobe accessory support, and double-click `🦀 Snip!` trick.
- **Flexible Pet Duo Casting (`Auto Smart` / `Cat + Dragon` / `Crab + Dragon` / `Cat + Crab`)**.
- **Open Generic Hook / UDP Protocol (`docs/HOOK_PROTOCOL.md`)**: Connect Cursor, Gemini CLI, OpenCode, or custom scripts via `pet-hook.exe generic <Event> [Tool]` or raw UDP JSON on `127.0.0.1:47831`.
- **Full Bilingual UI (`zh-CN` / `en-US`)** with automatic Windows locale detection, live switcher, and English `README_EN.md`.
- **On-Demand Preferences Window (`SettingsWindow.cs`)**: Clean Obsidian settings panel with 0 MB overhead when closed.
- **Crash Resilience, One-Click Diagnostics & Manual Update Checker**:
  - Global unhandled-exception crash guard writing `%LocalAppData%\AiDesktopPets\crash.log` with friendly dialog;
  - Privacy-safe **Copy Diagnostics** button in Stats & Diagnostics window for effortless GitHub Issue reports;
  - Strictly **manual** GitHub Release update check (never connects in background).
- **Optional Mini Pixel Pomodoro Countdown Badge** integrated with the gentle health/stretch timer.
- **Built-in Animated GIF Exporter (`--render-gifs`)** + looping README showcase GIFs, `CONTRIBUTING.md`, and GitHub Issue templates.

## [v2.2.1] - 2026-12-23

### Fixed
- **Codex Desktop Live-Work Detection on Windows**: Fixed Codex staying Idle while working by reading true kernel `FileStream.Length` + JSON event `"timestamp"` instead of Windows NTFS open-handle cached `LastWriteTimeUtc`.
- Replaced heavy `JavaScriptSerializer` log tail parsing with a zero-crash lightweight JSON field extractor + reusable 64 KB buffer (zero steady-state heap allocations) and `>64 KB` large-output detection.
- Added `~/.codex/thread-writer-locks/*.lock` UUID-cached resolution to detect resumed older Codex threads, lowered active log poll cadence to `1.2s`, extended reasoning watchdog to `115s`, and added `--check-state` CLI self-test.

## [v2.2.0] - 2026-12-23

### Added
- Initial open-source release with **Antigravity Purple Cat** & **Codex White Dragon**, 6-scene Co-Op Synergy Theatre, Solo Co-Pilot mode, native SMTC music controls (NetEase Cloud Music, Soda Music, QQ Music) with collapsible music-note cube & beat dancing, Wardrobe accessories, interactive snack feeding, Sakura Macaron aura theme, QQ/WeChat privacy-safe foreground dwell visits, fullscreen 0% CPU auto-hide, health reminders, and Daily Stats window.
