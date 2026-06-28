# Gothic Lockpick

Desktop overlay tool for the Gothic 1 Remake lockpicking minigame. Enter pin positions, get the shortest solution, execute it automatically in-game.

## How it works

1. Match the pin positions from the in-game lock (1–7 per plate)
2. Click **Solve** — queries the UnlockMyLoot database (32 curated locks + community API), falls back to local BFS solver
3. Click **Execute** — sends W/S/A/D keystrokes into the game window

## Quick Start

```bash
pip install -r requirements.txt
python -m src.gui
```

Or double-click `lockpick.bat`.

## Game Controls

| Key | Action |
|-----|--------|
| W/S | Navigate plates (up/down) |
| A   | Rotate pin right (+1) |
| D   | Rotate pin left (-1) |
| ESC | Abort execution |

## Architecture

| File | Purpose |
|------|---------|
| `src/api.py` | UnlockMyLoot DB (32 curated locks + `/suggest` API) |
| `src/codec.py` | Lock code decoder (base64url → pins + couplings) |
| `src/solver.py` | BFS shortest-path solver |
| `src/pipeline.py` | API → Codec → BFS integration |
| `src/gui.py` | customtkinter overlay with dot-grid UI |
| `src/automation.py` | Keyboard injection via `keyboard` library |
| `src/cli.py` | CLI for quick testing |

## Requirements

- Python 3.11+
- `keyboard` library (admin rights on Windows)
- `customtkinter`, `requests`, `Pillow`
