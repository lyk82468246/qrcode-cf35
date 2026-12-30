# QRCode (`qrcode-cf35`) Agent & Engineering Guidelines

本文件是 `qrcode-cf35` 仓库的稳定工程契约。所有维护者与 AI Agent 在本仓库内修改代码、工程文件、脚本或文档时，必须遵守以下红线与纪律。

## 1. 项目定位与目标平台

- **项目**：`QR Tool (qrcode-cf35)` — 面向 **Windows Mobile 6 Professional** / **.NET Compact Framework 3.5** 的二维码与一维码工具（生成、图库解析、摄像头扫码），并向下兼顾 Windows Mobile 5.0 / Windows CE 5.0（无摄像头与无 `commdlg.dll` 时优雅降级）。
- **许可证**：原创代码采用 [LICENSE](LICENSE)（MIT）；随仓库分发的 `QRCode/lib/zxing.ce3.5.dll` 遵循 Apache License 2.0（见 [THIRD_PARTY.md](THIRD_PARTY.md)）。
- **权威工具链**：Visual Studio 2008（C# 3.0 编译器）+ Windows Mobile 6 Professional SDK + `.NET Compact Framework 3.5`。不要用现代 C# 语法或 .NET 4+ API 替代兼容性验证。

## 2. C# 3.0 & .NET Compact Framework 3.5 红线

- **语言版本红线**：严守 **C# 3.0**（VS2008）。禁止使用 C# 4+ 语法：命名/可选参数、字符串插值 `$"..."`、`nameof(...)`、空条件运算符 `?.`、表达式体成员 `=>`、`using` 声明、模式匹配、记录类型等。
- **CF 3.5 缺失 API 红线**：
  - 没有 `System.Windows.Forms.MethodInvoker`：跨线程/延迟调用统一使用 `EventHandler` 或自定义委托。
  - `Process.Start(string)` 不接受裸路径字符串：带参数启动用两参重载 `Process.Start(exe, args)`，打开 URL 兜底用 `Process.Start(ProcessStartInfo)`。
  - `OpenFileDialog` 不要包在 `using` 块中，且 `Filter` 保持单段格式（如 `"All files|*.*"`），避免部分 WinForms/Common-Dialog 组合卡死。
  - 没有 `File.Replace` / `MoveFileEx`：持久化配置必须使用 `.tmp` → `Flush` → 备份 `.bak` → `File.Move` 替换 → 删 `.bak` 的断电安全落盘模式。
  - WinCE 无当前工作目录（CWD）：所有路径必须从 `Environment.SpecialFolder.Personal` 或 `Assembly.GetExecutingAssembly().GetName().CodeBase` 派生绝对路径。
- **单次 `Application.Run` 纪律**：CF 3.5 同进程内不可多次 `Application.Run`。双窗体（`GenForm` / `DecForm`）在进程生命期内常驻，模式切换走 `Show`/`Hide`，由 `Program.ExitRequested` 明确区分“隐藏/切换”与“用户退出”。
- **可选 WM SDK 依赖按需 JIT 隔离**：`Microsoft.WindowsMobile.Forms.CameraCaptureDialog` 仅存在于 WM Professional ROM。所有引用该程序集的代码必须隔离在独立私有方法（如 `DoScan()`）内，不得出现在类字段、构造函数或常规事件路径中，避免在纯 WinCE 5.0 或桌面宿主机上触发 `FileNotFoundException`。

## 3. 32 MB Slot-0 内存与 UI 纪律

- **Slot-0 位图峰值控制**：WinCE 5.x 单进程仅有 32 MB 虚拟地址空间。加载或生成新 `Bitmap` 时优先释放旧 `Bitmap`；读取大图后立刻按最长边 `<= 800px` 等比降采样并释放原图；摄像头捕获锁定 `640x480` + `StillQuality.Low`。
- **响应式与高 DPI 布局**：窗体尺寸取 `Screen.PrimaryScreen.WorkingArea`（保留系统状态栏），控件全部在 `RelayoutControls()` 中按 `ClientSize` 与 `DpiX / 96f` 动态计算，不写死 QVGA 像素；同时兼顾竖屏、横屏与 131 DPI 窄屏。
- **无 UI 依赖的核心边界**：编码、解码、图像缩放、JSON、配置持久化、URL 判断与 i18n 等纯业务逻辑不依赖窗体控件，便于宿主机 `.NET 3.5` 控制台测试工程直接复用与秒级回归。
- **写前空间与异常取证**：配置与输出文件写入失败不得破坏已有数据或遗留残缺文件；关键失败路径写入有界诊断日志（128 KiB 封顶），避免静默吞错导致真机无法定位。

## 4. VS2008 工程、构建与文档纪律

- **工程文件格式红线**：
  - `QRCode-CAB/QRCode-CAB.vddproj` 必须保持 **纯 ASCII 编码 + CRLF 换行 + 无 BOM**；`QRCode.sln` 保持 VS2008 默认 ASCII/UTF-8 BOM + CRLF。禁止用会重写为无序编码或 LF 的方式编辑 `.vddproj`，否则 VS2008 会拒绝加载。
  - `QRCode/QRCode.csproj` 中引用的所有 `Compile` 与 `Content` 文件必须真实存在。
  - 禁止并发调用 `devenv.com` 构建同一解决方案。
- **正式构建与审计入口**：
  - 静态合规审计：`python scripts/audit_repo.py`
  - 正式构建与打包：`.\scripts\build.ps1`
  - 宿主机回归测试：`.\scripts\test_host.ps1`（引入后每次逻辑改动必跑）
- **文档职责与维护**：
  - 根 `README.md` / `README.en.md` 只讲项目定位、兼容矩阵、快速开始与导航；
  - `docs/` 只保存长期稳定的架构、构建、测试与排坑文档，新事实改写已有主题段落，不按日期追加流水账；
  - 所有 Markdown 使用 UTF-8（无 BOM）和相对路径链接；
  - `tmp/`、`dist/`、`bin/`、`obj/` 与 CAB 产物永不提交至 Git。
- **设备部署提醒**：WM6 点击关闭常触发 Smart Minimize 且系统会缓存已加载 DLL；部署新版本前务必从菜单彻底退出旧进程。RAPI 1 设备脚本必须通过 32 位 SysWOW64 PowerShell 复用已有 WMDC 会话，不得擅自重启或杀掉 WMDC 服务。
