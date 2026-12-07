# Larper AMD

Portable Windows launcher and AMD RDNA-tuned runtime package for running Xbox Series (Scarlett) executables with native **AMD FSR 4 / FSR 3.1** upscaling, **FSR 2× / MVFG** frame generation, true ultrawide support, and portable saves/caches.

## What's New in v1.3

> Built on the latest upstream **CNF** and **Foxhound** fixes merged with dedicated AMD RDNA 4 stability, facial animation, and ultrawide patches.

- **AMD RDNA 4 (RX 9060 XT / 9070 XT) Stability & Visual Fixes**
  - Fixed `amdxc64.dll` (`0xC0000005`) DX12 shader compiler crashes on compute shaders.
  - Fixed black scene lighting / missing global illumination by aligning descriptor heap view limits (`1,000,000` views) with replacement shaders.
  - Fixed frozen character mouths and blinking eyelids on AMD RDNA GPUs using globally coherent UAV views across WGP compute barriers.
  - Added automatic per-shader `Wave64 -> Wave32` fallback while keeping native AMD `Wave64` execution everywhere else.
- **Native Ultrawide & Super-Ultrawide Support**
  - Built-in presets for `2560x1080`, `3440x1440`, `3840x1080`, `3840x1600`, `5120x1440`, and `5120x2160`, plus automatic primary display detection and custom `WxH` entry — with proper ultrawide UI memory pool and HUD scaling.
- **Native AMD FSR 4 / 3.1 & Frame Generation**
  - Bundles official **AMD FidelityFX 2.4.0** (`FSR 4.1.2` / `FSR 3.1.6` upscaling + `FSR 2×` Frame Generation, with `MVFG` up to `6×` also available live in the `F10` menu).
- **Console Profile & Input Mode Selectors**
  - **Console Profile:** switch between `Xbox Series X` and `Xbox Series S` (lighter memory/graphics profile).
  - **Input Mode:** `Xbox Controller (Native XInput)` (default), `PlayStation / SDL3 Controller`, or `Mouse & Keyboard + Controller (bindings.ini)`.
- **Performance & Streaming Improvements**
  - Faster shader translation, reduced pipeline compilation hitches, improved DirectStorage staging and audio hot paths, and water reflection fixes.

## Features

- **Zero-install portable layout** — unzip anywhere and run `LarperAMD.exe`.
- **In-game live settings (`F10`)** — adjust FSR quality mode (`quality`, `balanced`, `performance`, `ultra performance`), sharpening, Frame Generation (`2×` FSR or `MVFG`), texture detail (`full`, `1 level down`, `2 levels down`), and more live.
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
