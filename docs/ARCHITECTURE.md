# 架构与模块边界（ARCHITECTURE）

本文档说明 `QR Tool (qrcode-cf35)` 的进程生命周期、模块职责、编解码管线以及 `.NET Compact Framework 3.5` 平台边界。

---

## 1. 进程与双窗体生命周期

`.NET Compact Framework 3.5` 不允许在同一进程中多次调用 `Application.Run`，否则第二次切换窗体时会直接触发消息泵退出。

因此 [Program.cs](../QRCode/Program.cs) 采用**双窗体常驻 + 单锚窗体**模型：
1. 启动时先调用 `AppSettings.LoadOrCreate()` 恢复配置，并初始化 `I18n.Current`；
2. 创建 `GenInstance`（生成）与 `DecInstance`（解析）两个窗体实例；
3. 根据 `AppSettings.LastForm`（`"gen"` 或 `"dec"`）选定初始启动窗体并仅执行一次 `Application.Run(start)`；
4. 模式切换只调用目标窗体 `Show()` 与当前窗体 `Hide()`，并同步持久化 `LastForm`；
5. `Program.ExitRequested` 标志区分“用户显式退出”与普通关闭事件，避免在 PC 或 WM 上误关窗口导致进程异常终止。

---

## 2. 模块职责与依赖分层

```text
+-------------------------------------------------------------------+
| UI 层（WinForms / CF 3.5）                                        |
|  Program.cs  |  GenForm.cs  |  DecForm.cs  |  ImageBox.cs         |
+-------------------------------------------------------------------+
                                  |
                                  v
+-------------------------------------------------------------------+
| 核心服务与基础层（无窗体控件依赖，便于宿主机 .NET 3.5 直接测试）  |
|  BarcodeService.cs | StorageGuard.cs | DiagLog.cs | AppState.cs   |
|  AppSettings.cs    | AppPaths.cs     | Json.cs    | I18n.cs       |
|  UrlHelper.cs      | (ZXing.Net CF 3.5)                           |
+-------------------------------------------------------------------+
                                  |
                                  v
+-------------------------------------------------------------------+
| 可选平台扩展（按需 JIT 隔离）                                     |
|  Microsoft.WindowsMobile.Forms.CameraCaptureDialog (DecForm.DoScan)|
+-------------------------------------------------------------------+
```

### 各模块说明
- **[Program.cs](../QRCode/Program.cs)**：入口、双窗体常驻实例管理与统一退出协调。
- **[GenForm.cs](../QRCode/GenForm.cs)**：13 种码制选择、文本输入、调用 ZXing 编码并绘制预览、导出 PNG。
- **[DecForm.cs](../QRCode/DecForm.cs)**：图库选图、摄像头捕获、等比降采样、两段式异步解码、结果展示、URL 跳转提示与文本导出。
- **[ImageBox.cs](../QRCode/ImageBox.cs)**：自绘图像控件，支持 `Normal` / `CenterImage` / `Zoom` / `Stretch` 与灰边框，避免 CF 原生 `PictureBox` 在缩放与边框上的局限。
- **[FilePickerForm.cs](../QRCode/FilePickerForm.cs)**：零 `commdlg.dll` 依赖的内置目录浏览器（支持触屏与 D-Pad / 方向键），在 WM5 Standard (Smartphone) 或缺少 `\Windows\commdlg.dll` 的精简 WinCE 5.0 ROM 上自动替代系统 `OpenFileDialog`。
- **[SmokeRunner.cs](../QRCode/SmokeRunner.cs)**：无头自测入口（`QRCode.exe --smoke-roundtrip <out_dir>`），在真机/模拟器或宿主机上验证生成、PNG 落盘、降采样、两段式解码与配置断电恢复闭环。
- **[BarcodeService.cs](../QRCode/BarcodeService.cs)**：无 UI 依赖的条码编解码与降采样引擎（13 种格式编码、`LockBits` 位图转换、`LoadDownsampled`、`DecodeTwoStage`）。
- **[StorageGuard.cs](../QRCode/StorageGuard.cs)**：断电安全原子文本写入（`.tmp` → `Flush` → `.bak` 备份 → 替换 → 删 `.bak`）、位图安全落盘与写前磁盘空间预检（P/Invoke `GetDiskFreeSpaceExW` 兼容 WinCE `coredll.dll` 与桌面 `kernel32.dll`）。
- **[DiagLog.cs](../QRCode/DiagLog.cs)**：128 KiB 封顶有界诊断日志（Debug 自动开启，Release 通过 `--diag-log` 按需开启，落盘至 `\Temp\qrcode-debug.log` 或 `%TEMP%\qrcode-debug.log`）。
- **[AppState.cs](../QRCode/AppState.cs)**：内存中运行时位图持有者（`GeneratedBitmap`、`LoadedBitmap`），负责在加载新图前释放旧图与退出时统一回收，并将可持久化字段转发至 `AppSettings.Current`。
- **[AppSettings.cs](../QRCode/AppSettings.cs)** / **[Json.cs](../QRCode/Json.cs)** / **[AppPaths.cs](../QRCode/AppPaths.cs)**：无外部依赖的轻量 JSON 配置读写，输出与配置统一落在 `<Personal>\QRCode\`（WM 为 `\My Documents\QRCode\`，PC 为用户文档目录，失败回退至 exe 同目录）。
- **[I18n.cs](../QRCode/I18n.cs)**：中/英双语内存词典，按系统区域默认探测，切换时通过 `LanguageChanged` 事件刷新双窗体。
- **[UrlHelper.cs](../QRCode/UrlHelper.cs)**：无空白校验、协议头与 `www.` 识别、常见 TLD 白名单裸域名识别、自动补全 `http://` 以及 WM IE Mobile / 桌面 `ProcessStartInfo` 浏览器拉起。

