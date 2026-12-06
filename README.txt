Larper AMD - Portable RDNA Launcher
===================================

1. Unzip this folder anywhere on your PC.
2. Double-click LarperAMD.exe.
3. Click "Browse..." and select your Scarlett executable (e.g. game_scarlett_master.exe).
4. Pick your Output Resolution, Frame Rate Cap, and AMD FSR (FSR 4 / 3.1 + Frame Gen), then click LAUNCH GAME.

AMD FSR 4 / FSR 3.1 & Native Frame Generation:
- On first launch, Larper AMD automatically downloads and SHA-256 verifies the official AMD FidelityFX 2.4.0 signed DLLs into .\bin\fsr\.
- Press F10 in-game to configure FSR quality mode, sharpening, and native AMD FSR 2x Frame Generation live (saved automatically in .\data\).

In-Game Controls & Overlays:
- F10: In-game upscaler, frame generation & quality menu
- F9: Performance & VRAM overlay
- Mouse & keyboard bindings can be customized in .\bindings.ini
- Alt+F4: Close cleanly

Notes:
- Your game folder is read-only and is never modified.
- Saves (.\data\) and caches (.\cache\) stay portable beside LarperAMD.exe.
- First-launch AMD shader crash recovery: if your AMD GPU/driver crashes during pipeline compilation, check "Auto-isolate AMD shader crashes (first-launch debug)" and click LAUNCH GAME. Larper AMD will automatically test and skip crashing shaders, persist them in .\larper.ini, and relaunch.
