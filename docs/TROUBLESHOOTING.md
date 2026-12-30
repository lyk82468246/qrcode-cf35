# 故障排查手册（TROUBLESHOOTING）

遇到构建失败、部署无效、真机 OOM、摄像头异常或 RAPI 连接问题时，先核对运行中的二进制身份（是否为最新编译、旧进程是否已真正退出），再按症状定位。

---

## 1. 构建与工程文件问题

### 1.1 VS2008 拒绝打开 `QRCode-CAB.vddproj` 或报行号解析错误
- **原因**：`.vddproj` 被现代编辑器或脚本保存为 UTF-8（含 BOM）或 Unix LF 换行。
- **解法**：运行 `python scripts\audit_repo.py` 可立即定位违规文件；将其转回纯 ASCII + CRLF + 无 BOM 后再由 VS2008 打开。

### 1.2 编译报找不到 `Microsoft.WindowsMobile.Forms` 或 `zxing.ce3.5`
- **核查**：
  - 确认已安装 **Windows Mobile 6 Professional SDK**（默认路径 `C:\Program Files (x86)\Windows Mobile 6 SDK\Managed Libraries\Microsoft.WindowsMobile.Forms.dll`）；
  - 确认 `QRCode\lib\zxing.ce3.5.dll` 完整存在。

### 1.3 `devenv.com` 长时间卡住或构建冲突
- **原因**：VS2008 严禁对同一 `.sln` 并发运行多个 `devenv.com` 实例，且若 VS2008 IDE 正在打开同一解决方案可能导致文件锁冲突。
- **解法**：关闭占用中的 IDE 或挂起进程，检查 `vs2008-build.log`，改用 `.\scripts\build.ps1` 顺序构建。

---

## 2. 真机与模拟器运行时问题

### 2.1 替换新版 `QRCode.exe` 后行为没变或提示文件被占用
- **原因**：WM6 点击关闭按钮默认执行 **Smart Minimize**（进程仍在后台运行），且 WinCE 系统会缓存已加载的 DLL。
- **解法**：务必从应用内 **左软键菜单 → 退出**（或在设备任务管理器强制结束 `QRCode.exe`）后再覆盖部署。

### 2.2 解析高像素图片时报 `OutOfMemoryException` 或耗时数分钟
- **原因**：WinCE 5.x 单进程虚拟地址空间（Slot-0）仅有 **32 MB**，500 万像素图片解压后约占 15 MB 连续内存；若直接把高分辨率照片喂给 ZXing 开启 `TryHarder`，ARM 掌机可能需要数分钟。
- **解法**：
  - 拍照请优先使用应用内“扫码”功能（已自动将相机限制为 `640×480` + `StillQuality.Low`）；
  - 图库选图时尽量避免超大 5MP+ 原图；`DecForm` 已在加载后自动按最长边 `<= 800px` 缩放并采用两段式解码。

### 2.3 点击“浏览”卡死或无响应
- **原因**：
  - 在部分 `.NET CF` / WinForms 环境下，给 `OpenFileDialog` 设多段过滤器（如 `*.png;*.jpg`）或包在 `using` 块中容易卡死（本项目已固定为单段 `*.*` 且不用 `using`）；
  - 在 **WM5 Standard (Smartphone)** 或部分精简 **WinCE 5.0** ROM 中，系统盘可能根本没有 `\Windows\commdlg.dll`。
- **说明**：`DecForm.Browse()` 现已自动检测 `\Windows\commdlg.dll` 是否存在（并在 `OpenFileDialog` 异常时自动回退），缺失时直接打开零依赖的内置 [FilePickerForm](../QRCode/FilePickerForm.cs)（支持方向键、回车与触屏）。

### 2.4 点击“扫码”提示摄像头不可用
- **原因**：
  - 设备无摄像头或相机正被其他进程占用；
  - 纯 WinCE 5.0 / 模拟器未包含 `Microsoft.WindowsMobile.Forms` 或相机驱动。
- **说明**：该异常被隔离在 `DecForm.Scan()` 内，不会影响生成和图库解析功能。

### 2.5 点击打开 URL 无法拉起浏览器
- **原因**：部分精简 WinCE ROM 未安装 `\Windows\iexplore.exe`，或未配置默认浏览器关联。
- **解法**：程序会自动弹窗给出完整标准化 URL，可直接从结果框复制手动打开。

---

## 3. WMDC / RAPI 1 设备连接提示

- 若后续使用自动化 RAPI 1 脚本向设备推送或安装 CAB，宿主机必须使用 **32 位 `SysWOW64` PowerShell**（64 位进程无法加载 32 位 `rapi.dll` COM 组件）；
- 请先在 WMDC 界面确认设备已显示“已连接”，脚本只复用已有会话，不要擅自重启或杀掉 WMDC 服务；
- 首次通过 `CeCreateProcess` 运行未签名二进制时，注意查看设备屏幕是否有“未知发布者”安全确认弹窗。
