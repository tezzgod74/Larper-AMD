Larper AMD - Portable RDNA Launcher
===================================

1. Unzip this folder anywhere on your PC.
2. Double-click LarperAMD.exe.
3. Click "Browse..." and select your Scarlett executable (e.g. game_scarlett_master.exe).
4. Choose your Output Resolution, Render Scale / FSR, and Frame Rate Cap, then click LAUNCH GAME.

First-Run Shader & Pipeline Pre-Compilation:
- Stage 1 translates all game shaders into .\cache\shaders\ (~1 min, once).
- Stage 2 pre-compiles all D3D12 GPU pipelines from bin\pipelines.bin (~5-8 min, once per GPU driver) to eliminate in-game stutter.
- You can click "SKIP & LAUNCH NOW" at any time (progress is saved) or resume later via "Warm Cache".

In-Game Controls & Overlays:
- Press F1 in-game to open live settings and keyboard/mouse remapping (saved to .\controls.txt).
- Press F3 in-game to toggle the performance stats HUD.
- Press Alt+F4 to close the game cleanly.

Native FSR 4 / FSR 3.1 & FSR 2x Frame Generation (Optional):
- Drop the AMD FidelityFX SDK 2.x DLLs into a .\fidelityfx\ folder beside LarperAMD.exe, then select an FSR Upscaling mode and check "FSR 2x Frame Gen".

Notes:
- Your game folder is read-only and is never modified.
- Saves (.\data\) and caches (.\cache\) stay portable beside LarperAMD.exe.
