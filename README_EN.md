<div align="center">

# AI Desktop Pets — Pixel Companions for Antigravity, Codex & Claude Code

[简体中文](README.md) | **English**

[![Release](https://img.shields.io/github/v/release/Polarisky/ai-desktop-pets?color=9e8ee8&label=Release)](https://github.com/Polarisky/ai-desktop-pets/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-5eead4.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011-7eb6ff.svg)](#quick-start)

An ultra-lightweight, zero-dependency, 100% offline-by-default **Windows 10/11 pixel desktop pet** (native C# / WPF `SoftwareOnly`, ~`215 KB` binary, zero per-frame allocations).  
Live-monitors **Google Antigravity**, **OpenAI Codex**, and **Claude Code** with **6 co-op work theatre scenes**, **native SMTC music controls & dancing**, **wardrobe accessories**, **snack feeding**, **optional mini Pomodoro timer**, and **bilingual Chinese/English UI**.

<table>
  <tr>
    <td align="center"><img src="docs/demo-battle.gif" alt="Armored Co-Op Bug Battle" /><br/><sub>⚔️ Armored Co-Op Bug Battle (Cat &amp; Dragon)</sub></td>
    <td align="center"><img src="docs/demo-crab-dance.gif" alt="Claude Crab & Dragon Dance" /><br/><sub>🦀 Claude Crab &amp; Dragon · Music Dance &amp; Strawberry</sub></td>
  </tr>
</table>

![AI Desktop Pets Preview](docs/preview.png)

</div>

---

## Highlights

- **🐾 Three Pixel Mascots + Smart Duo Casting (`v2.3`)**:
  - **🐱 Antigravity Purple Cat**, **🐉 Codex White Dragon**, and **🦀 Claude Orange Crab**;
  - **Auto Smart Cast** automatically swaps in whichever AI coding agents are active, or pick your favorite duo manually in **Preferences**;
  - **Dual-Channel Monitoring**: Official lifecycle hooks (instant UDP push) + passive local JSONL watchers (NTFS live-length + event-timestamp aware — works out of the box with zero hook setup!);
  - **Open Generic Hook Protocol**: Connect Cursor, Gemini CLI, OpenCode, Aider, or any script in one command — see [docs/HOOK_PROTOCOL.md](docs/HOOK_PROTOCOL.md).
- **⚔️ 6-Scene Co-Op Synergy Theatre**:
  - **Armored Bug Battle** (helmets, shields & swords vs. Bug Beetles, 404 Ghosts, Memory-Leak Slimes), **Pixel Rocket Workshop**, **Obsidian Alchemy Circle**, **Token Ping-Pong Relay**, **Side-by-Side Coding**, and **Playful Stacking with Rainbow Aurora Cape**;
  - Includes **Solo Co-Pilot Mode**: even if you only use one AI assistant (e.g. Codex-only or Claude-only), the partner cheers and teams up automatically!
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

## Documentation & License

- [Changelog](CHANGELOG.md) · [Open Hook Protocol](docs/HOOK_PROTOCOL.md) · [Contributing Guide](CONTRIBUTING.md) · [Security & Privacy](SECURITY.md)
- Licensed under the [MIT License](LICENSE). All code and pixel sprites are original clean-room implementations.
