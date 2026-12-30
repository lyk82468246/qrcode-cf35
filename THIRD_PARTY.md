# Third-Party Components and Notices

This document records the third-party libraries bundled with or referenced by **QR Tool (`qrcode-cf35`)**.

## Bundled Binaries

| Component | Path | Version | License | Upstream |
| :--- | :--- | :--- | :--- | :--- |
| **ZXing.Net** (`.NET Compact Framework 3.5` build) | `QRCode/lib/zxing.ce3.5.dll` | `0.16.11.0` | Apache License 2.0 | <https://github.com/micjahn/ZXing.Net> |

### ZXing.Net License Summary
- Copyright 2012 ZXing.Net authors (derived from ZXing, Copyright 2008 ZXing authors).
- Licensed under the **Apache License, Version 2.0** (<https://www.apache.org/licenses/LICENSE-2.0>).
- Distributed alongside `QRCode.exe` in both CAB installers and portable ZIP packages. Any redistribution of built binaries must preserve this notice and the Apache-2.0 attribution.

## Platform SDK References (Not Redistributed)

| Assembly | Source | Notes |
| :--- | :--- | :--- |
| `Microsoft.WindowsMobile.Forms.dll` | Windows Mobile 6 Professional SDK | Referenced with `Private=False`; present in ROM on Windows Mobile 6 Professional devices (`CameraCaptureDialog`). Must remain isolated in a lazily-JITted method so devices without this assembly do not fail at startup. |

## Design & Pattern Credits

- [lyk82468246/localsend-winforms](https://github.com/lyk82468246/localsend-winforms) — inspiration for lightweight `.NET CF` i18n, minimal JSON settings persistence, and single-pattern `OpenFileDialog` filter handling.
