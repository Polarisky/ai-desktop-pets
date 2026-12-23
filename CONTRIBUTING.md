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
| `src/AgentRegistry.cs` | Centralized AI agent metadata registry (reserved extension point for future agents like **Zcode, CodeBuddy, WorkBuddy, Doubao, Qoder, Cursor, Gemini CLI**) |
| `src/PixelArt.cs` | Core mascots (`DrawPurpleCat`, `DrawWhiteDragon`, `DrawOrangeCrab`, `DrawBlueWhale`) & frozen brush/pen caches |
| `src/PixelArtExtras.cs` | Knight gear, enemies, rocket, alchemy, QQ Penguin, WeChat Bubble, wardrobe accessories & snacks |
| `src/SynergyTheatre.cs` | 6 co-op work theatre choreography scenes scaling cleanly to 2, 3, or 4 simultaneous pets |
| `src/StageEngine.cs` | Dynamic 1–4 pet stage animation, solo co-pilot, snack feeding, particles, Pomodoro & music bar |
| `src/StateMonitor.cs` | Dual-channel monitor (UDP hooks + NTFS-safe live-length JSONL / `.jsonl.zst` tail watchers) |
| `src/MusicMonitor.cs` | Native Windows SMTC music integration |
| `src/AppPresenceMonitor.cs` | Privacy-safe foreground process dwell tracker |
| `src/L10n.cs` | Bilingual (`zh-CN` / `en-US`) localization helper |
| `src/SettingsWindow.cs` / `src/StatsWindow.cs` | On-demand Obsidian Preferences & Stats/Diagnostics windows |
| `src/HookNotifier.cs` | Ultra-fast ~7.5 KB non-blocking CLI hook sender (`pet-hook.exe`) |

## Adding a New AI Agent (e.g., Zcode / CodeBuddy / WorkBuddy / Doubao / Qoder)

1. Add a new value to `AgentKind` in `src/PetCommon.cs` and register its brand/colors/emoji in `src/AgentRegistry.cs`.
2. Add a `16×11` blocky mascot renderer in `src/PixelArt.cs` (aligning the body on cols `1..12`, rows `2..8` so all hats, knight helmets, and wardrobe accessories fit automatically!).
3. Add process + passive log/stream detection and UDP hook mapping in `src/StateMonitor.cs`.
4. Wire the new snapshot into `MainWindow.BuildActiveRoster` and `StageEngine.DrawPet`.

Pull requests for new pixel mascots, new accessories, new synergy scenes, and bug fixes are warmly welcome!
