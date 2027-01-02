# Tilex (`v0.9`)

**Tilex** is a lightweight, standalone, native **Windows 10/11** window layout manager built in **C# / WPF (.NET Framework 4.x)** with **zero external dependencies or installers**, styled in **light frosted glassmorphism with rounded card/tile minimalism** (PS5 / visionOS / Fluent inspired).

It lets you choose a **2-split**, **3-split**, or **4-split (2×2)** screen layout visually, assign open windows (or saved presets with optional auto-launch), tile them with **pixel-exact DPI & DWM border compensation**, and **resize adjacent windows simultaneously** using live draggable seam dividers.

---

## Features & How It Works

### 1. Visual Split Layouts (6 Modes)
Pick any layout from the clickable wireframe cards at the top of the Tilex window:

| Card | Mode | Zones | Best For |
| :--- | :--- | :---: | :--- |
| **`2-V`** | 2-Split: Left / Right | 2 | Side-by-side coding + browser/docs |
| **`2-H`** | 2-Split: Top / Bottom | 2 | Stacked viewport + terminal/chat |
| **`3-L`** | 3-Split: Main Left + 2 Right | 3 | Large editor/3D viewport + 2 stacked tools |
| **`3-T`** | 3-Split: Main Top + 2 Bottom | 3 | Wide preview on top + 2 side-by-side panes |
| **`3-C`** | 3-Split: 3 Vertical Columns | 3 | Ultrawide multi-pane workflows |
| **`2×2`** | 4-Split: 2×2 Grid | 4 | Simultaneous 4-app setup (e.g. Blender + Unreal + AI Chat + VS Code) |

### 2. Window Picker & Optional Auto-Launch
- Enumerates all visible, titled, non-cloaked top-level windows (automatically filters out hidden UWP hosts, tool windows, and Tilex itself via `DWMWA_CLOAKED`).
- Each zone card displays a live status badge:
  - **`RUNNING`** (green) — matched to an open window
  - **`CLOSED (READY TO LAUNCH)`** (amber) — closed, with a valid executable path configured
  - **`UNASSIGNED`** (gray) — empty slot
- Click **`↻ Refresh Windows`** anytime to rescan open apps.
- Provide an optional `.exe` path via **Browse...** and enable **Auto-launch missing apps** so closed apps start asynchronously without freezing Tilex and snap right into their assigned zone once their main window appears.

### 3. Presets & Persistent Session (`presets.json`)
- Stored right next to the app (`presets.json` — gitignored so personal paths stay local; see [`presets.example.json`](presets.example.json)).
- Saves layout mode, **custom uneven split ratios** (`SplitX`, `SplitX2`, `SplitY`), gap pixels, auto-launch toggle, and per-zone process/executable settings.
- Includes **Save / Update** and **Delete** buttons.
- Automatically records **`LastAppliedSlots`** whenever you click **Apply Layout**, so system-tray actions like **Maximize All Split Apps** remember your latest split group even across Tilex restarts.

### 4. Live Cursor-Draggable Seam Dividers
- Thin translucent **seam bars** float directly along the boundaries between your tiled windows (with a center **`+`** crosshair handle in **`2×2`** mode).
- **Hover** a seam bar to highlight it in accent blue; **drag** to resize all adjacent apps smoothly together in real time (zero gaps, zero overlap).
- **Double-click** any seam bar to reset that axis to equal halves/thirds (or click **Reset Equal** inside Tilex).
- **Smart auto-hide:** Seams are visible **only** while focus is inside your split-app group, Tilex itself, or a seam bar being dragged. Switching to an unrelated app (or minimizing all split apps) hides them automatically within ~100 ms, and returning restores them instantaneously.
- Every tiled app remains a normal Windows window — you can still drag or resize any individual window edge anytime.

### 5. Split Proportion Sliders & Live Mini Preview
- Fine-tune exact column/row percentages with the **Vertical split (X)**, **Second column split (X2, `3-C` only)**, and **Horizontal split (Y)** sliders.
- The live mini preview updates immediately with exact percentages (and pushes live updates to active seam bars if visible).

### 6. Footer Options
- **Auto-launch missing apps** — starts any closed apps that have a configured executable path when applying a layout and tiles them once ready.
- **Show live draggable seam dividers** — enables/disables automatic seam overlay display after clicking **Apply Layout**.
- **Keep split group together on top** *(default ON)* — whenever you switch away to an unrelated app and then click back into **any** window in your split group, Tilex lifts all sibling split windows together as one atomic block so unrelated windows never stay covering the rest of the grid.

### 7. System Tray Icon & Global Hotkeys
Closing the Tilex window minimizes it cleanly to the system tray.

