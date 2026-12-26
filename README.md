# Larper AMD

Portable Windows launcher and AMD RDNA-tuned runtime package for running Xbox Series (Scarlett) executables with native **AMD FSR 4 / FSR 3.1** upscaling, **FSR 2×** frame generation, true ultrawide support, and portable saves/caches.

## What's New in v1.9.3

> The HUD, menus and pause map are back to VODKA's defaults. The runtime is the same as in v1.9.2 (VODKA `v0.9.2`, stable, GPL-3.0, built from source with a small Larper AMD layer on top).

> ⚠️ VODKA calls Radeon support experimental. v1.9.3 was played on an **RX 9060 XT** at 32:9 only. For RX 7000 and RX 6000 the game's shaders were translated and validated offline per card family (all but the 0.3% VODKA cannot translate on any card), but nothing was played on those cards.

- **Fixed:** on ultrawide, items in the fast-food order menu were cut off or missing. The *Centered* HUD layout, the default in v1.9.2, caused it.
- **Removed**
  - The **Ultrawide HUD** choice in the launcher. On ultrawide the minimap sits at the screen's edge again.
  - The **Map Markers** (SCOOP, Vehicle, Loot). A `map_markers.txt` left in the data folder is no longer used and can be deleted.
- **Load Mods** now also turns **VISE** and its plugins on or off, if you have installed VISE in the `bin` folder. VISE is a separate download and is not included.
- **Known issue:** if the game closes with a GPU error while starting, start it again. If it keeps happening, untick **Load Mods**, then try FSR off.
- **Updating from v1.9.2:** unzip over your existing `Larper AMD` folder. Saves, settings and the shader cache are kept.
- **Updating from v1.9 or v1.7.x:** the same, but the first launch may update shaders first, which takes longer; let it finish.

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
