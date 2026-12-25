<div align="center">

# AI Desktop Pets — Pixel Companions for Antigravity, Codex, Claude Code & DeepSeekHarness

[简体中文](README.md) | **English**

[![Release](https://img.shields.io/github/v/release/Polarisky/ai-desktop-pets?color=9e8ee8&label=Release)](https://github.com/Polarisky/ai-desktop-pets/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-5eead4.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011-7eb6ff.svg)](#quick-start)

An ultra-lightweight, zero-dependency, 100% offline-by-default **Windows 10/11 pixel desktop pet** (native C# / WPF `SoftwareOnly`, ~`225 KB` binary, zero per-frame allocations).  
Live-monitors **Google Antigravity**, **OpenAI Codex**, **Claude Code**, and **DeepSeekHarness (`dsh`)** — **1 running AI shows strictly 1 pet; 2–4 running AIs dynamically appear on stage together!**

<table>
  <tr>
    <td align="center"><img src="docs/demo-battle.gif" alt="All-4 Pets Bug Battle" /><br/><sub>🌟 All-4 Knight Squad Bug Battle (Cat + Dragon + Crab + Whale)</sub></td>
    <td align="center"><img src="docs/demo-crab-dance.gif" alt="Claude Crab & DeepSeek Whale Dance" /><br/><sub>🦀 Claude Crab &amp; 🐋 DeepSeek Whale · Music Dance &amp; Strawberry</sub></td>
  </tr>
</table>

![AI Desktop Pets Preview](docs/preview.png)

</div>

---

## Highlights

- **🐾 Four Pixel Mascots + Strict 1–4 Pet Dynamic Stage (`v2.5`)**:
  - **🐱 Antigravity Purple Cat**, **🐉 Codex White Dragon**, **🦀 Claude Orange Crab**, and **🐋 DeepSeek Blue Whale** (with animated pixel water spout 💦!);
  - **Auto Dynamic Roster**: Run **1** AI (e.g. Codex-only or Antigravity-only) → cleanly displays **1** matching pet on a compact solo stage; run **2, 3, or 4** AIs → automatically widens the stage for **2–4 pets simultaneously** with 4-knight bug battles and 4-tier stacking towers!
  - **Dual-Channel Monitoring**: Official hooks + passive local watchers (Antigravity `transcript.jsonl`, Codex `rollout-*.jsonl`, Claude `~/.claude/projects/**/*.jsonl`, DeepSeekHarness `~/.dsh/**/*.jsonl` & `.jsonl.zst` live-stream growth!);
  - **Extensible Registry & Open Hook Protocol**: Built-in `AgentRegistry` + generic UDP hook protocol ([docs/HOOK_PROTOCOL.md](docs/HOOK_PROTOCOL.md)) ready for community adapters (Zcode, CodeBuddy, WorkBuddy, Doubao, Qoder, Cursor, Gemini CLI, etc.).
- **⚔️ 6-Scene Co-Op Synergy Theatre**:
  - **Armored Bug Battle** (helmets, shields & swords vs. Bug Beetles, 404 Ghosts, Memory-Leak Slimes), **Pixel Rocket Workshop**, **Obsidian Alchemy Circle**, **Token Ping-Pong Relay**, **Side-by-Side Coding**, and **Playful Stacking with Rainbow Aurora Cape**;
  - Optional **Solo Co-Pilot Mode** in Preferences if you'd like a partner pet to cheer and team up even when only 1 AI is running.
- **🎵 Native SMTC Music Bar & Dancing**:
  - Native support for **NetEase Cloud Music**, **Soda Music**, **QQ Music**, plus one-click toggle for **Spotify / Browser / any SMTC player**;
  - Auto-hides when your player closes, collapses into a `24×24` pixel note cube, and makes pets dance to the beat with floating pixel notes!
- **🎀 Wardrobe, 🍓 Snacks, 🍅 Mini Pomodoro & 💚 Power Saving**:
  - Accessories (Pink Bow, Sprout Blossom, Mini Crown, Pastel Headphones), Obsidian & Sakura Macaron aura themes, feedable Strawberry / Boba Milk Tea / Dried Fish;
  - **Fullscreen Auto-Hide (~0% CPU)** during games, movies, or presentations;
  - On-demand **Preferences** and **Stats & Diagnostics** windows (0 MB overhead when closed), **Copy Sanitized Diagnostics** for GitHub Issues, and **strictly manual Update Check** (never phones home automatically).

---

## Quick Start

### Option 1: Portable ZIP (Recommended)
Download `AI-Desktop-Pets-vX.X.X-Portable.zip` from **[Releases](https://github.com/Polarisky/ai-desktop-pets/releases)**, extract it to a folder, and double-click **`启动桌宠.bat`** (or `bin\AiDesktopPets.exe`).  
*(UI auto-detects Windows language and switches to English on non-Chinese systems; you can also switch anytime via `🌐 Language`.)*

### Option 2: Zero-SDK Local Build from Source
Every Windows 10/11 machine ships with the `.NET Framework 4.x` compiler — no Visual Studio or .NET SDK needed:

```powershell
# Compile AiDesktopPets.exe & pet-hook.exe
powershell -ExecutionPolicy Bypass -File .\build.ps1

# (Optional) Auto-detect & configure Antigravity / Codex / Claude Code Hooks (with backups)
powershell -ExecutionPolicy Bypass -File .\install-hooks.ps1

# Launch
.\start-pets.bat
```

---

## Code signing policy

Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

- **Committers and reviewers**: [@Polarisky](https://github.com/Polarisky)
- **Approvers**: [@Polarisky](https://github.com/Polarisky)
- **Privacy Policy**: This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it. See [SECURITY.md](SECURITY.md) for full details.

---

## Documentation & License

- [Changelog](CHANGELOG.md) · [Open Hook Protocol](docs/HOOK_PROTOCOL.md) · [Contributing Guide](CONTRIBUTING.md) · [Security & Privacy Policy](SECURITY.md)
- Licensed under the [MIT License](LICENSE). All code and pixel sprites are original clean-room implementations.
