# Larper AMD

Portable Windows launcher and AMD RDNA-tuned runtime package for running Xbox Series (Scarlett) executables with native **AMD FSR 4 / FSR 3.1** upscaling, **FSR 2×** frame generation, true ultrawide support, and portable saves/caches.

## What's New in v1.9.2

> Moves the runtime from VODKA `v0.9.0` to VODKA `v0.9.2` (stable, GPL-3.0), built from source with a small Larper AMD layer on top.

> ⚠️ VODKA calls Radeon support experimental. v1.9.2 was played on an **RX 9060 XT** at 32:9 only. For RX 7000 and RX 6000 the game's shaders were translated and validated offline per card family (all but the 0.3% VODKA cannot translate on any card), but nothing was played on those cards.

- **From VODKA 0.9.1 and 0.9.2**
  - **Steadier frame pacing** with a frame rate cap. `LARP_PRESENT_GATE=0` in `larper.env` goes back to the old timing.
  - **Faster texture streaming** while driving, and gentler behaviour when system memory runs low.
  - **Picture fixes:** rings under headlights on concrete roads, and flickering dark blocks in the shadows of nearby lights.
  - **Radeon shader fixes** for RX 6000 and RX 7000.
  - **Controllers:** button remapping in `F10`, and DualSense support over USB and Bluetooth. DualSense was not tested here.
  - A waypoint set on the pause map lands where the cursor is.
- **Ultrawide**
  - **Ultrawide HUD** in the launcher: *Centered (16:9 area)*, *In between* or *Screen edges*. Centered is the default; v1.9 put the minimap at the screen's edge. The pause map is held to the same width.
- **Map markers**
  - Put your own **SCOOP**, **Vehicle** and **Loot** markers on the pause map: hold `View` and press D-pad left, up or right, or press `1`, `2` or `3` on a keyboard. The same again on a marker removes it. They are kept in `map_markers.txt` in the data folder, not in your saves. Untick **Map Markers** in the launcher to turn them off.
- **Fixed since v1.9**
  - The controller input modes turn mouse and keyboard off for the game again.
- **Known issues**
  - On ultrawide, item names in the fast-food order menu can be cut off on the right.
  - If the game closes with a GPU error while starting, start it again. If it keeps happening, untick **Load Mods**, then try FSR off.
- **Updating from v1.9 or v1.7.x:** unzip over your existing `Larper AMD` folder. Saves and settings are kept. The first launch may update shaders first, which takes longer; let it finish.

## Features

- **Zero-install portable layout** — unzip anywhere and run `LarperAMD.exe`.
- **In-game live settings (`F10`)** — adjust FSR quality mode (`quality`, `balanced`, `performance`, `ultra performance`), sharpening, Frame Generation (`2×` FSR), texture detail (`full`, `1 level down`, `2 levels down`), and more live.
- **Live performance & VRAM overlay (`F9`)** — monitor FPS, frame time, and GPU/VRAM usage in real time.
- **Borderless fullscreen (`Alt+Enter`)** — toggle borderless fullscreen at any time.
- **Read-only game folder** — your game directory is never modified; saves (`.\data\`) and shader/pipeline caches (`.\cache\`) stay beside `LarperAMD.exe`.

## Building

Requires Windows with .NET Framework 4.x (`csc.exe`, built into Windows 10/11).

```powershell
# Compile LarperAMD.exe into .\dist\Larper AMD\
.\build.ps1

# Compile and package LarperAMD.zip with runtime binaries
.\build.ps1 -RuntimeDir "C:\path\to\runtime-bin" -Zip
```

## Portable Package Layout

```text
Larper AMD/
├── LarperAMD.exe
├── README.txt
└── bin/
    ├── larper-runtime.exe
    ├── SDL3.dll
    ├── D3D12/
    ├── fsr/
    └── shader-replace/
```

On first run, `LarperAMD.exe` creates `larper.ini`, `larper.log`, `cache/`, and `data/` beside itself.

## Recommended AMD Settings

- **16 GB RDNA 4 (e.g. RX 9060 XT / 9070 XT):** `2560x1440` or `3440x1440`, **AMD FSR (`Performance` or `Balanced`)**, **Texture detail: `1 level down`** (in `F10` if VRAM approaches 100%), **Frame Generation: `2×`**, and **`Alt+Enter`** for borderless fullscreen.
- **8 GB GPUs:** switch **Console Profile** to **`Xbox Series S`** and set **Texture detail** to `1 level down` or `2 levels down` in `F10`.

## Technical Deep Dive

Read [docs/UMA_TO_RDNA.md](docs/UMA_TO_RDNA.md) for the engineering story of bridging Xbox Series X Unified Memory Architecture (UMA) to discrete AMD RDNA hardware.
