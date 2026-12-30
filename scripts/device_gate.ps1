param(
    [ValidateSet("Release", "Debug")]
    [string]$Configuration = "Release",
    [switch]$SkipSmoke,
    [switch]$SkipCab,
    [int]$TimeoutSeconds = 120
)

$ErrorActionPreference = "Stop"

# RAPI 1 (rapi.dll) is 32-bit only; auto-relaunch under SysWOW64 PowerShell.
if ([IntPtr]::Size -ne 4) {
    $ps32 = Join-Path $env:WINDIR "SysWOW64\WindowsPowerShell\v1.0\powershell.exe"
    if (-not (Test-Path $ps32)) { throw "32-bit PowerShell not found: $ps32" }
    $fwdArgs = @("-NoProfile", "-ExecutionPolicy", "Bypass", "-File", $MyInvocation.MyCommand.Path,
                 "-Configuration", $Configuration, "-TimeoutSeconds", $TimeoutSeconds)
    if ($SkipSmoke) { $fwdArgs += "-SkipSmoke" }
    if ($SkipCab)   { $fwdArgs += "-SkipCab" }
    & $ps32 @fwdArgs
    exit $LASTEXITCODE
}

$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$LocalExe = Join-Path $RepoRoot "QRCode\bin\$Configuration\QRCode.exe"
$LocalDll = Join-Path $RepoRoot "QRCode\bin\$Configuration\zxing.ce3.5.dll"
$LocalCab = Join-Path $RepoRoot "QRCode-CAB\$Configuration\QRCode-CAB.cab"

if (-not $SkipSmoke) {
    foreach ($f in @($LocalExe, $LocalDll)) {
        if (-not (Test-Path $f)) { throw "Missing build output: $f. Run scripts\build.ps1 first." }
    }
}
if (-not $SkipCab -and -not (Test-Path $LocalCab)) {
    throw "Missing CAB output: $LocalCab. Run scripts\build.ps1 -BuildCab first."
}

$rapiCode = @"
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

public static class QRCodeDeviceRapi {
    [StructLayout(LayoutKind.Sequential)]
    public struct RAPIINIT { public int cbSize; public IntPtr heRapiInit; public int hrRapiInit; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct CEOSVERSIONINFO {
        public uint dwOSVersionInfoSize; public uint dwMajorVersion; public uint dwMinorVersion;
        public uint dwBuildNumber; public uint dwPlatformId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szCSDVersion;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PROCESS_INFORMATION {
        public IntPtr hProcess; public IntPtr hThread; public uint dwProcessId; public uint dwThreadId;
    }

