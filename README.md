# Kiosk Smart Document Resizer (KSDR)

> A 100% offline Windows desktop tool that auto-detects, crops, resizes, and compresses **photo + signature** from a single scanned page — built for MPOnline / CSC / Cyber-Cafe kiosk operators.

KSDR turns the 3–5 minute "scan → MS Paint → crop → save → check KB → resize → repeat" workflow into a **5-second drag-and-drop**.

---

## Table of Contents

- [Why KSDR](#why-ksdr)
- [Key Features](#key-features)
- [Screenshot / UI Layout](#screenshot--ui-layout)
- [Built-in Presets](#built-in-presets)
- [Installation](#installation)
- [Usage](#usage)
- [How it Works (Pipeline)](#how-it-works-pipeline)
- [Project Structure](#project-structure)
- [Build from Source](#build-from-source)
- [Logs & Troubleshooting](#logs--troubleshooting)
- [Licensing (Trial + Activation)](#licensing-trial--activation)
- [Privacy & Offline Guarantee](#privacy--offline-guarantee)
- [Tech Stack](#tech-stack)
- [Roadmap](#roadmap)

---

## Why KSDR

When operators fill MPOnline / Vyapam / Aadhaar / college admission forms, every portal demands the photo and signature in a **specific pixel size** *and* under a **specific KB limit**. Operators currently:

1. Scan the page (photo on top, signature below).
2. Open MS Paint or an online tool.
3. Crop the photo manually, save, check the KB.
4. If too big, resize again. Repeat.
5. Crop the signature. Save. Check KB. Repeat.

KSDR replaces all of that with **one drag-and-drop**. Pick the portal preset, drop the scanned page, click PROCESS, hit SAVE. Done.

---

## Key Features

| Feature | What it does |
|---|---|
| **Single-window drag & drop** | Drop a scanned page anywhere on the window. No menus, no wizards. |
| **Auto photo segmentation** | OpenCV Haar-cascade frontal-face detection crops the photo to a passport-ratio (3.5×4.5 cm / 7:9) bounding box around the **largest detected face**. |
| **Auto signature segmentation** | Otsu binarisation + morphological close + external contour search in the bottom 60% of the page. Candidates are filtered by aspect ratio (≥ 1.2 wide-to-tall), minimum area, and a max width / height cap so the body or large text blocks are rejected. |
| **Target-KB compression** | Binary-search over JPEG quality (5–95) to land just under the preset's KB limit without over-blurring. |
| **Portal presets** | One-click selection for common portals (MPOnline UG/PG, MP ESB / Vyapam, Aadhaar, plus Custom). |
| **Live preview** | Side-by-side preview of the resulting photo + signature, KB used / KB target, output pixel dimensions, and a "Face / Signature detected" status. |
| **One-folder save** | "SAVE IMAGES" dumps `Photo_<preset>.jpg` and `Sign_<preset>.jpg` into any chosen folder. |
| **Hardware-locked licensing** | 15-day / 30-image trial, then activation by license key derived from CPU + motherboard ID (AES). |
| **100% offline** | No network calls, no cloud uploads, no telemetry. All processing is local. |
| **Self-contained .exe** | Release publish produces a single `KSDR.exe` (no separate .NET runtime install needed on the kiosk). |

---

## Screenshot / UI Layout

```
+-------------------------------------------------------------+
|  KSDR v1.0    Portal: [MP ESB (Vyapam) ▼]      [⚙ License] |
+-------------------------------------------------------------+
|                                                             |
|              📄  DRAG & DROP SCANNED PAGE HERE              |
|                       (or Browse Files)                     |
|                                                             |
+-------------------------------------------------------------+
| 📷 Photo                          ✍ Signature                |
| [   cropped face   ]              [   cropped sign    ]     |
| ████░░░░  42 / 80 KB              ███░░░░  14 / 30 KB       |
| Dimensions: 350×450 px            Dimensions: 200×120 px    |
| ✓ Face detected                   ✓ Signature detected      |
+-------------------------------------------------------------+
| Status: Ready to save…                       Trial: 29 img  |
+-------------------------------------------------------------+
| KSDR v1.0 • 100% Offline   [↺ NEW IMAGE] [PROCESS] [SAVE]   |
+-------------------------------------------------------------+
```

---

## Built-in Presets

| Preset | Max Photo | Photo Dim | Max Sign | Sign Dim |
|---|---|---|---|---|
| MPOnline UG/PG | 50 KB | 200 × 250 px | 20 KB | 150 × 100 px |
| MP ESB (Vyapam) | 80 KB | 350 × 450 px | 30 KB | 200 × 120 px |
| Aadhaar Enrolment | 100 KB | 300 × 350 px | 40 KB | 220 × 140 px |
| Custom | configurable | configurable | configurable | configurable |

To add or tweak a preset, edit `src/KSDR/Services/PresetManager.cs` — the data structure is a plain `ObservableCollection<Preset>` so adding rows is trivial.

---

## Installation

### Option 1 — Run the prebuilt EXE (recommended for kiosks)

1. Get `KSDR_v1.0.zip` (produced by `build_deploy.bat`).
2. Unzip it anywhere on the target machine (e.g. `C:\KSDR\`).
3. Double-click `KSDR.exe`.

No .NET runtime, no Visual C++ redistributable, no internet required. The single self-contained EXE is ~70 MB.

### Option 2 — Run via the helper script

From the repo root:

```bash
run_ksdr.bat
```

It auto-detects an existing publish/debug build and starts it, otherwise it builds Debug and starts that.

---

## Usage

1. **Pick a portal preset** from the top dropdown (e.g. *MP ESB (Vyapam)*).
2. **Drop a scanned page** anywhere on the window (JPG / PNG / BMP / TIFF / WEBP), or click *Browse Files*.
3. Click **PROCESS**.
4. Inspect the side-by-side preview:
   - Photo dim should match the preset (e.g. 350×450).
   - Photo KB should be under the preset cap (e.g. 80 KB).
   - Same for Signature.
5. Click **SAVE IMAGES**, choose a folder. Two files are written: `Photo_<Preset>.jpg` and `Sign_<Preset>.jpg`.
6. To process another scan, click **↺ NEW IMAGE** (or just drop a new file onto the window).

Press `Esc` at any time to close the window.

---

## How it Works (Pipeline)

```
Drop scan
   │
   ▼
[OpenCvSharp] Cv2.ImRead → grayscale conversion
   │
   ├── Face detection ────────────► Haar-cascade DetectMultiScale
   │     • minSize scaled to image (1/12 of shortest side, floor 60px)
   │     • Picks the LARGEST face (not first)
   │     • Adds 30 % width / 50 % height padding
   │     • Snaps bounding box to 7:9 passport ratio
   │     ▼
   │   Photo ROI (JPEG, quality 92)
   │
   └── Signature detection ───────► Otsu threshold on bottom 60 %
         • Morphological CLOSE (5×5 kernel) to join ink strokes
         • FindContours (RETR_EXTERNAL)
         • Filter: w ≥ 30, h ≥ 20, w ≤ 85 % page, h ≤ 55 % page,
                   area ≥ 0.1 % page, aspect ratio ≥ 1.2 (wide-to-tall)
         • Pick the largest passing contour
         ▼
       Signature ROI (JPEG, quality 92)

[SixLabors.ImageSharp]
   │
   ▼
Resize each ROI → preset W×H (Stretch mode)
   │
   ▼
[CompressionService] binary-search JPEG quality (5 → 95)
   • Largest quality ≤ (maxKB − 2 KB safety margin)
   • If even quality 5 is too big, falls back to quality 10
   │
   ▼
Save preview to %TEMP%/ksdr_*.jpg → render in WPF Image control
   │
   ▼
SAVE IMAGES → write Photo_<preset>.jpg + Sign_<preset>.jpg
```

Typical end-to-end time on a 30-megapixel phone photo: well under 2 seconds on a mid-range kiosk PC.

---

## Project Structure

```
ksdr/
├── KSDR.slnx                              ← Solution file (new SLNX format)
├── README.md                              ← This file
├── .gitignore
├── build_deploy.bat                       ← Publish + zip for distribution
├── run_ksdr.bat                           ← Build (if needed) + run
├── view_logs.bat                          ← Open most recent KSDR log
└── src/
    └── KSDR/
        ├── KSDR.csproj                    ← net10.0-windows, WPF, self-contained Release
        ├── App.xaml / App.xaml.cs         ← DI bootstrap, global crash handlers, dark theme
        ├── AssemblyInfo.cs
        ├── MainWindow.xaml / .cs          ← Drag-drop, layout, keyboard shortcuts
        ├── haarcascade_frontalface_default.xml   ← OpenCV face detection model
        ├── Models/
        │   ├── Preset.cs                  ← Portal preset (dimensions + KB caps)
        │   ├── ProcessResult.cs           ← Output payload for the ViewModel
        │   └── LicenseInfo.cs             ← Trial state + activation flag
        ├── Services/
        │   ├── SegmentationService.cs     ← Face + signature detection (OpenCvSharp)
        │   ├── CompressionService.cs      ← Target-KB JPEG binary search (ImageSharp)
        │   ├── ImageProcessingService.cs  ← Orchestrator: segment → compress
        │   ├── PresetManager.cs           ← Built-in preset catalogue
        │   ├── HwIdService.cs             ← CPU + motherboard SHA-256 → HWID
        │   ├── LicenseService.cs          ← AES license key validation, trial accounting
        │   └── LoggingService.cs          ← Rolling file logger (5 most recent)
        ├── ViewModels/
        │   ├── MainViewModel.cs           ← All app state + commands (MVVM)
        │   └── RelayCommand.cs            ← ICommand impl
        ├── Views/
        │   ├── LicensingWindow.xaml / .cs ← Activation dialog (shows HWID, accepts key)
        └── Converters/
            ├── FileSizeConverter.cs       ← int KB → "42 KB"
            └── SizeProgressConverter.cs   ← (currentKB, maxKB) → 0..1 progress bar value
```

---

## Build from Source

### Prerequisites

- Windows 10 / 11 (x64)
- [.NET SDK 10](https://dotnet.microsoft.com/download) (the project targets `net10.0-windows`; .NET 9 will not build it).

### Debug build (for development)

```powershell
dotnet build src\KSDR\KSDR.csproj -c Debug
# OR just:
run_ksdr.bat
```

Debug output: `src\KSDR\bin\Debug\net10.0-windows\KSDR.exe`

### Release (single self-contained EXE)

```powershell
build_deploy.bat
```

What it does:

1. `dotnet publish -c Release -r win-x64 --self-contained true` (single-file, native libs bundled).
2. Zips the publish folder into `KSDR_v1.0.zip` ready for distribution.

Release output: `src\KSDR\bin\Release\publish\KSDR.exe` (one file, no runtime dependency).

---

## Logs & Troubleshooting

KSDR writes a rolling log per session to:

```
%LOCALAPPDATA%\KSDR\logs\KSDR_<yyyyMMdd_HHmmss>.log
```

It keeps the 5 most recent files; older ones rotate out automatically.

Quick view of the latest log:

```bash
view_logs.bat
```

What the log captures:

- Startup environment (OS, .NET version, generated HWID).
- Image load events (path, format).
- Segmentation outcomes (face count, signature contour metrics, sizes).
- Compression stats (final KB / quality / target).
- Every exception with full stack trace (including `AppDomain` / `Dispatcher` / `Task` unhandled handlers).

**Common issues:**

| Symptom | Cause / Fix |
|---|---|
| "Face detected" but the crop is a tiny patch of skin/fabric | Source image is very low-res or face is occluded. Try a clearer scan. |
| "Signature detected: ✗" | The bottom 60 % of the page has no wide-and-short dark contour matching the heuristics. App falls back to using the full image resized to the signature preset. Re-scan with the signature clearly written in the lower half. |
| Output KB is way under the cap | Source is small/simple enough that even quality 95 fits — that's a good thing, no action needed. |
| Output is exactly at the *(cap − 2 KB)* boundary | Designed safety margin so that the file is always strictly below the portal's hard limit. |
| App crashes on launch | Check the latest log in `%LOCALAPPDATA%\KSDR\logs\`. The most common cause is the `haarcascade_frontalface_default.xml` being missing from the EXE folder. |

---

## Licensing (Trial + Activation)

KSDR ships with a built-in **15-day OR 30-image trial**, whichever ends first.

- On first launch, the app generates a 16-char SHA-256-derived HWID from `Win32_Processor.ProcessorId` + `Win32_BaseBoard.SerialNumber`.
- Trial state is stored at `%LOCALAPPDATA%\KSDR\license.dat` (plain JSON — tampering simply resets it; the *activation* path uses AES so license keys are not forgeable).
- Click **⚙ License** → shows the HWID. Send that HWID to the vendor.
- Vendor runs `LicenseService.GenerateLicenseKey(hwid)` (AES-CBC with the embedded key) → returns a `KSDR-XXXXXXXXXXXXXXXXXXXX` key.
- Paste the key in the dialog → click ACTIVATE → restart. Licensed permanently to that hardware.

> If you are forking this project for your own product, **change the AES `Key` / `Iv` constants** in `LicenseService.cs` (they are intentionally trivial in the open-source version).

---

## Privacy & Offline Guarantee

- No HTTP / HTTPS calls of any kind are made by the app.
- The only file I/O outside `%TEMP%` is the rolling log (`%LOCALAPPDATA%\KSDR\logs\`) and the license file (`%LOCALAPPDATA%\KSDR\license.dat`).
- Preview images are written to `%TEMP%` only for WPF's `Image` control to display; they remain there until Windows cleans up the temp folder.
- Output `Photo_*.jpg` / `Sign_*.jpg` files are written **only** to the folder the operator picks in the SAVE dialog.

The app can run on a fully air-gapped machine.

---

## Tech Stack

- **Runtime**: .NET 10 (`net10.0-windows`)
- **UI**: WPF (MVVM, custom dark theme styled in `App.xaml`)
- **Computer Vision**: [OpenCvSharp4.Windows](https://github.com/shimat/opencvsharp) 4.10
- **Imaging / Compression**: [SixLabors.ImageSharp](https://github.com/SixLabors/ImageSharp) 3.1
- **Dependency Injection**: `Microsoft.Extensions.DependencyInjection`
- **Hardware ID**: `System.Management` WMI (`Win32_Processor`, `Win32_BaseBoard`)
- **Crypto**: `System.Security.Cryptography` AES-CBC + SHA-256

---

## Roadmap

- [ ] Manual crop adjustment (drag handles on the preview) for edge cases where auto-segmentation is off.
- [ ] Background-clean / white-fill for passport-style portraits.
- [ ] Batch mode (drop a folder, get one zip of all outputs).
- [ ] Watermark / portal-name overlay (optional).
- [ ] Custom preset editor inside the UI (currently requires editing `PresetManager.cs`).
- [ ] Localised UI strings (English / Hindi switch).

---

## License

Proprietary — © 2026 KSDR. All rights reserved.
This repository contains the source for a commercial product distributed under per-machine activation. See [Licensing](#licensing-trial--activation) for activation details.
