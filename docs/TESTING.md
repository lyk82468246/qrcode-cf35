# 测试与验收指南（TESTING）

`QRCode` 采用分层验证思路：静态仓库审计 → 构建与 CAB 载荷校验 → 宿主机核心逻辑回归 → 真机/模拟器端到端验收。

---

## 1. 第一层：静态合规审计（提交前必跑）

```powershell
python scripts\audit_repo.py
```

自动校验：
1. `QRCode-CAB/QRCode-CAB.vddproj` 严格为纯 ASCII、CRLF 换行且无 BOM，`QRCode.sln` 保持 ASCII 正文 + CRLF；
2. `QRCode/QRCode.csproj` 中所有 `Compile` 与 `Content` 文件全部真实存在；
3. `QRCode/I18n.cs` 中 `en` 与 `zh` 两套词典键集 100% 对齐，且 `{0}` / `{1}` 格式化占位符完全匹配；
4. 源码遵守 C# 3.0 / `.NET CF 3.5` 红线（禁止 `MethodInvoker`、`using (OpenFileDialog ...)`、C# 6+ 字符串插值/空条件运算符等）；
5. 仓库内所有 Markdown 文档为有效 UTF-8 且相对路径链接无断链。

---

## 2. 第二层：宿主机 `.NET 3.5` 核心逻辑回归（秒级闭环）

```powershell
.\scripts\test_host.ps1
```

使用桌面 `.NET Framework 3.5`（`csc.exe`）直接编译运行 [tests/HostTests/HostTestRunner.cs](../tests/HostTests/HostTestRunner.cs) 与生产核心源码（引用同份 `zxing.ce3.5.dll`），覆盖：
1. `Json` 编解码、转义、Unicode `\uXXXX` 与非法 JSON 异常；
2. `UrlHelper` 协议头、`www.`、常见 TLD 白名单、带空白拒绝与自动补 `http://`；
3. `I18n` 语言切换、格式化占位符与 `LanguageChanged` 事件；
4. `DiagLog` 128 KiB 封顶与截断标记校验；
5. `StorageGuard` 剩余空间探测与原子落盘；
6. `AppSettings` 原子读写、主配置损坏自动从 `.bak` 恢复及 `.tmp` 恢复；
7. `BarcodeService.LoadDownsampled` 大图等比缩放与小图原样保留；
8. **全部 13 种支持码制**（含中文 UTF-8 QR 码）的编码 → PNG 保存 → 降采样加载 → 两段式解码全闭环。

---

## 3. 第三层：构建与 CAB 载荷门禁

```powershell
.\scripts\build.ps1 -Configuration Release -BuildCab -PackageRelease
```

确认：
- VS2008 `devenv.com` 0 error 编译通过；
- CAB 头为有效 `MSCF`，`expand.exe` 解包校验包含 `_setup.xml` 与有效载荷；
- `dist\SHA256SUMS.txt` 完整生成。

---

## 4. 第四层：32 位 RAPI 1 真机 / 模拟器自动化门禁与 CLI 参数

### 4.1 `QRCode.exe` 内置诊断与自测参数

| 参数 | 用途 |
| :--- | :--- |
| `--diag-log` | 在 Release 构建中按需启用 128 KiB 有界诊断日志（写入 `\Temp\qrcode-debug.log` 或 `%TEMP%\qrcode-debug.log`） |
| `--smoke-roundtrip <out_dir>` | 无头执行 QR + Code 128 生成、PNG 落盘、降采样、两段式解码与 `AppSettings` 断电恢复闭环，输出 `<out_dir>\smoke.log`（以 `SMOKE_PASS` / `SMOKE_FAIL` 结尾） |

### 4.2 RAPI 1 自动化设备门禁

先在 Windows Mobile Device Center (WMDC) 中确认设备或模拟器处于“已连接”状态，再运行：

```powershell
.\scripts\device_gate.ps1 -Configuration Release
```

脚本自动在 64 位 PowerShell 下自举切换至 32 位 `SysWOW64` PowerShell（不重启或杀掉 WMDC 服务），依次验证：
1. **可执行冒烟**：推送 `QRCode.exe` + `zxing.ce3.5.dll` 至 `\Temp\QRCode-smoke-*`，执行 `--smoke-roundtrip` 并拉回 `smoke.log`、生成 PNG 与 `qrcode-debug.log`；
2. **CAB 安装与升级保留**：预埋哨兵 `config.json`（先备份原有配置），调用 `\Windows\wceload.exe /silent /noui` 安装 `QRCode-CAB.cab`，校验主程序、DLL 与开始菜单快捷方式（兼容 Pocket PC `CSIDL_PROGRAMS` 与 Smartphone `CSIDL_STARTMENU`）落地、**原有 `config.json` 未被覆盖**，并直接从 `\Program Files\QRCode\QRCode.exe` 运行冒烟验证。

---

## 5. 第五层：真机 / 模拟器人工验收清单

在 Windows Mobile 6 Professional（及有条件时的 WM5 / 纯 CE5）设备上部署后，按以下清单手测：

1. **安装与快捷方式**：点击 CAB 安装至默认目录；确认“开始菜单 → QRCode”与“设置 → 删除程序”显示名称正常（`QRCode`），非空启动。
2. **生成全码制抽检**：
   - 至少测试 QR Code（含中文与 URL）、Data Matrix、Aztec、PDF417、Code 128、EAN-13（12/13 位数字）；
   - 验证非法输入（如 EAN-13 输入字母）时弹出友好错误提示且不崩溃；
   - 执行左软键“保存图片”，核对 `<My Documents>\QRCode\qr_*.png` 成功生成并可被第三方扫码器识别。
3. **图库解析与 URL 跳转**：
   - 点“浏览”选择刚保存的 PNG，确认预览先刷新随后自动识别并展示格式与内容；
   - 对含 URL（如 `https://example.com` 或 `github.com/foo`）的二维码，确认弹窗询问打开浏览器；取消后文本仍保留在结果区；
   - 执行“保存文本”，确认 `<My Documents>\QRCode\decoded_*.txt` 为 UTF-8 编码。
4. **摄像头扫码与内存压力**：
   - 在有摄像头的 WM6 设备点击右软键“扫码”，拍照后确认正常返回并识别，无 5MP 长时间卡顿或 OOM；
   - 连续选择或拍摄 3~5 张高分辨率照片，确认程序无内存泄漏或闪退。
5. **双语切换与持久化**：
   - 在生成页与解析页来回切换中/英文，确认标题、软键菜单、标签与 `ComboBox` 格式名称立即更新；
   - 执行菜单“退出”，确认任务管理器无残留进程；重新启动，确认语言、上次页面、输入内容、格式与解析结果完整恢复。
6. **覆盖升级与卸载**：
   - 保留已有 `config.json` 后再次安装新版 CAB，确认配置不被覆盖抹除；
   - 卸载后确认程序目录与快捷方式清理干净。