    [DllImport("rapi.dll")] public static extern int CeRapiInitEx(ref RAPIINIT pRapiInit);
    [DllImport("rapi.dll")] public static extern int CeRapiUninit();
    [DllImport("rapi.dll")] public static extern bool CeGetVersionEx(ref CEOSVERSIONINFO ver);
    [DllImport("rapi.dll", CharSet = CharSet.Unicode)] public static extern bool CeCreateDirectory(string path, IntPtr sa);
    [DllImport("rapi.dll", CharSet = CharSet.Unicode)] public static extern bool CeRemoveDirectory(string path);
    [DllImport("rapi.dll", CharSet = CharSet.Unicode)] public static extern bool CeDeleteFile(string path);
    [DllImport("rapi.dll", CharSet = CharSet.Unicode)] public static extern uint CeGetFileAttributes(string path);
    [DllImport("rapi.dll", CharSet = CharSet.Unicode)] public static extern uint CeGetSpecialFolderPath(int nFolder, uint nBufLen, StringBuilder lpBuf);
    [DllImport("rapi.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr CeCreateFile(string name, uint access, uint share, IntPtr sa, uint disp, uint flags, IntPtr tmpl);
    [DllImport("rapi.dll")] public static extern bool CeWriteFile(IntPtr h, byte[] buf, uint len, out uint written, IntPtr ovl);
    [DllImport("rapi.dll")] public static extern bool CeReadFile(IntPtr h, byte[] buf, uint len, out uint read, IntPtr ovl);
    [DllImport("rapi.dll")] public static extern bool CeCloseHandle(IntPtr h);
    [DllImport("rapi.dll", CharSet = CharSet.Unicode)]
    public static extern bool CeCreateProcess(string app, string cmd, IntPtr pa, IntPtr ta, bool inherit, uint flags, IntPtr env, string cwd, IntPtr si, out PROCESS_INFORMATION pi);
    [DllImport("rapi.dll")] public static extern uint CeGetLastError();
    [DllImport("kernel32.dll")] public static extern uint WaitForSingleObject(IntPtr h, uint ms);

    public static readonly IntPtr INVALID_HANDLE = new IntPtr(-1);

    public static string Connect(uint timeoutMs) {
        RAPIINIT ri = new RAPIINIT();
        ri.cbSize = Marshal.SizeOf(typeof(RAPIINIT));
        ri.heRapiInit = IntPtr.Zero;
        int hr = CeRapiInitEx(ref ri);
        if (hr != 0) throw new Exception("CeRapiInitEx failed hr=0x" + hr.ToString("X8"));
        uint w = WaitForSingleObject(ri.heRapiInit, timeoutMs);
        if (w != 0) { CeRapiUninit(); throw new Exception("RAPI connect timeout (ensure WMDC shows Connected) wait=" + w); }
        if (ri.hrRapiInit != 0) { CeRapiUninit(); throw new Exception("RAPI init hr=0x" + ri.hrRapiInit.ToString("X8")); }
        CEOSVERSIONINFO v = new CEOSVERSIONINFO();
        v.dwOSVersionInfoSize = (uint)Marshal.SizeOf(typeof(CEOSVERSIONINFO));
        if (!CeGetVersionEx(ref v)) return "CE (version unknown)";
        return string.Format("CE {0}.{1}.{2}", v.dwMajorVersion, v.dwMinorVersion, v.dwBuildNumber);
    }
}
"@
Add-Type -TypeDefinition $rapiCode

function Push-Dev([string]$localPath, [string]$remotePath) {
    $bytes = [IO.File]::ReadAllBytes($localPath)
    $h = [QRCodeDeviceRapi]::CeCreateFile($remotePath, [uint32]0x40000000, 0, [IntPtr]::Zero, 2, 0x80, [IntPtr]::Zero)
    if ($h -eq [QRCodeDeviceRapi]::INVALID_HANDLE) {
        throw "CeCreateFile($remotePath) failed err=$([QRCodeDeviceRapi]::CeGetLastError())"
    }
    try {
        for ($off = 0; $off -lt $bytes.Length; $off += 16384) {
            $len = [Math]::Min(16384, $bytes.Length - $off)
            $buf = New-Object byte[] $len
            [Array]::Copy($bytes, $off, $buf, 0, $len)
            [uint32]$wr = 0
            if (-not [QRCodeDeviceRapi]::CeWriteFile($h, $buf, [uint32]$len, [ref]$wr, [IntPtr]::Zero) -or $wr -ne $len) {
                throw "CeWriteFile($remotePath) failed at $off err=$([QRCodeDeviceRapi]::CeGetLastError())"
            }
        }
    } finally { [void][QRCodeDeviceRapi]::CeCloseHandle($h) }
}

function Pull-Dev([string]$remotePath) {
    $h = [QRCodeDeviceRapi]::CeCreateFile($remotePath, [uint32]2147483648, 3, [IntPtr]::Zero, 3, 0x80, [IntPtr]::Zero)
    if ($h -eq [QRCodeDeviceRapi]::INVALID_HANDLE) { return $null }
    $ms = New-Object IO.MemoryStream
    try {
        $buf = New-Object byte[] 16384
        while ($true) {
            [uint32]$got = 0
            if (-not [QRCodeDeviceRapi]::CeReadFile($h, $buf, [uint32]$buf.Length, [ref]$got, [IntPtr]::Zero) -or $got -eq 0) { break }
            $ms.Write($buf, 0, [int]$got)
        }
        return $ms.ToArray()
    } finally { [void][QRCodeDeviceRapi]::CeCloseHandle($h); $ms.Dispose() }
}

function Test-DevExists([string]$remotePath) {
    return ([QRCodeDeviceRapi]::CeGetFileAttributes($remotePath) -ne [uint32]::MaxValue)
}

function Invoke-RemoteSmoke([string]$remoteExe, [string]$remoteOutDir, [int]$timeoutSec) {
    $remoteLog = "$remoteOutDir\smoke.log"
    [void][QRCodeDeviceRapi]::CeDeleteFile($remoteLog)

    $cmdArgs = "--smoke-roundtrip `"$remoteOutDir`" --diag-log"
    $pi = New-Object QRCodeDeviceRapi+PROCESS_INFORMATION
    if (-not [QRCodeDeviceRapi]::CeCreateProcess($remoteExe, $cmdArgs, [IntPtr]::Zero, [IntPtr]::Zero, $false, 0, [IntPtr]::Zero, $null, [IntPtr]::Zero, [ref]$pi)) {
        throw "CeCreateProcess($remoteExe $cmdArgs) failed err=$([QRCodeDeviceRapi]::CeGetLastError())"
    }
    if ($pi.hThread -ne [IntPtr]::Zero)  { [void][QRCodeDeviceRapi]::CeCloseHandle($pi.hThread) }
    if ($pi.hProcess -ne [IntPtr]::Zero) { [void][QRCodeDeviceRapi]::CeCloseHandle($pi.hProcess) }

    $deadline = (Get-Date).AddSeconds($timeoutSec)
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Seconds 1
        $bytes = Pull-Dev $remoteLog
        if ($null -ne $bytes -and $bytes.Length -gt 0) {
            $text = [Text.Encoding]::UTF8.GetString($bytes)
            if ($text -match "SMOKE_PASS") {
                return $text
            }
            if ($text -match "SMOKE_FAIL") {
                throw "Device smoke failed:`n$text"
            }
        }
    }
    throw "Timed out waiting for $remoteLog ($timeoutSec s)"
}

Write-Host "=== QRCode RAPI 1 Device Gate ==="
$osVer = [QRCodeDeviceRapi]::Connect(30000)
Write-Host "Connected to device: $osVer"

$stamp = Get-Date -Format "yyyyMMdd-HHmmss"
$localOut = Join-Path $RepoRoot "tmp\device-gate-$stamp"
New-Item -ItemType Directory -Path $localOut -Force | Out-Null

try {
    [void][QRCodeDeviceRapi]::CeCreateDirectory("\Temp", [IntPtr]::Zero)

    if (-not $SkipSmoke) {
        $rDir = "\Temp\QRCode-smoke-$stamp"
        [void][QRCodeDeviceRapi]::CeCreateDirectory($rDir, [IntPtr]::Zero)
        Write-Host "==> Pushing QRCode.exe + zxing.ce3.5.dll to $rDir..."
        Push-Dev $LocalExe "$rDir\QRCode.exe"
        Push-Dev $LocalDll "$rDir\zxing.ce3.5.dll"

        Write-Host "==> Running headless --smoke-roundtrip on device..."
        $logText = Invoke-RemoteSmoke "$rDir\QRCode.exe" $rDir $TimeoutSeconds
        Write-Host $logText
        [IO.File]::WriteAllText((Join-Path $localOut "smoke.log"), $logText, (New-Object Text.UTF8Encoding($false)))

        foreach ($f in @("smoke_qr.png", "smoke_c128.png")) {
            $b = Pull-Dev "$rDir\$f"
            if ($null -eq $b -or $b.Length -eq 0) { throw "Missing smoke artifact on device: $rDir\$f" }
            [IO.File]::WriteAllBytes((Join-Path $localOut $f), $b)
        }
        $diag = Pull-Dev "\Temp\qrcode-debug.log"
        if ($null -ne $diag -and $diag.Length -gt 0) {
            [IO.File]::WriteAllBytes((Join-Path $localOut "qrcode-debug.log"), $diag)
        }
        Write-Host "==> Smoke gate PASSED (artifacts saved to $localOut)"
    }

    if (-not $SkipCab) {
        $rCabDir = "\Temp\QRCode-cab-$stamp"
        [void][QRCodeDeviceRapi]::CeCreateDirectory($rCabDir, [IntPtr]::Zero)
        $rCab = "$rCabDir\QRCode-CAB.cab"

        # Resolve device Personal folder (\My Documents) and Start Menu folder
        $sbPersonal = New-Object System.Text.StringBuilder 260
        $pLen = [QRCodeDeviceRapi]::CeGetSpecialFolderPath(0x0005, 260, $sbPersonal)
        $personalDir = if ($pLen -gt 0) { $sbPersonal.ToString().TrimEnd('\') } else { "\My Documents" }
        $cfgDir = "$personalDir\QRCode"
        $cfgPath = "$cfgDir\config.json"

        $sbProg = New-Object System.Text.StringBuilder 260
        $progLen = [QRCodeDeviceRapi]::CeGetSpecialFolderPath(0x0002, 260, $sbProg)
        if ($progLen -eq 0) { $progLen = [QRCodeDeviceRapi]::CeGetSpecialFolderPath(0x000B, 260, $sbProg) }
        $progDir = if ($progLen -gt 0) { $sbProg.ToString().TrimEnd('\') } else { "\Windows\Start Menu\Programs" }

        # Pre-seed sentinel config.json (back up real user config if present)
        [void][QRCodeDeviceRapi]::CeCreateDirectory($cfgDir, [IntPtr]::Zero)
        $origCfg = Pull-Dev $cfgPath
        $sentinelText = '{"language":"en","lastForm":"gen","lastInputText":"CAB_UPGRADE_SENTINEL"}'
        $sentinelLocal = Join-Path $localOut "sentinel_config.json"
        [IO.File]::WriteAllText($sentinelLocal, $sentinelText, (New-Object Text.UTF8Encoding($false)))
        Push-Dev $sentinelLocal $cfgPath

        try {
            Write-Host "==> Pushing CAB to $rCab and launching wceload.exe..."
            Push-Dev $LocalCab $rCab
            $pi = New-Object QRCodeDeviceRapi+PROCESS_INFORMATION
            $wceArgs = "/silent /noui `"$rCab`""
            if (-not [QRCodeDeviceRapi]::CeCreateProcess("\Windows\wceload.exe", $wceArgs, [IntPtr]::Zero, [IntPtr]::Zero, $false, 0, [IntPtr]::Zero, $null, [IntPtr]::Zero, [ref]$pi)) {
                throw "CeCreateProcess(wceload.exe) failed err=$([QRCodeDeviceRapi]::CeGetLastError())"
            }
            if ($pi.hThread -ne [IntPtr]::Zero)  { [void][QRCodeDeviceRapi]::CeCloseHandle($pi.hThread) }
            if ($pi.hProcess -ne [IntPtr]::Zero) { [void][QRCodeDeviceRapi]::CeCloseHandle($pi.hProcess) }

            $expected = @(
                "\Program Files\QRCode\QRCode.exe",
                "\Program Files\QRCode\zxing.ce3.5.dll",
                "$progDir\QRCode.lnk"
            )
            $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
            $installed = $false
            while ((Get-Date) -lt $deadline) {
                Start-Sleep -Seconds 2
                $allOk = $true
                foreach ($ep in $expected) {
                    if (-not (Test-DevExists $ep)) { $allOk = $false; break }
                }
                if ($allOk) { $installed = $true; break }
            }
            if (-not $installed) {
                $missing = $expected | Where-Object { -not (Test-DevExists $_) }
                throw "CAB installation incomplete after ${TimeoutSeconds}s; missing: $($missing -join ', ')"
            }

            # Verify user config.json was preserved untouched
            $afterCfgBytes = Pull-Dev $cfgPath
            $afterCfg = if ($null -ne $afterCfgBytes) { [Text.Encoding]::UTF8.GetString($afterCfgBytes) } else { "" }
            if ($afterCfg -notmatch "CAB_UPGRADE_SENTINEL") {
                throw "CAB install overwrote or deleted existing config.json!"
            }

            Write-Host "==> Verifying installed \Program Files\QRCode\QRCode.exe..."
            $cabSmokeLog = Invoke-RemoteSmoke "\Program Files\QRCode\QRCode.exe" $rCabDir $TimeoutSeconds
            Write-Host $cabSmokeLog
            Write-Host "==> CAB install + upgrade-preservation gate PASSED"
        } finally {
            # Restore original user config.json if one existed
            if ($null -ne $origCfg -and $origCfg.Length -gt 0) {
                $restoreLocal = Join-Path $localOut "orig_config.json"
                [IO.File]::WriteAllBytes($restoreLocal, $origCfg)
                Push-Dev $restoreLocal $cfgPath
            } else {
                [void][QRCodeDeviceRapi]::CeDeleteFile($cfgPath)
            }
        }
    }
} finally {
    [void][QRCodeDeviceRapi]::CeRapiUninit()
}
