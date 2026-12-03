# Larper AMD

Portable Windows RDNA launcher for running Xbox Series (Scarlett) executables with an AMD-tuned preset, automatic first-run shader pre-compilation, and portable saves/caches.

## Features

- **Zero-install portable layout** — unzip anywhere and run `LarperAMD.exe`.
- **Automatic first-run shader pre-compilation** — scans your game folder and pre-compiles shaders across all CPU cores into `.\cache\` before launching, with a live progress bar and **Skip & Launch Now** option.
- **AMD RDNA preset** — pre-configured for smooth frame pacing and high GPU utilization on Radeon GPUs.
- **Configurable output** — output resolution, internal render scale (`0.67`–`1.00`, `0.75` default), 60 FPS unlock, and borderless fullscreen, saved automatically to `larper.ini`.
- **Read-only game folder** — your game directory is never modified; saves (`.\data\`) and shader caches (`.\cache\`) stay beside `LarperAMD.exe`.

## Building

Requires Windows with .NET Framework 4.x (`csc.exe`, built into Windows 10/11).

```powershell
# Compile LarperAMD.exe into .\dist\Larper AMD\
.\build.ps1

# Compile and package LarperAMD.zip (supplying the folder containing larper-runtime.exe and bcpack-tables.bin)
.\build.ps1 -RuntimeDir "C:\path\to\runtime-bin" -Zip
```

## Portable Package Layout

```text
Larper AMD/
├── LarperAMD.exe
├── README.txt
└── bin/
    ├── larper-runtime.exe
    └── bcpack-tables.bin
```

On first run, `LarperAMD.exe` creates `larper.ini`, `larper.log`, `cache/`, and `data/` beside itself.

## AMD Adrenalin Tip

For ~2× displayed FPS on supported Radeon GPUs, enable **AMD Fluid Motion Frames (AFMF)** for `bin\larper-runtime.exe` in AMD Software: Adrenalin Edition.

## Technical Deep Dive

Read [docs/UMA_TO_RDNA.md](docs/UMA_TO_RDNA.md) for the full engineering story of how we bridged Xbox Series X Unified Memory Architecture (UMA) to discrete AMD RDNA hardware.
