# QR Tool (`qrcode-cf35`)

**English** | [简体中文](README.md)

A lightweight QR code and 1D barcode utility for **Windows Mobile 6 Professional** / **.NET Compact Framework 3.5**, supporting 13 barcode formats, local image decoding, and device camera capture, with downward compatibility for Windows Mobile 5.0 and Windows CE 5.0.

---

## Features

- **Generate 13 formats**: QR Code, Data Matrix, Aztec, PDF417, Code 128, Code 39, Code 93, Codabar, ITF, EAN-13, EAN-8, UPC-A, and UPC-E; save generated codes as PNG.
- **Decode from gallery or camera**: open local images or invoke the device still camera directly; export decoded text as UTF-8 `.txt`.
- **Two-form softkey UX**: resident Generate / Decode forms; Left Softkey menu switches modes, saves output, and switches language; Right Softkey triggers `Generate` / `Scan` directly.
- **Bilingual UI (English / Chinese)**: auto-detected from system locale on first launch and switchable live from the menu.
- **Persistent state**: language, active form, last input text, last barcode format, last image path, and last decoded result are saved to `<My Documents>\QRCode\config.json`.
- **URL detection**: prompts to open decoded links in the browser (`http://`, `https://`, `ftp://`, `www.`, and common-TLD bare domains, auto-prepending `http://` when omitted).
- **Retro-device tuning**:
  - Camera capture is pinned to VGA (`640x480`) and `StillQuality.Low` to avoid 5MP OOMs and multi-minute save stalls;
  - Loaded images are downsampled to `<= 800px` on the longest side before ZXing decoding;
  - Two-stage decoding (fast path without rotation / `TryHarder`, falling back to strict mode only on miss);
  - Adaptive layout using `Screen.PrimaryScreen.WorkingArea` and `DpiX / 96f` across portrait QVGA/VGA/WVGA, landscape split-pane (`480x272`, `320x240`, `800x480`), and `131 DPI` narrow screens, with a built-in `commdlg.dll`-free file picker fallback;
  - Power-loss-safe atomic config writes (`.tmp` → `.bak` recovery), pre-write free-space checks, opt-in 128 KiB bounded `--diag-log`, and headless `--smoke-roundtrip` self-test.

---

## Platform Compatibility Matrix

| Target Platform | Runtime | Generate & Gallery Decode | Camera Scan | Notes |
| :--- | :--- | :--- | :--- | :--- |
| **Windows Mobile 6.0 / 6.1 / 6.5 Professional** | `.NET CF 3.5` | Full | Supported (`CameraCaptureDialog`) | Primary target; CAB and portable ZIP supported |
| **Windows Mobile 5.0 Pocket PC** | `.NET CF 3.5` | Supported | Depends on ROM | CAB `OSVersionMin=5.00` installs cleanly |
| **Windows CE 5.0** | `.NET CF 3.5` | Supported | Unavailable (graceful error, app launches normally) | Camera assembly reference is isolated in a lazily-JITted method |

---

## Install

1. Download the latest `QRCode-CAB.cab` (or portable `.zip`) from [Releases](https://github.com/lyk82468246/qrcode-cf35/releases).
2. Copy to the device via ActiveSync, Windows Mobile Device Center, or SD card.
3. Tap the CAB on the device to install, then launch **Start Menu → QRCode**; or extract the portable ZIP and run `QRCode.exe` next to `zxing.ce3.5.dll`.

Saved images (`qr_*.png`), exported text (`decoded_*.txt`), and settings (`config.json`) are stored in `<My Documents>\QRCode\`.

---

## Build & Verify

Requirements: **Visual Studio 2008**, **Windows Mobile 6 Professional SDK**, and **Python 3** (for static repository checks). `zxing.ce3.5.dll` (ZXing.Net `0.16.11.0` CF 3.5 build) is bundled under `QRCode/lib/`.

```powershell
# 1. Run static repository compliance audit
python scripts\audit_repo.py

# 2. Run desktop .NET 3.5 host regression tests (all 13 barcode formats + settings recovery)
.\scripts\test_host.ps1

# 3. Build Release and CAB via VS2008
.\scripts\build.ps1 -Configuration Release -BuildCab

# 4. Package CAB + portable ZIP + SHA256SUMS.txt into dist\
.\scripts\build.ps1 -Configuration Release -BuildCab -PackageRelease
```

Alternatively, open `QRCode.sln` in Visual Studio 2008 and build the **Release** configuration. See [docs/BUILDING.md](docs/BUILDING.md) for details.

---

## Documentation

| Document | Summary |
| :--- | :--- |
| [docs/README.md](docs/README.md) | Documentation index and maintenance rules |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Form lifecycle, state/persistence flow, barcode pipeline, and boundaries |
| [docs/BUILDING.md](docs/BUILDING.md) | VS2008 / WM6 SDK build, CAB packaging, and payload verification |
| [docs/TESTING.md](docs/TESTING.md) | Static audit, host regression testing, and device verification checklist |
| [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md) | Build, Smart Minimize, OOM, camera, and WMDC/RAPI troubleshooting |
| [AGENTS.md](AGENTS.md) | Engineering red lines and contract for contributors and AI agents |
| [THIRD_PARTY.md](THIRD_PARTY.md) | Bundled third-party components and license notices |

---

## Credits & License

- Original source code is licensed under the [MIT License](LICENSE). Bundled `ZXing.Net` is licensed under Apache License 2.0; see [THIRD_PARTY.md](THIRD_PARTY.md).
- Credits: [ZXing.Net](https://github.com/micjahn/ZXing.Net) for barcode encoding/decoding, and [lyk82468246/localsend-winforms](https://github.com/lyk82468246/localsend-winforms) for `.NET CF` i18n, settings, and file-dialog patterns.
