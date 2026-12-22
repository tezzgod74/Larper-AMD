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

## What's New in v1.7.1

- **Phone photos are no longer black on Radeon.** Photos taken with the in-game phone showed as black squares in the gallery; this is the upstream LarpCity fix (#2259). Photos taken before the update may stay black.
- Everything else is unchanged from v1.7.

## What's New in v1.7

> Stays on the stable **LarpCity `v1.3.1`** base and adds selected Radeon, shader, HDR and frame-pacing work from **[VODKA](https://github.com/skuza-oss/vodka)** v0.7.0 to v0.7.7 (GPL-3.0) and the projects it credits.

- **Shader optimiser for Radeon**
  - **VODKA's shader optimiser (v0.7.1)**, with fast float math on by default on the RX 9070 and RX 9060 families and off on other Radeons (`LARP_AMD_FAST_FP`).
  - **Lighting gates and early depth tests (v0.7.2):** compute lighting skips expensive math no pixel needs, and hidden pixels skip their shader when that cannot change the picture.
  - Includes Radeon-only workarounds for shaders that AMD's driver compiler gets wrong or crashes on.
- **Stability and picture fixes**
  - **First-load GPU hang:** ray-tracing work over structures that are not built yet is skipped on AMD.
  - **Reflections** no longer break into 4x4 square blocks.
  - **Breakable glass** keeps its prepass on RX 7000, where leaving it out made car glass black or flicker.
  - Ray tracing checks mesh data before building from it, and has the barriers it was missing. Water lit by local lights has its own shader.
  - The VRAM placement budget can no longer be overrun by several requests at once.
- **New in the game (`F10`)**
  - **HDR sliders:** peak brightness, black level and brightness.
  - **Perf alerts:** a warning at the top when VRAM is full, memory is low or many shaders are compiling. `always` adds a bar that says what limits the frame rate, `off` hides everything, and `F11` dismisses it. The `F9` panel has a **Limiter** row too.
- **Frame pacing (VODKA v0.7.7):** frame waits end on their exact deadline (`LARP_PACE_SPIN=0` goes back).
- **Launcher (`LarperAMD.exe`)**
  - **Texture sharpness** selector for use with the upscaler on (`LARP_MIP_BIAS`). Off by default.
  - **`larper.env`** for advanced `LARP_*` settings: rename `larper.env.example` to use it.
  - The previous run's log is kept as `larper.prev.log`.
- **Packaging:** the compiled shader replacements now always match the runtime; earlier packages carried an older set.
- **Updating from v1.6:** the first launch translates every shader again once and rebuilds pipelines, so it is slow; let it finish. Later launches start as before.

## What's New in v1.6

> Moves the runtime to the stable **LarpCity `v1.3.1`** AMD release, with five newer upstream fixes on top.

- **LarpCity `v1.3.1` base (stable)**
  - **FPS collapse on cards under 10 GB much reduced**, and small host copies packed four to a heap on AMD cards under 10 GB.
  - **F10 options apply at once**, including a changed frame-rate cap and object detail distance.
  - **Ultrawide:** native `3840x1200`, and the interface's cinematic bars extend across native ultrawide output.
  - Keyboard and mouse fixes, FidelityFX effect libraries loaded from the loader's own folder, and the frame-generation deadline kept at 4x.
- **Newer upstream fixes added on top**
  - Backing buffers kept alive inside shifted descriptor views (#5488), and typed buffer views may reach 4 KiB past their last element (#5522).
  - Heap pass completion published after its refreshes are recorded (#5504).
  - Async completion queues and callbacks retained before the status is published (#5490).
  - Fence-wait safety timeout raised from 1 ms to 25 ms, removing needless timer wakeups (#5602).
- **Kept from v1.5:** AMD descriptor-slot fixes, universal ultrawide and 16:10, FreeSync / VRR monitor fit, and the **Owned add-ons** launcher setting.
- **Launcher:** `3840x1200` added to the resolution presets.
- **Updating:** the first launch translates every shader again once and rebuilds pipelines, so it is slow; let it finish. Later launches start as before.

## What's New in v1.5

> Stays on the stable **LarpCity `v1.3.0-amd`** base of v1.4 and backports **11 upstream LarpCity fixes**, adds AMD descriptor-slot fixes, and a launcher setting for add-ons you own.

- **Backported upstream LarpCity fixes**
  - **Mirror make-up no longer turns faces dark and glossy** (compact pixel exports routed to the enabled targets, scalar table reads bounded).
  - **Ray tracing:** in-place acceleration-structure updates are validated, with barriers between overlapping builds in one batch.
  - **Shadow copies:** a relay's reference only takes what reached title memory, and removed shadows are retired outside the buffers lock.
  - **Descriptors:** the backing buffer stays alive inside shifted views, and typed buffer views may reach 4 KiB past their last element.
  - **Lifetimes and locking:** DirectStorage file references are kept across queued reads, async completion queues and callbacks are retained before the status is published, read-lock unlocks no longer release an active write lock, and stream pipeline bytecode is read unaligned.
- **AMD descriptor-slot fixes**
  - Freed buffer slots are held until the card is done with them, and write-combined stores are flushed around slot publication.
- **Launcher Upgrades (`LarperAMD.exe`)**
  - **Owned add-ons:** enter the store IDs of add-ons you own on your console account, separated by commas (`LARP_OWNED_ADDONS`). Empty by default, which owns none. Each store check the game makes is listed once in `larper.log`.
  - **GPU crash diagnostics (DRED) always on**, and `larper.log` is written as the game runs instead of at exit.
- **Updating from v1.4:** the first launch re-translates the shaders these fixes changed; later launches start as before.

## What's New in v1.4

> Built on the latest upstream **CNF**, **Foxhound**, and **LarpCity `v1.3.0-amd`** fixes, plus FreeSync/VRR swapchain sizing, universal ultrawide/16:10 support, and controller-only KB+M isolation.

- **FreeSync / VRR Frame-Pacing Fix**
  - Automatically fits oversized swapchains inside your monitor's native pixels so `ALLOW_TEARING` and **AMD FreeSync / VRR** stay active in windowed and borderless modes (`LARP_FIT_MONITOR=0` opts out).
- **Major Speed, Stability & Visual Upgrades**
  - **Scoped shader cache keys** — after a one-time rebuild, future updates only re-translate shaders that actually changed.
  - **4× faster archive loading** and **lower CPU overhead** in the GPU submit path (`mimalloc` allocator).
  - **SSR reflections fixed** (no longer resolve in 4×4 blocky squares) and **Wave64 glass banding fixed**.
  - **30-minute descriptor-table crash fixed**, plus sparse-unmap, fence lifetime, RT index buffer, and audio fixes.
  - **AMD Anti-Lag 2** (opt-in in `F10`), **`LARP_CORES=ccd`** Ryzen CCD pinning, `120` / `240` FPS caps, and **~430 MB VRAM savings** on <10 GB AMD cards.
- **Launcher Upgrades (`LarperAMD.exe`)**
  - **Controller-only mode (`LARP_CONTROLS=pad`):** completely disables Windows keyboard & mouse input/prompts whenever **Xbox Controller** or **PlayStation / SDL3 Controller** is selected.
  - **Universal Ultrawide & 16:10 Support:** added `3840x1080` (default), `2560x1080`, `3440x1440`, `3840x1600`, `5120x1440`, `5120x2160`, `1920x1200`, and `2560x1600` with native ultrawide HUD scaling.
  - Includes all **v1.3** AMD RDNA 4 fixes (`amdxc64.dll` crash fix, `1,000,000` view-heap GI/lighting fix, globally coherent UAV mouth/eyelid fix, automatic `Wave64 -> Wave32` fallback, and Console Profile selector).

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
