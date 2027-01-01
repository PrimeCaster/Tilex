# Tilex — Implementation Plan

**Estimated total time:** ~3–5 minutes (zero downloads — uses pre-installed .NET Framework 4.x `csc.exe` + WPF).

## Requirements & Features
1. **Visual Layout Picker:** 2-split (Left/Right, Top/Bottom), 3-split (Main Left + 2 Right, Main Top + 2 Bottom, 3 Columns), and 4-split (2×2).
2. **Window Picker & Auto-Launch:** Live list of open windows per zone, optional executable path per slot, optional auto-launch for closed apps.
3. **Presets (`presets.json`):** Save, load, update, delete. Pre-seeded with **AI Game Dev** (Blender 5.3.0, Unreal Engine 5.9, Antigravity, VS Code).
4. **DPI & DWM-Exact Tiling:** Handles Windows 10 invisible borders and 125% scaling cleanly.
5. **Live Draggable Dividers:** Shared seam bars (vertical, horizontal, center crosshair) resize adjacent windows simultaneously in real time; individual window resizing/dragging stays normal.
6. **Hotkeys & System Tray:** `Ctrl + Alt + L` opens picker, `Ctrl + Alt + D` toggles dividers, tray menu for quick access.

## File Layout
- `app.manifest` — Windows 10 compatibility + Per-Monitor DPI awareness
- `assets\tilex.ico` — Generated 2×2 grid app icon
- `build.ps1` — One-command `csc.exe` build script
- `src\Models.cs` — Data models & JSON preset store
- `src\Win32.cs` — Win32/DWM P/Invoke, window discovery, hotkeys, launcher
- `src\LayoutEngine.cs` — Rect math for 6 layouts + DWM-compensated positioning
- `src\DividerOverlay.cs` — Live draggable seam overlay bars
- `src\MainWindow.cs` — Dark-mode WPF Layout Picker + tray icon
- `src\Program.cs` — Single-instance entry point
- `bin\Tilex.exe` — Standalone native executable
- `README.md` — Quick usage guide

## Steps
1. Scaffold folders, `app.manifest`, and `assets\tilex.ico`
2. Implement `Models.cs`, `Win32.cs`, `LayoutEngine.cs`
3. Implement `DividerOverlay.cs`, `MainWindow.cs`, `Program.cs`
4. Write `build.ps1` and compile `bin\Tilex.exe`
5. Verify build, preset generation, layout math, and live launch