---

## 3. 编解码与内存控制管线

### 3.1 生成管线（`GenForm`）
1. 根据选定 `BarcodeFormat` 区分 2D（QR / Data Matrix / Aztec / PDF417）与 1D 码制，并读取 `ImageBox.GetInnerSize()` 计算目标宽高；
2. 2D 码使用 `QrCodeEncodingOptions`（`UTF-8`、`Margin = 1`、正方形边长）；1D 码使用 `EncodingOptions`（高度限幅 `<= 90`、`Margin = 4`）；
3. `BarcodeWriterGeneric.Encode(text)` 生成 `BitMatrix`，通过 `Bitmap.LockBits` 一次性拷贝到 `Format24bppRgb` 位图（避免逐像素 `SetPixel` 在 CF 上的性能灾难）。

### 3.2 解码管线（`DecForm`）
1. **摄像头源头限流**：`DoScan()` 将 `CameraCaptureDialog.StillQuality` 设为 `Low`、分辨率锁定 `640×480`，防止真机默认 5MP 拍照造成数分钟保存卡顿与 32 MB Slot-0 OOM。
2. **大图降采样**：`LoadDownsampled(path, 800)` 将最长边超过 `800px` 的图片等比缩小后释放原图，压低 ZXing 像素扫描与内存占用。
3. **两段式解码**：通过 `BeginInvoke` 让预览图先刷新到屏幕，再执行快路径（`AutoRotate = false`、`TryHarder = false`），仅在未识别时回退严格模式（`AutoRotate = true`、`TryHarder = true`），兼顾识别率与常见场景响应速度。

---

## 4. 平台与兼容性边界

- **可选 WM6 程序集隔离**：`Microsoft.WindowsMobile.Forms` 仅在 `DecForm.DoScan()` 内部直接引用，并由 `Scan()` 外层 `try/catch` 捕获异常；在无该程序集的纯 WinCE 5.0 或桌面环境中，程序可正常启动并使用生成与图库解析功能。
- **自适应 DPI、横屏分栏与窄屏适配**：窗体构造时使用 `Screen.PrimaryScreen.WorkingArea`（自动扣除顶部状态栏），控件位置与高度全部在 `RelayoutControls()` 中按 `ClientSize` 和 `DpiX / 96f` 计算；当 `cw > ch * 1.15`（如 `480×272`、`320×240`、`800×480` 横屏）自动切换左右分栏；在 `cw <= 240` 的 `131 DPI` 窄屏（WM5 Standard QVGA）下自动对缩放因子封顶，防止控件溢出。
