# 构建与打包指南（BUILDING）

本文档说明如何使用 Visual Studio 2008 编译 `QRCode`、生成 `.CAB` 安装包与绿色便携 `.ZIP`，并完成打包前校验。

---

## 1. 环境要求

1. **Visual Studio 2008**（包含 Smart Device C# 3.0 编译器与 `devenv.com`）
2. **Windows Mobile 6 Professional SDK**（提供 `.NET CF 3.5` 目标平台与 `Microsoft.WindowsMobile.Forms.dll`）
3. **Python 3**（用于执行仓库静态审计 `scripts/audit_repo.py`）
4. **Windows 自带 `expand.exe`**（打包脚本用于解包核验 CAB 载荷）

第三方依赖 `QRCode/lib/zxing.ce3.5.dll`（ZXing.Net `0.16.11.0`）已随仓库提供，无需联网下载 NuGet 包。

---

## 2. 解决方案结构

根目录 [QRCode.sln](../QRCode.sln) 包含两个项目：

| 工程 | 类型 | 输出 | 说明 |
| :--- | :--- | :--- | :--- |
| [QRCode/QRCode.csproj](../QRCode/QRCode.csproj) | Smart Device WinExe (`.NET CF 3.5`) | `QRCode\bin\<Cfg>\QRCode.exe` + `zxing.ce3.5.dll` | 主程序 |
| [QRCode-CAB/QRCode-CAB.vddproj](../QRCode-CAB/QRCode-CAB.vddproj) | Smart Device CAB Deployment | `QRCode-CAB\<Cfg>\QRCode-CAB.cab` | 标准微软 CAB 安装包（`ProductName=QRCode`、`OSVersionMin=5.00`、`OSVersionMax=6.99`、`Compress=TRUE`） |

> **工程格式纪律**：`QRCode-CAB.vddproj` 必须保持 **纯 ASCII + CRLF + 无 BOM**，`QRCode.sln` 保持 ASCII 文本 + CRLF。切勿并发调用多个 `devenv.com` 实例构建同一解决方案。

---

## 3. 命令行正式构建与打包

在仓库根目录执行：

```powershell
# 仅构建 Release 主程序
.\scripts\build.ps1 -Configuration Release

# 构建 Release 主程序 + CAB 安装包（含 MSCF 与载荷校验）
.\scripts\build.ps1 -Configuration Release -BuildCab

# 构建并产出发布资产到 dist\（CAB + 绿色便携 ZIP + SHA256SUMS.txt）
.\scripts\build.ps1 -Configuration Release -BuildCab -PackageRelease

# 指定版本号命名发布资产
.\scripts\build.ps1 -Configuration Release -BuildCab -PackageRelease -Version v1.1.0
```

### `build.ps1` 自动执行的检查
1. 顺序调用 VS2008 `devenv.com` 编译 `QRCode`（避免并发锁文件），将完整构建日志写入 `vs2008-build.log`（已 `.gitignore`）；
2. 核验 `QRCode.exe` 与 `zxing.ce3.5.dll` 已输出至目标目录；
3. 当启用 `-BuildCab` 时，调用 VS2008 编译 `QRCode-CAB.vddproj`，随后校验：
   - CAB 文件头为有效 `MSCF` 签名；
   - 使用系统 `expand.exe` 解包至 `tmp\cab-verify\`，核对 `_setup.xml` 与主载荷存在且无意外构建垃圾；
4. 当启用 `-PackageRelease` 时，在 `dist\` 输出：
   - `QRCode_<ver>_WM_CE5.cab`
   - `QRCode_<ver>_WM_CE5_Portable.zip`（含 `QRCode.exe`、`zxing.ce3.5.dll`、`LICENSE`、`THIRD_PARTY.md`、`README.md`）
   - `SHA256SUMS.txt`

---

## 4. VS2008 IDE 手动构建

1. 用 Visual Studio 2008 打开 `QRCode.sln`；
2. 切换解决方案配置为 **Release**；
3. 右键 `QRCode` 执行 **Build**；
4. 如需生成安装包，再右键 `QRCode-CAB` 执行 **Build**，产物位于 `QRCode-CAB\Release\QRCode-CAB.cab`。
