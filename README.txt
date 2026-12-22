Larper AMD - Portable RDNA Launcher (v1.9)
==========================================

1. Unzip this folder anywhere on your PC.
2. Double-click LarperAMD.exe.
3. Click "Browse..." and select your Scarlett executable (e.g. game_scarlett_master.exe).
4. Pick your Output Resolution (including ultrawide presets or custom WxH), Frame Rate Cap, Upscaler, Input Mode, and Console Profile (Xbox Series X / Series S), then click LAUNCH GAME.

AMD FSR 4 / FSR 3.1 & Frame Generation:
- Includes official AMD FidelityFX 2.4.0 signed DLLs in .\bin\fsr\ (auto-verified if missing).
- Press F10 in-game to configure FSR quality mode, sharpening, Texture Detail, and Frame Generation (FSR 2x) live (saved automatically in .\data\).

In-Game Controls & Overlays:
- F10: In-game upscaler, frame generation, texture detail & quality menu
- F9: Live FPS, frame time, limiter & VRAM overlay
- F11: Dismiss a perf alert (F10 -> Perf alerts: auto, always or off)
- Alt+Enter: Toggle borderless fullscreen
- Alt+F4: Close cleanly

Owned Add-ons (optional):
- If you own add-ons for the game on your console account, enter their store IDs in "Owned add-ons", separated by commas.
- Leave it empty to own none (the default). Each store check the game makes is listed once in larper.log.

Input Modes:
- Xbox Controller (Native XInput) - default for Xbox controllers
- PlayStation / SDL3 Controller - DualSense / DualShock support via SDL3
- Mouse & Keyboard + Controller - customizable via .\bindings.ini

Notes:
- Version 1.9 moves the runtime to VODKA 0.9.0 (stable), built from source with a small Larper AMD layer on top. It replaces the LarpCity v1.3.1 base of v1.7.
- VODKA calls Radeon support experimental. v1.9 was played on an RX 9060 XT; RX 7000 and RX 6000 were checked offline only (every shader translates and validates for each family).
- The first launch after updating runs a one-time shader update and rebuilds pipelines, so it is slow; let it finish. Later launches start as before.
- If the game closes with a GPU error while starting, start it again. Still happening: untick "Load Mods", then try FSR off.
- Radeons older than the RX 9000 series use FSR 3.1 by default; RX 9000 cards use FSR 4 (LARP_FSR_VERSION in larper.env changes it).
- Perf alerts, smooth frame pacing, 16x anisotropic filtering, texture sharpness and the HDR sliders are settings in the F10 menu.
- Updating from v1.7.x: unzip over the old folder. Saves and settings are kept; F10 settings that no longer exist are ignored.
- Advanced settings: rename larper.env.example to larper.env. The previous run's log is kept as larper.prev.log.
- GPU crash diagnostics (DRED) are always on, and larper.log is written as the game runs.
- Controller Input Modes automatically disable Windows keyboard & mouse input (LARP_CONTROLS=pad).
- Mods (optional): put .dll / .asi mods in a "mods" folder beside LarperAMD.exe. Untick "Load Mods" in the launcher to start without them. Mods are third-party code; use ones you trust and back up .\data\ first.
- Your game folder is read-only and is never modified.
- Saves (.\data\) and caches (.\cache\) stay portable beside LarperAMD.exe.
