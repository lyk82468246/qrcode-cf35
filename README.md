# QR Tool (`qrcode-cf35`)

[English](README.en.md) | **简体中文**

一款面向 **Windows Mobile 6 Professional** / **.NET Compact Framework 3.5** 的轻量二维码与一维码工具，支持 13 种码制生成、图库图片解析与设备摄像头拍照扫码，并兼顾 Windows Mobile 5.0 / Windows CE 5.0 向下兼容。

---

## 核心特性

- **13 种码制生成**：QR Code、Data Matrix、Aztec、PDF417、Code 128、Code 39、Code 93、Codabar、ITF、EAN-13、EAN-8、UPC-A、UPC-E；生成结果可一键保存为 PNG。
- **图库解析 + 摄像头扫码**：支持从本地图片解析或直接调用 WM6 设备摄像头拍照识别；识别结果可保存为 UTF-8 文本。
- **双窗体软键交互**：生成 / 解析双窗体常驻，左软键菜单互切、保存与切换语言，右软键直达“生成” / “扫码”。
- **双语即时切换**：内置简体中文与英文，启动按系统区域自动匹配，菜单内可实时切换并持久化。
- **持久化配置**：语言、上次窗体、上次输入、上次格式、上次文件与解析结果自动写入 `<My Documents>\QRCode\config.json`。
- **智能 URL 识别**：识别结果若为链接（含 `http(s)://`、`ftp://`、`www.` 及常见 TLD 裸域名），自动弹窗询问是否在浏览器中打开并按需补全 `http://`。
- **针对复古掌机的内存与性能调优**：
  - 摄像头分辨率锁定 VGA (`640×480`) + `StillQuality.Low`，避免默认 5MP 导致的长时间保存卡死与 OOM；
  - 图片解码前自动按最长边 `<= 800px` 等比缩放；
  - 解码采用两段式（快路径无旋转/关闭 `TryHarder` → 未命中再走严格回退），显著缩短常见场景等待时间；
  - 按 `WorkingArea` 与 `DpiX / 96f` 动态排布，适配 QVGA / VGA / WVGA 竖屏、`480×272` 等横屏左右分栏及 `131 DPI` 窄屏；缺少 `commdlg.dll` 时自动回退内置文件浏览器；
  - 配置采用 `.tmp` → `.bak` 原子落盘与损坏自动恢复，写图/写文本前预检剩余存储空间，支持 `--diag-log` 128 KiB 有界日志与 `--smoke-roundtrip` 自测。

---

## 平台兼容矩阵

| 目标平台 | 运行时要求 | 生成 / 图库解析 | 摄像头扫码 | 备注 |
| :--- | :--- | :--- | :--- | :--- |
| **Windows Mobile 6.0 / 6.1 / 6.5 Professional** | `.NET CF 3.5` | 完整支持 | 支持（`CameraCaptureDialog`） | 主力目标平台，CAB 与绿色包均适用 |
| **Windows Mobile 5.0 Pocket PC** | `.NET CF 3.5` | 支持 | 视 ROM 组件情况 | CAB `OSVersionMin=5.00` 可直接安装 |
| **Windows CE 5.0** | `.NET CF 3.5` | 支持 | 不可用（优雅报错，不影响启动） | 摄像头程序集隔离在独立方法按需加载 |

---

## 安装与使用

1. 从 [Releases](https://github.com/lyk82468246/qrcode-cf35/releases) 下载 `QRCode-CAB.cab`（或绿色便携 `.zip`）。
2. 通过 ActiveSync / Windows Mobile Device Center / 存储卡拷贝到设备。
3. 在设备上点击 CAB 完成安装，随后在 **开始菜单 → QRCode** 启动；绿色包解压后直接运行 `QRCode.exe`（需与 `zxing.ce3.5.dll` 同目录）。

输出图片（`qr_*.png`）、导出文本（`decoded_*.txt`）与配置文件（`config.json`）默认保存在 `<My Documents>\QRCode\`。

---

## 从源码构建与校验

环境要求：**Visual Studio 2008** + **Windows Mobile 6 Professional SDK** + **Python 3**（用于静态审计）。第三方依赖 `zxing.ce3.5.dll`（ZXing.Net `0.16.11.0` CF 3.5 编译版）已随源码位于 `QRCode/lib/`。

```powershell
# 1. 运行仓库静态合规审计（工程格式、文件引用、i18n 键对齐、CF 3.5 红线、文档链接）
python scripts\audit_repo.py

# 2. 运行宿主机 .NET 3.5 核心回归测试（覆盖全部 13 种码制编解码与断电恢复）
.\scripts\test_host.ps1

# 3. 使用 VS2008 正式编译 Release（含可选 CAB 构建与发布校验）
.\scripts\build.ps1 -Configuration Release -BuildCab

# 4. 打包 CAB + 绿色便携 ZIP + SHA256SUMS.txt（输出至 dist\）
.\scripts\build.ps1 -Configuration Release -BuildCab -PackageRelease
```

也可以直接用 Visual Studio 2008 打开 `QRCode.sln`，选择 **Release** 配置构建。更多构建、打包与校验细节见 [docs/BUILDING.md](docs/BUILDING.md)。

---

## 文档导航

| 文档 | 内容摘要 |
| :--- | :--- |
| [docs/README.md](docs/README.md) | 文档索引与维护规范 |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | 双窗体生命周期、状态与持久化流、编解码管线与平台边界 |
| [docs/BUILDING.md](docs/BUILDING.md) | VS2008 / WM6 SDK 编译、CAB 打包与校验流程 |
| [docs/TESTING.md](docs/TESTING.md) | 静态审计、宿主机回归测试与真机/模拟器验收清单 |
| [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md) | 构建、Smart Minimize、OOM、摄像头与 RAPI 排坑手册 |
| [AGENTS.md](AGENTS.md) | 面向贡献者与 AI Agent 的硬性工程红线契约 |
| [THIRD_PARTY.md](THIRD_PARTY.md) | 第三方组件版本与开源许可证清单 |

---

## 致谢与许可证

- 原创代码基于 [MIT License](LICENSE) 开源；随包分发的 `ZXing.Net` 遵循 Apache License 2.0，详见 [THIRD_PARTY.md](THIRD_PARTY.md)。
- 致谢 [ZXing.Net](https://github.com/micjahn/ZXing.Net)（条码编解码核心）与 [lyk82468246/localsend-winforms](https://github.com/lyk82468246/localsend-winforms)（`.NET CF` i18n / 配置 / 文件对话框实践参考）。
