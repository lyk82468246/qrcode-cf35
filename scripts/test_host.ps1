$ErrorActionPreference = "Stop"

$RepoRoot = Split-Path -Parent $PSScriptRoot
$Csc = "C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe"
if (-not (Test-Path $Csc)) {
    throw ".NET Framework 3.5 compiler not found at $Csc"
}

$OutDir = Join-Path $RepoRoot "tmp\host-tests"
if (-not (Test-Path $OutDir)) {
    New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
}

$ZxingSrc = Join-Path $RepoRoot "QRCode\lib\zxing.ce3.5.dll"
$ZxingDst = Join-Path $OutDir "zxing.ce3.5.dll"
Copy-Item $ZxingSrc $ZxingDst -Force

$ExeOut = Join-Path $OutDir "HostTests.exe"
$Sources = @(
    (Join-Path $RepoRoot "tests\HostTests\HostTestRunner.cs"),
    (Join-Path $RepoRoot "QRCode\AppPaths.cs"),
    (Join-Path $RepoRoot "QRCode\AppSettings.cs"),
    (Join-Path $RepoRoot "QRCode\BarcodeService.cs"),
    (Join-Path $RepoRoot "QRCode\DiagLog.cs"),
    (Join-Path $RepoRoot "QRCode\I18n.cs"),
    (Join-Path $RepoRoot "QRCode\Json.cs"),
    (Join-Path $RepoRoot "QRCode\SmokeRunner.cs"),
    (Join-Path $RepoRoot "QRCode\StorageGuard.cs"),
    (Join-Path $RepoRoot "QRCode\UrlHelper.cs")
)

Write-Host "==> Compiling desktop .NET 3.5 HostTests..."
& $Csc /nologo /warn:4 /target:exe "/out:$ExeOut" `
    /reference:System.dll `
    /reference:System.Core.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    "/reference:$ZxingDst" `
    @Sources

if ($LASTEXITCODE -ne 0) {
    throw "HostTests compilation failed with exit code $LASTEXITCODE"
}

Write-Host "==> Running HostTests..."
& $ExeOut
if ($LASTEXITCODE -ne 0) {
    throw "HostTests failed with exit code $LASTEXITCODE"
}
