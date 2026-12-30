param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [ValidateSet("Build", "Rebuild")]
    [string]$Action = "Build",
    [switch]$BuildCab,
    [switch]$PackageRelease,
    [string]$Version = ""
)

$ErrorActionPreference = "Stop"

$RepoRoot = Split-Path -Parent $PSScriptRoot
$SlnPath = Join-Path $RepoRoot "QRCode.sln"
$AppProj = Join-Path $RepoRoot "QRCode\QRCode.csproj"
$CabProj = Join-Path $RepoRoot "QRCode-CAB\QRCode-CAB.vddproj"
$BuildLog = Join-Path $RepoRoot "vs2008-build.log"
$CabLog = Join-Path $RepoRoot "vs2008-cab-build.log"

$DevenvCandidates = @(
    "C:\Program Files (x86)\Microsoft Visual Studio 9.0\Common7\IDE\devenv.com",
    "C:\Program Files\Microsoft Visual Studio 9.0\Common7\IDE\devenv.com"
)
$Devenv = $DevenvCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $Devenv) {
    throw "Visual Studio 2008 devenv.com not found."
}

if ($PackageRelease) {
    $BuildCab = $true
}

if ([string]::IsNullOrEmpty($Version)) {
    $asmInfo = Join-Path $RepoRoot "QRCode\Properties\AssemblyInfo.cs"
    if (Test-Path $asmInfo) {
        $m = [regex]::Match((Get-Content $asmInfo -Raw), 'AssemblyVersion\("(\d+)\.(\d+)\.(\d+)(?:\.\d+)?"\)')
        if ($m.Success) {
            $Version = "v$($m.Groups[1].Value).$($m.Groups[2].Value).$($m.Groups[3].Value)"
        }
    }
    if ([string]::IsNullOrEmpty($Version)) { $Version = "v1.1.0" }
}

$Switch = if ($Action -eq "Rebuild") { "/Rebuild" } else { "/Build" }

Write-Host "==> Building QRCode ($Configuration|Any CPU, $Action)..."
if (Test-Path $BuildLog) { Remove-Item $BuildLog -Force }
& $Devenv $SlnPath $Switch "$Configuration|Any CPU" /Project $AppProj /Out $BuildLog
$exitCode = $LASTEXITCODE
if (Test-Path $BuildLog) {
    Get-Content $BuildLog | Select-Object -Last 30 | ForEach-Object { Write-Host $_ }
}
if ($exitCode -ne 0) {
    throw "VS2008 build failed for QRCode.csproj with exit code $exitCode (see $BuildLog)"
}

$OutDir = Join-Path $RepoRoot "QRCode\bin\$Configuration"
$ExePath = Join-Path $OutDir "QRCode.exe"
$ZxingPath = Join-Path $OutDir "zxing.ce3.5.dll"
foreach ($f in @($ExePath, $ZxingPath)) {
    if (-not (Test-Path $f)) {
        throw "Expected build output missing: $f"
    }
}
Write-Host "==> Verified app outputs in $OutDir"

$CabPath = Join-Path $RepoRoot "QRCode-CAB\$Configuration\QRCode-CAB.cab"
if ($BuildCab) {
    Write-Host "==> Building QRCode-CAB ($Configuration, $Action)..."
    if (Test-Path $CabLog) { Remove-Item $CabLog -Force }
    & $Devenv $SlnPath $Switch "$Configuration" /Project $CabProj /Out $CabLog
    $cabExit = $LASTEXITCODE
    if (Test-Path $CabLog) {
        Get-Content $CabLog | Select-Object -Last 30 | ForEach-Object { Write-Host $_ }
    }
    if ($cabExit -ne 0) {
        throw "VS2008 CAB build failed with exit code $cabExit (see $CabLog)"
    }
    if (-not (Test-Path $CabPath)) {
        throw "Expected CAB output missing: $CabPath"
    }

    # Verify MSCF magic header
    $header = [System.IO.File]::ReadAllBytes($CabPath)[0..3]
    $magic = [System.Text.Encoding]::ASCII.GetString($header)
    if ($magic -ne "MSCF") {
        throw "Invalid CAB header '$magic' in $CabPath"
    }

    # Extract and verify CAB contents
    $VerifyDir = Join-Path $RepoRoot "tmp\cab-verify"
    if (Test-Path $VerifyDir) { Remove-Item $VerifyDir -Recurse -Force }
    New-Item -ItemType Directory -Path $VerifyDir -Force | Out-Null
    & expand.exe $CabPath -F:* $VerifyDir | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "expand.exe failed to unpack $CabPath"
    }
    $setupXml = Join-Path $VerifyDir "_setup.xml"
    if (-not (Test-Path $setupXml)) {
        throw "CAB verification failed: _setup.xml missing in $CabPath"
    }
    $extracted = Get-ChildItem $VerifyDir -File
    if ($extracted.Count -lt 3) {
        throw "CAB verification failed: unexpected payload count ($($extracted.Count))"
    }
    $cabSizeKB = [math]::Round((Get-Item $CabPath).Length / 1KB, 1)
    Write-Host "==> Verified CAB ($cabSizeKB KB, $($extracted.Count) entries, MSCF + _setup.xml OK)"
}

if ($PackageRelease) {
    $DistDir = Join-Path $RepoRoot "dist"
    if (-not (Test-Path $DistDir)) { New-Item -ItemType Directory -Path $DistDir -Force | Out-Null }

    $SafeVer = $Version.Trim()
    $DistCab = Join-Path $DistDir "QRCode_${SafeVer}_WM_CE5.cab"
    Copy-Item $CabPath $DistCab -Force

    $StageDir = Join-Path $RepoRoot "tmp\portable-stage"
    if (Test-Path $StageDir) { Remove-Item $StageDir -Recurse -Force }
    New-Item -ItemType Directory -Path $StageDir -Force | Out-Null

    Copy-Item $ExePath $StageDir -Force
    Copy-Item $ZxingPath $StageDir -Force
    foreach ($doc in @("LICENSE", "THIRD_PARTY.md", "README.md", "README.en.md")) {
        $src = Join-Path $RepoRoot $doc
        if (Test-Path $src) { Copy-Item $src $StageDir -Force }
    }

    $DistZip = Join-Path $DistDir "QRCode_${SafeVer}_WM_CE5_Portable.zip"
    if (Test-Path $DistZip) { Remove-Item $DistZip -Force }
    Compress-Archive -Path (Join-Path $StageDir "*") -DestinationPath $DistZip -CompressionLevel Optimal

    $ShaFile = Join-Path $DistDir "SHA256SUMS.txt"
    $lines = @()
    foreach ($asset in @($DistCab, $DistZip)) {
        $h = (Get-FileHash -Path $asset -Algorithm SHA256).Hash.ToLowerInvariant()
        $lines += "$h  $(Split-Path -Leaf $asset)"
    }
    [System.IO.File]::WriteAllLines($ShaFile, $lines, (New-Object System.Text.UTF8Encoding($false)))

    Write-Host "==> Packaged release assets in ${DistDir}:"
    Get-ChildItem $DistDir | Select-Object Name, Length | Format-Table -AutoSize
}
