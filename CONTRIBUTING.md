# Contributing to AI Desktop Pets

Thank you for your interest in contributing! **AI Desktop Pets** is designed to stay **ultra-lightweight, zero-dependency, and rock-solid** on Windows 10/11.

## Engineering Golden Rules

Before submitting a PR, please keep these core principles in mind:

1. **Zero external NuGet / runtime dependencies**: Everything compiles cleanly via the built-in Windows `.NET Framework 4.x` compiler (`csc.exe`) with `build.ps1`.
2. **Memory & CPU come first**:
   - Keep WPF in `RenderMode.SoftwareOnly`.
   - Never allocate new `Brush`, `Pen`, `Geometry`, or `FormattedText` objects per frame — reuse `PixelArt.GetBrush(...)`, `PixelArt.GetPen(...)`, and frozen/cached instances.
   - Any auxiliary window (like `StatsWindow` or `SettingsWindow`) must be created on demand and fully garbage-collected upon close.
3. **100% Privacy-Safe & Offline by Default**: Never add telemetry, background network requests, or window-title/chat-content inspection.

## Local Development Workflow

```powershell
# 1. Build AiDesktopPets.exe & pet-hook.exe (must finish with 0 warnings)
powershell -ExecutionPolicy Bypass -File .\build.ps1

# 2. Run headless verification checks
.\bin\AiDesktopPets.exe --render-preview .\docs\preview.png
.\bin\AiDesktopPets.exe --check-state .\state_check.txt

# 3. Test pet-hook.exe smoke check
'{"conversationId":"dev","toolCall":{"name":"edit_file"}}' | .\bin\pet-hook.exe antigravity PreToolUse

# 4. Launch locally
.\start-pets.bat
```

## Project Layout

| File | Responsibility |
| --- | --- |
| `src/PixelArt.cs` | Core mascots (`DrawPurpleCat`, `DrawWhiteDragon`, `DrawOrangeCrab`) & frozen brush/pen caches |
| `src/PixelArtExtras.cs` | Knight gear, enemies, rocket, alchemy, QQ Penguin, WeChat Bubble, wardrobe accessories & snacks |
| `src/SynergyTheatre.cs` | 6 co-op work theatre choreography scenes |
| `src/StageEngine.cs` | 2-slot stage animation, solo co-pilot, snack feeding, particles, Pomodoro & music bar |
| `src/StateMonitor.cs` | Dual-channel monitor (UDP hooks + NTFS-safe live-length JSONL tail watchers) |
| `src/MusicMonitor.cs` | Native Windows SMTC music integration |
| `src/AppPresenceMonitor.cs` | Privacy-safe foreground process dwell tracker |
| `src/L10n.cs` | Bilingual (`zh-CN` / `en-US`) localization helper |
| `src/SettingsWindow.cs` / `src/StatsWindow.cs` | On-demand Obsidian Preferences & Stats/Diagnostics windows |
| `src/HookNotifier.cs` | Ultra-fast ~7 KB CLI hook sender (`pet-hook.exe`) |

Pull requests for new pixel accessories, new synergy scenes, new AI agent adapters, and bug fixes are warmly welcome!
