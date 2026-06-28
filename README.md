# Gothic Lockpick

Desktop overlay tool for the Gothic 1 Remake lockpicking minigame. Enter pin
positions, get the shortest solution, execute it automatically in-game.

The overlay is a **native C# WPF** app that recreates the high-fidelity
"Gothic, in red" design handoff (gradients, glows, bundled fonts). It ships as a
single self-contained `Lockpick.exe` — no .NET install required on the target
machine.

## How it works

1. Match the pin positions from the in-game lock (1–7 per plate)
2. Click **Solve** — queries the UnlockMyLoot database (32 curated locks +
   community API), falls back to a local BFS solver
3. Click **Execute** — counts down, then sends W/S/A/D keystrokes into the
   game window (press **ESC** to abort)

## Quick start (from source)

Requires the **.NET 10 SDK**.

```powershell
dotnet run --project app/Lockpick.csproj
```

## Build the shippable exe

```powershell
./build.ps1
# → app/bin/Release/net10.0-windows/win-x64/publish/Lockpick.exe
```

The exe runs without elevation (no UAC prompt, instant launch). Keystrokes
reach any non-elevated game. If your game runs **as administrator**, start
Lockpick via right-click → "Run as administrator" so its input can reach it.

## Game controls

| Key | Action |
|-----|--------|
| W/S | Navigate plates (up/down) |
| A   | Rotate pin right (+1) |
| D   | Rotate pin left (-1) |
| ESC | Abort execution |

## Project layout

| Path | Purpose |
|------|---------|
| `app/` | WPF app — overlay window + execute popup (XAML views), single-file publish config |
| `app/Assets/Fonts/` | Bundled fonts (IM Fell English / SC, JetBrains Mono — all OFL) |
| `core/` | `Lockpick.Core` library — solver, codec, API client, pipeline, keyboard automation |
| `tests-cs/` | xUnit tests for the core logic, incl. a parity test vs. the Python reference |
| `build.ps1` | Runs tests + publishes the single-file exe |

### `core/` modules

| File | Purpose |
|------|---------|
| `Api.cs` / `KnownLocks.cs` | UnlockMyLoot DB (32 curated locks + `/suggest` API) |
| `Codec.cs` | Lock code decoder (base64url → pins + couplings) |
| `Solver.cs` | BFS shortest-path solver |
| `Pipeline.cs` | API → Codec → BFS integration |
| `Automation.cs` | Keyboard injection via Win32 `SendInput` (scan codes) |
| `EscHook.cs` | Global low-level ESC hook (non-swallowing) for aborting |

## Requirements

- **Build / run:** .NET 10 SDK
- **Runtime:** Windows 10/11. No elevation needed unless the target game runs as administrator.
