Larper AMD - Portable RDNA Launcher
===================================

1. Unzip this folder anywhere on your PC.
2. Double-click LarperAMD.exe.
3. Click "Browse..." and select your Scarlett executable (e.g. game_scarlett_master.exe).
4. Choose your Output Resolution and Render Scale (0.75 recommended), then click LAUNCH GAME.

First-Run Shader Pre-Compilation:
- On your first launch, Larper AMD automatically pre-compiles the game's shaders into .\cache\ using all CPU cores (a few minutes, once per machine) so gameplay runs smoothly without shader stutter, then launches the game automatically.
- You can click "SKIP & LAUNCH NOW" at any time (already-compiled shaders are kept) or re-run pre-compilation later via "Warm Shaders".

Notes:
- Your game folder is read-only and is never modified.
- Saves and shader caches are stored portably in .\data\ and .\cache\ beside LarperAMD.exe.
- For ~2x FPS on AMD Radeon GPUs, enable AMD Fluid Motion Frames (AFMF) for bin\larper-runtime.exe in AMD Adrenalin.
- Press Alt+F4 to close the game cleanly.
