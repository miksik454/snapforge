# SnapForge

A ShareX-inspired screenshot tool for Windows with a built-in annotation editor and OCR — written in C# / WPF / .NET 8.

> Quick capture, fast annotations, and one-shot OCR — all without uploading anything to the cloud.

## Features

### Capture
- **Region** — drag-to-select with a live size readout, dimmed surroundings, and an Esc/right-click escape hatch
- **Window** — click-to-pick the foreground window
- **Active monitor** — capture only the screen the cursor is on
- **All monitors** — capture the entire virtual desktop with multi-DPI support
- **Repeat last region** — re-capture the most recent region without re-selecting

### Annotation editor
- Rectangle, ellipse, arrow, line, freehand pen, highlighter
- Text labels with adjustable color and weight
- Numbered "counter" markers (auto-incrementing)
- Blur / pixelate over sensitive areas
- Crop
- Undo / redo (Ctrl+Z / Ctrl+Y)

### OCR
- Powered by `Windows.Media.Ocr` (built into Windows 10+)
- Picks up the system OCR language packs you have installed (Russian, English, etc.)
- Result is automatically copied to the clipboard

### Post-capture pipeline
Each capture flows through a configurable, ordered pipeline:

1. Open in editor (optional)
2. Save to disk (PNG/JPEG/BMP, configurable filename template)
3. Copy image to clipboard
4. Copy file path to clipboard
5. Run OCR → copy text
6. Play shutter sound
7. Show toast notification

Steps are isolated: a failure in one step (e.g. OCR engine unavailable) does not abort the rest.

### Filename templating
ShareX-style tokens, plus a few extras:

| Token | Meaning |
| ----- | ------- |
| `{date}` / `{date:yyyy-MM-dd}` | Local capture date |
| `{time}` / `{time:HHmmss}` | Local capture time |
| `{datetime}` | Combined local timestamp |
| `{counter}` / `{counter:0000}` | Persistent capture counter |
| `{mode}` | Capture mode (`Region`, `Window`, …) |
| `{window}` | Foreground window title (sanitised) |
| `{process}` | Foreground process name |
| `{width}` / `{height}` | Capture dimensions |
| `{user}` / `{machine}` | Environment user / hostname |
| `{guid}` | Random GUID |

Default template: `{date}_{time}_{counter:0000}` → `2026-05-01_143045_0042.png`.

### Global hotkeys
Defaults (configurable in **Settings**):

| Hotkey | Action |
| ------ | ------ |
| `Print Screen` | Region |
| `Alt + Print Screen` | Active monitor |
| `Ctrl + Print Screen` | All monitors |
| `Ctrl + Shift + Print Screen` | Window |
| `Win + Shift + R` | Repeat last region |

### System tray
- Quick-access menu for every capture mode
- Single-click = region capture
- Settings + Exit

## Architecture

```
src/
├── SnapForge.Core/        Cross-platform business logic (no Win32 deps)
│   ├── Capture/           IScreenCaptureService, CaptureRequest, CaptureResult, MonitorInfo, …
│   ├── FileNaming/        FileNameTemplate, FileNameContext, UniquePathResolver
│   ├── Imaging/           IImageEncoder, IClipboardService
│   ├── Ocr/               IOcrService
│   ├── PostCapture/       PostCapturePipeline, IFileSystem, INotificationService, IAnnotationEditor
│   │   └── Annotations/   AnnotationDocument, Annotation records, CounterAllocator
│   └── Settings/          SnapForgeSettings, JsonSettingsStore, HotkeyBinding
├── SnapForge/             WPF host (Windows-only)
│   ├── Hotkeys/           HotkeyManager (RegisterHotKey)
│   ├── Interop/           NativeMethods (P/Invoke), MonitorEnumerator, WindowEnumerator
│   ├── Resources/         WPF themes
│   ├── Services/          Win32CaptureService, WicImageEncoder, WpfClipboardService,
│   │                      WindowsOcrService, TrayNotificationService, CaptureCoordinator
│   ├── Tray/              TrayHost
│   └── Views/             RegionSelectionWindow, AnnotationEditorWindow, SettingsWindow
└── tests/
    └── SnapForge.Core.Tests/  43 xUnit tests w/ FluentAssertions
```

The core library is **fully testable on Linux** — Windows-specific code lives only in the `SnapForge` WPF project.

## Building

### Requirements
- Windows 10 1809+ or Windows 11
- .NET 8 SDK

### Linux / CI build of the Core library + tests
```bash
dotnet test tests/SnapForge.Core.Tests/SnapForge.Core.Tests.csproj -c Release
```

### Windows build of the WPF app
```powershell
dotnet build SnapForge.sln -c Release
dotnet run --project src/SnapForge/SnapForge.csproj -c Release
```

### Producing a single-file release
```powershell
dotnet publish src/SnapForge/SnapForge.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

CI builds both self-contained and framework-dependent artifacts; see `.github/workflows/ci.yml`.

### Building the installer locally
The installer is an [Inno Setup](https://jrsoftware.org/isinfo.php) bundle compiled from `installer/snapforge.iss`. With Inno Setup 6 installed:

```powershell
dotnet publish src/SnapForge/SnapForge.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish\win-x64
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" /DAppVersion=0.1.0 /DSourceDir=publish\win-x64 installer\snapforge.iss
```

`SnapForge-Setup-0.1.0.exe` lands in `artifacts\`. CI publishes the installer and a portable `.zip` to **GitHub Releases** whenever a `v*` tag is pushed (see `.github/workflows/release.yml`).

## Installing

Grab the latest installer from [Releases](https://github.com/miksik454/snapforge/releases):

- **`SnapForge-Setup-X.Y.Z.exe`** — recommended. Adds Start Menu shortcuts, an uninstaller, and an optional "launch at sign-in" checkbox.
- **`SnapForge-X.Y.Z-portable.zip`** — extract anywhere and run `SnapForge.exe`.

Both bundles are self-contained — no separate .NET install is required. Windows 10 1809+ / Windows 11, x64.

## Configuration

Settings live in `%APPDATA%\SnapForge\settings.json` and can be edited directly or via the in-app **Settings** dialog.

Example:

```json
{
  "outputDirectory": null,
  "fileNameTemplate": "{date}_{time}_{counter:0000}",
  "imageFormat": "Png",
  "jpegQuality": 92,
  "includeCursor": false,
  "ocrLanguageTag": "ru-RU",
  "postCapturePipeline": [
    "OpenInEditor",
    "SaveToDisk",
    "CopyImageToClipboard",
    "ShowNotification"
  ],
  "hotkeys": [
    { "mode": "Region", "modifiers": "None", "virtualKey": 44 },
    { "mode": "Window", "modifiers": "Control,Shift", "virtualKey": 44 }
  ]
}
```

`outputDirectory: null` ⇒ default `%USERPROFILE%\Pictures\SnapForge`.

## License

[MIT](LICENSE).
