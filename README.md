# Larper AMD

Portable Windows launcher and AMD RDNA-tuned runtime package for running Xbox Series (Scarlett) executables with native **AMD FSR 4 / FSR 3.1** upscaling, **FSR 2×** frame generation, true ultrawide support, and portable saves/caches.

## What's New in v1.9

> Moves the runtime to **[VODKA](https://github.com/skuza-oss/vodka) `v0.9.0`** (stable, GPL-3.0), built from source with a small Larper AMD layer on top. It replaces the LarpCity `v1.3.1` base used up to v1.7.1.

> ⚠️ VODKA calls Radeon support experimental. v1.9 was played on an **RX 9060 XT** only. For RX 7000 and RX 6000 every game shader was translated and validated offline per card family, but nothing was played on those cards.

- **From VODKA 0.9.0**
  - **Smooth frame pacing**, on by default (`F10`).
  - **Streaming:** the multi-second freezes while driving are fixed, and textures keep loading while one is held up.
  - **Night picture fixes:** distant building windows and building glass no longer flicker, and headlights no longer speckle on wet roads.
  - **Radeon ray tracing:** fixes for hangs on RX 7000 and RX 9000. Hangs on RX 6000 are still being looked at upstream.
  - **16x anisotropic filtering** on by default, texture sharpness that follows the upscaler, optional full-detail reflections, Rain Fix on by default.
  - Its own Radeon shader profiles for RX 9000, RX 7000 and RX 6000.
- **Larper AMD layer**
  - **FSR 3.1 by default on Radeons older than the RX 9000 series**; RX 9000 cards use FSR 4. `LARP_FSR_VERSION` in `larper.env` changes it.
  - **Shadow rings fixed:** shadow maps in 16-bit depth get the depth bias the game meant, which removes rings around headlight and lamp shadows (from larp-more-better 0.8.1; `LARP_D16_BIAS=0` goes back).
  - **AVX-512 occlusion culling** (from larp-more-better 0.8.0), off unless `LARP_OCCLUSION_AVX512=1`.
  - Portable layout as before: saves in `.\data\`, caches in `.\cache\`, mods in `.\mods\`.
- **Launcher (`LarperAMD.exe`)**
  - **Load Mods** checkbox: untick it to start without the `.dll` / `.asi` mods in the `mods` folder. Mods are third-party code; use ones you trust.
  - **Owned add-ons** accepts `all`.
- **Changed or gone since v1.7.1**
  - Perf alerts, frame pacing and texture sharpness are `F10` settings now; `LARP_PERF_ALERTS`, `LARP_PACE_SPIN`, `LARP_PACK_COPIES` and `LARP_LIT_HOLD` no longer exist.
  - Frame generation with FSR is 2x; MVFG is not offered.
  - Output sizes outside VODKA's list (such as 3840x1200) go through its any-resolution patches and were not tested.
- **Known issue:** on the test card the game once closed with a GPU error a few seconds into starting; the next start worked. If it keeps happening, untick **Load Mods**, then try FSR off.
- **Updating from v1.7.x:** unzip over your existing `Larper AMD` folder. Saves and settings are kept. The first launch runs a one-time shader update and rebuilds pipelines, so it is slow; let it finish.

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
