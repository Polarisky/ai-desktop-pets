# Changelog

All notable changes to **AI Desktop Pets** are documented in this file.

## [v2.5.0] - 2026-12-25

### Changed
- **Strict 1-to-N Dynamic Pet Roster (`1 AI → 1 Pet`, `N AIs → N Pets`)**:
  - In the default `Auto Dynamic` mode, running only **1** AI tool (e.g., only Codex or only Antigravity) now displays **strictly 1 matching pixel pet** on a compact solo stage (`64×scale`, `256px` at `4x` — still cleanly fitting the expanded music bar); launching 2, 3, or 4 AIs dynamically expands the stage to show all 2–4 active pets together;
  - When 0 AIs are currently running, falls back smartly to the AI agent(s) installed on the PC (e.g., a Codex-only machine sees only 1 sleeping White Dragon even before launching Codex);
  - Centered solo working pose (pet + mini laptop balanced horizontally) and symmetrical 1-pet + QQ/WeChat guest staging;
  - Added automatic one-time settings migration (`SettingsVersion = 2`) so users upgrading from `v2.2`–`v2.4` smoothly switch to strict 1-pet mode by default, while keeping **Solo Co-Pilot Mode** available as an opt-in checkbox in Preferences (`⚙️ 偏好设置`).
- **New Solo Preview Demo**: Added `🐉 单宠预览：仅 Codex 白龙工作` to the right-click Preview submenu.

## [v2.4.0] - 2026-12-23

### Added
- **DeepSeekHarness (`dsh`) Support + 4th Playable Mascot (`🐋 DeepSeek Blue Whale`)**:
  - Original sapphire-blue blocky pixel whale with pale-ice belly, swishing forked tail fluke, animated sparkling water spout 💦, ocean-cyan knight gear, full wardrobe accessory support, and double-click `🐋 Splash!` fountain trick;
  - Passive watcher for `%DSH_HOME%` / `~/.dsh` supporting BOTH uncompressed `.jsonl` trajectories AND Zstandard `.jsonl.zst` live stream byte-growth detection (zero external Zstd DLLs, zero idle heap allocations), plus `dsh.exe` / `deepseek*` process detection and `~/.dsh/hooks.json` setup in `install-hooks.ps1` / `uninstall-hooks.ps1`.
- **Dynamic 1–4 Simultaneous Multi-Pet Stage ("随用随现 / Auto Dynamic Roster")**:
  - Whichever of the 4 AI tools (**Antigravity, Codex, Claude Code, DeepSeekHarness**) are running automatically appear on stage together (up to **all 4 pets simultaneously**!), with pre-allocated 4-pet pool (zero GC pressure), smooth anchor-preserving stage auto-widening, and pop-in arrival hops;
  - All 6 Synergy Theatre scenes now scale cleanly to 2, 3, OR 4 pets — including **4-Knight Bug Battle Squads**, **4-Builder Rocket Workshop**, and **4-Tier Pixel Pet Stacking Towers** with Rainbow Aurora Cape on top!
  - Added **🌟 All 4 Together (`四宠同台`)** roster preset and dedicated 4-pet preview demos.
- **Streamlined Context Menu & 4-Tab Obsidian Preferences Control Center**:
  - Trimmed the right-click menu from 22+ rows down to an airy 8-item quick menu (Status, Feed Snacks, Music, Preview, Position, Preferences, Stats, Click-Through, Exit);
  - Upgraded `SettingsWindow` into a zero-scroll 4-tab Obsidian panel (`Pets & Style` / `Theatre & Visits` / `Music & Focus` / `System & Hooks`) with 0 MB overhead when closed.
- **Extensible `AgentRegistry.cs` Architecture**:
  - Centralized agent metadata descriptor table making it trivial for community contributors to add future agents (such as **Zcode, CodeBuddy, WorkBuddy, Doubao, Qoder, Cursor, Gemini CLI**).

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