| Control / Action | What It Does |
| :--- | :--- |
| **`Ctrl + Alt + L`** | Show / hide the Tilex Layout Picker from anywhere |
| **`Ctrl + Alt + D`** | Toggle the live seam divider overlay on / off |
| **Tray → Open Tilex** | Reopens and focuses the main picker window |
| **Tray → Apply Current Layout** | Re-tiles all assigned split windows and brings them to the foreground |
| **Tray → Maximize All Split Apps** | Displays exact live app names/count (e.g. `Maximize All Split Apps (4): ...`), restores any minimized split windows first, maximizes all of them with `SW_MAXIMIZE` + `WM_SYSCOMMAND` + `SetWindowPlacement` fallbacks, runs a **100 ms verification & retry pass** for any window that didn't maximize on pass 1, hides seams, and shows a summary notification |
| **Tray → Show / Hide Seam Dividers** | Toggles the draggable seams |
| **Tray → Reset Equal Splits** | Resets split ratios to equal and re-applies the layout |
| **Tray → Exit Tilex** | Closes Tilex cleanly and removes seam bars and tray icon |

### 8. Windows 10/11 Compatibility Engineering
- **Per-Monitor DPI Awareness** (`app.manifest` + `SetProcessDPIAware()`) keeps all coordinates in true physical pixels (tested at `2560×1440` with **125% scaling**).
- **DWM Border Compensation** (`DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)`) eliminates Windows 10's invisible 7 px shadow borders so windows align edge-to-edge.
- **Reliable Restore on Browsers & Electron Apps** (`Win32.EnsureRestored()`) uses synchronous `ShowWindow(SW_RESTORE)` + wait loop + `SW_SHOWNORMAL` fallback + post-move verification retry so maximized Chromium/Gecko/Electron windows (Chrome, Firefox, VS Code, etc.) never ignore resizing.
- **2-Pass Atomic Foreground Group Lift** (`Win32.BringGroupToFront()`) raises all split windows together via a brief `HWND_TOPMOST → HWND_NOTOPMOST → HWND_TOP` pulse while pushing Tilex behind them, leaving every window **non-topmost** afterward.

---

## Requirements & Build

Zero NuGet packages or external SDKs required — compiles with the built-in Windows **.NET Framework 4.x `csc.exe`** compiler and WPF assemblies.

- **OS:** Windows 10 (19045+) or Windows 11 (x64)
- **Compiler:** `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` (pre-installed on Windows)

### Build from Source
```powershell
powershell -ExecutionPolicy Bypass -File ".\build.ps1"
```
Outputs standalone executable: **`.\bin\Tilex.exe`** (~120 KB).

### Quick Start
1. Run `.\bin\Tilex.exe`.
2. Select a **Display** (multi-monitor aware).
3. Pick a split layout (`2-V`, `2-H`, `3-L`, `3-T`, `3-C`, or `2×2`).
4. Assign open windows (or select/save a preset) and click **Apply Layout**.
5. Drag the seam bars to customize proportions, then click **Save / Update** to remember your layout.

---

## Project Structure
```text
Tilex/
├── app.manifest            # Windows 10/11 compatibility + Per-Monitor DPI awareness
├── assets/
│   └── tilex.ico           # App & system tray icon
├── build.ps1               # One-command csc.exe build script -> bin\Tilex.exe
├── PLAN.md                 # Original build plan & architecture notes
├── presets.example.json    # Sample preset template (presets.json is local/gitignored)
├── README.md               # Full documentation
└── src/
    ├── Program.cs          # Single-instance entry point, DPI init, error guard
    ├── Ps5Theme.cs         # Light frosted glassmorphism WPF control templates (PS5-inspired)
    ├── Models.cs           # Layout modes, slots, presets, JSON serializer
    ├── Win32.cs            # P/Invoke: enumeration, DWM bounds, EnsureRestored, MaximizeWindow, BringGroupToFront
    ├── LayoutEngine.cs     # Split rect & seam math for all 6 modes + window matching
    ├── DividerOverlay.cs   # Light frosted draggable seam pills + circular '+' center disc + smart auto-hide
    └── MainWindow.cs       # Frameless rounded glass Layout Picker, presets, hotkeys, tray icon, 100ms maximize retry
```

## Notes & Known Windows Limits
- **Elevated (Administrator) apps:** Windows blocks a non-admin process from moving or maximizing elevated windows. Run Tilex as Administrator if you need to tile Admin windows.
- **Hard minimum window sizes:** If a user drags a divider smaller than an app's enforced minimum width/height, Windows clamps that window cleanly.
- **Single instance:** Launching `Tilex.exe` while already running notifies you to press `Ctrl + Alt + L` or click the tray icon.
