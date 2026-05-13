# QR Tool (qrcode-cf35)

一款面向 **Windows Mobile 6 Professional** / **.NET Compact Framework 3.5** 的二维码 / 一维码工具，支持生成、从图片解析、调用摄像头扫码。

A QR / barcode utility for **Windows Mobile 6 Professional** / **.NET Compact Framework 3.5**. Supports generating codes, decoding from local images, and capturing via the device camera.

---

## 中文

### 功能

- **生成** 13 种格式：QR、Data Matrix、Aztec、PDF417、Code128、Code39、Code93、Codabar、ITF、EAN-13、EAN-8、UPC-A、UPC-E
- **解析**：从图库选图，或直接调起设备摄像头扫码
- **双窗体**：生成 / 解析独立窗体，左软键互切，右软键直达"生成"/"扫码"
- **双语**：中 / 英文按系统区域自动选择默认值，菜单可手动切换
- **持久化**：语言、上次窗体、上次输入、上次格式、上次文件、解析结果，全部写入 `<My Documents>\QRCode\config.json`
- **URL 跳转**：解析结果若为链接，弹窗询问是否在浏览器打开；自动补 `http://`，TLD 白名单识别裸域名（如 `github.com/foo`）
- **多分辨率 / DPI 自适应**：QVGA / VGA / WVGA 真机均布满工作区，系统状态栏保留
- **解码性能**：图片自动按最长边 ≤ 800px 缩放再喂给 ZXing；扫码采用两段式（快速 → 严格回退），避免在常见场景白等几分钟
- **摄像头**：扫码时把相机分辨率钉到 VGA、JPEG 质量设为 Low，从源头避免 5M 大图导致的 OOM 与漫长保存

### 系统要求

- Windows Mobile 6 Professional 设备
- 已安装 .NET Compact Framework 3.5
- 触屏 + 摄像头（扫码功能）

### 安装

1. 从 [Releases](https://github.com/lyk82468246/qrcode-cf35/releases) 下载最新的 `QRCode-CAB.CAB`
2. 通过 ActiveSync / Windows Mobile Device Center / 存储卡 拷贝到设备
3. 在设备上点击 CAB 文件，按提示完成安装
4. 开始菜单 → QRCode

### 编译

- Visual Studio 2008
- Windows Mobile 6 Professional SDK
- 第三方依赖：[ZXing.Net](https://github.com/micjahn/ZXing.Net) 的 CF 3.5 编译产物 `zxing.ce3.5.dll`（已随源码放在 `QRCode/lib/`）

打开 `QRCode.sln`，选择 **Release** 配置编译；CAB 包由 `QRCode-CAB` 子项目生成。

### 致谢

- [ZXing.Net](https://github.com/micjahn/ZXing.Net) — 条码读写核心库
- [lyk82468246/localsend-winforms](https://github.com/lyk82468246/localsend-winforms) — i18n / 配置 / 文件对话框的写法借鉴

---

## English

### Features

- **Generate** 13 formats: QR, Data Matrix, Aztec, PDF417, Code128, Code39, Code93, Codabar, ITF, EAN-13, EAN-8, UPC-A, UPC-E
- **Decode** from gallery images or the device camera (still capture)
- **Two switchable forms** (Generate / Decode); LSK first item swaps modes, RSK is a direct action (`Generate` / `Scan`)
- **Bilingual** (English / Chinese); defaults from system locale, switchable from the menu
- **Persistent config**: language, last form, last input, last format, last file, last decoded result — all stored in `<My Documents>\QRCode\config.json`
- **URL detection**: when the decoded content looks like a URL, a prompt offers to open it in the browser; missing schemes are auto-prepended with `http://`, and a TLD allow-list recognizes bare domains (e.g. `github.com/foo`)
- **Adaptive layout**: QVGA / VGA / WVGA devices all fill the working area; the system status bar is preserved
- **Decode performance**: loaded bitmaps are downsampled so the longest side is ≤ 800px before being passed to ZXing; the decoder runs fast-path first (no rotation, no `TryHarder`) and falls back to strict mode only on miss — avoiding multi-minute waits on common cases
- **Camera**: the still-capture dialog is pinned to VGA resolution and `StillQuality.Low` to prevent the 5MP-default OOM and the multi-minute save stalls

### Requirements

- Windows Mobile 6 Professional device
- .NET Compact Framework 3.5
- Touchscreen + camera (for the scan feature)

### Install

1. Grab the latest `QRCode-CAB.CAB` from [Releases](https://github.com/lyk82468246/qrcode-cf35/releases)
2. Copy to the device via ActiveSync / Windows Mobile Device Center / SD card
3. Tap the CAB on the device and follow the wizard
4. Start menu → QRCode

### Build

- Visual Studio 2008
- Windows Mobile 6 Professional SDK
- Third-party dependency: [ZXing.Net](https://github.com/micjahn/ZXing.Net)'s CF 3.5 build (`zxing.ce3.5.dll`, bundled under `QRCode/lib/`)

Open `QRCode.sln`, build the **Release** configuration; the CAB is produced by the `QRCode-CAB` sub-project.

### Credits

- [ZXing.Net](https://github.com/micjahn/ZXing.Net) — barcode encode / decode core
- [lyk82468246/localsend-winforms](https://github.com/lyk82468246/localsend-winforms) — reference for i18n / settings / file-dialog patterns on .NET CF
