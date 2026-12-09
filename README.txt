Larper AMD - Portable RDNA Launcher (v1.4)
==========================================

1. Unzip this folder anywhere on your PC.
2. Double-click LarperAMD.exe.
3. Click "Browse..." and select your Scarlett executable (e.g. game_scarlett_master.exe).
4. Pick your Output Resolution (including ultrawide presets or custom WxH), Frame Rate Cap, Upscaler, Input Mode, and Console Profile (Xbox Series X / Series S), then click LAUNCH GAME.

AMD FSR 4 / FSR 3.1 & Frame Generation:
- Includes official AMD FidelityFX 2.4.0 signed DLLs in .\bin\fsr\ (auto-verified if missing).
- Press F10 in-game to configure FSR quality mode, sharpening, Texture Detail, and Frame Generation (FSR 2x or MVFG) live (saved automatically in .\data\).

In-Game Controls & Overlays:
- F10: In-game upscaler, frame generation, texture detail & quality menu
- F9: Live FPS, frame time & VRAM overlay
- Alt+Enter: Toggle borderless fullscreen
- Alt+F4: Close cleanly

Input Modes:
- Xbox Controller (Native XInput) - default for Xbox controllers
- PlayStation / SDL3 Controller - DualSense / DualShock support via SDL3
- Mouse & Keyboard + Controller - customizable via .\bindings.ini

Notes:
- Version 1.4 incorporates the latest upstream CNF, Foxhound, and LarpCity v1.3.0-amd fixes, FreeSync/VRR swapchain sizing, scoped shader cache, 4x faster archive loading, AMD Anti-Lag 2 (in F10), and AMD RDNA 4 stability/lighting/facial animation fixes.
- Controller Input Modes automatically disable Windows keyboard & mouse input (LARP_CONTROLS=pad).
- Your game folder is read-only and is never modified.
- Saves (.\data\) and caches (.\cache\) stay portable beside LarperAMD.exe.
