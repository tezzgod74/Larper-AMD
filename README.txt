Larper AMD - Portable RDNA Launcher (v1.7.1)
============================================

1. Unzip this folder anywhere on your PC.
2. Double-click LarperAMD.exe.
3. Click "Browse..." and select your Scarlett executable (e.g. game_scarlett_master.exe).
4. Pick your Output Resolution (including ultrawide presets or custom WxH), Frame Rate Cap, Upscaler, Input Mode, and Console Profile (Xbox Series X / Series S), then click LAUNCH GAME.

AMD FSR 4 / FSR 3.1 & Frame Generation:
- Includes official AMD FidelityFX 2.4.0 signed DLLs in .\bin\fsr\ (auto-verified if missing).
- Press F10 in-game to configure FSR quality mode, sharpening, Texture Detail, and Frame Generation (FSR 2x or MVFG) live (saved automatically in .\data\).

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
- Version 1.7.1 fixes photos taken with the in-game phone showing as black on Radeon. Photos taken before the update may stay black.
- Version 1.7 stays on the stable LarpCity v1.3.1 AMD base and adds VODKA's shader optimiser and Radeon fixes (first-load GPU hang, blocky reflections, car glass on RX 7000), HDR sliders, perf alerts and more exact frame pacing.
- The first launch after updating translates every shader again once and rebuilds pipelines, so it is slow; let it finish. Later launches start as before.
- Texture Sharpness sharpens textures while the upscaler is on; off by default.
- Advanced settings: rename larper.env.example to larper.env. The previous run's log is kept as larper.prev.log.
- GPU crash diagnostics (DRED) are always on, and larper.log is written as the game runs.
- Controller Input Modes automatically disable Windows keyboard & mouse input (LARP_CONTROLS=pad).
- Your game folder is read-only and is never modified.
- Saves (.\data\) and caches (.\cache\) stay portable beside LarperAMD.exe.
