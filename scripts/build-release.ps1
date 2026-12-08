param(
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"

$dotnet = "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe"
if (-not (Test-Path $dotnet)) { $dotnet = "dotnet" }

$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root "dist"
$payload = Join-Path $dist "payload"
$setupName = "SeasonalDesktop-Setup-v$Version-x64.exe"
$zipName = "SeasonalDesktop-Portable-v$Version-x64.zip"

# Locate Inno Setup compiler (ISCC.exe)
$isccCandidates = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup 7\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 7\ISCC.exe"
)
$iscc = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) {
    $cmd = Get-Command iscc -ErrorAction SilentlyContinue
    if ($cmd) { $iscc = $cmd.Source }
}
if (-not $iscc) { throw "Inno Setup compiler (ISCC.exe) not found. Install Inno Setup 6+ from https://jrsoftware.org/isinfo.php" }

Write-Host "=== 1. Running Unit & Engine Tests ===" -ForegroundColor Cyan
& $dotnet test (Join-Path $root "Solstice.sln") -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw "Tests failed!" }

if (Test-Path $dist) { Remove-Item -Recurse -Force $dist }
New-Item -ItemType Directory -Force -Path $payload | Out-Null

Write-Host "=== 2. Publishing Self-Contained Solstice.exe (win-x64, v$Version) ===" -ForegroundColor Cyan
& $dotnet publish (Join-Path $root "src\Solstice.App\Solstice.App.csproj") `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=none -p:DebugSymbols=false `
    -p:Version=$Version `
    -o $payload --nologo
if ($LASTEXITCODE -ne 0) { throw "App publish failed!" }

Write-Host "=== 3. Compiling Inno Setup Installer ===" -ForegroundColor Cyan
& $iscc "/DMyAppVersion=$Version" (Join-Path $root "installer\SeasonalDesktop.iss")
if ($LASTEXITCODE -ne 0) { throw "Inno Setup compilation failed!" }

Write-Host "=== 4. Creating Portable ZIP ===" -ForegroundColor Cyan
Compress-Archive -Path (Join-Path $payload "*") -DestinationPath (Join-Path $dist $zipName) -Force

Write-Host "=== 5. Generating SHA256SUMS.txt ===" -ForegroundColor Cyan
$lines = foreach ($f in @($setupName, $zipName)) {
    $hash = (Get-FileHash (Join-Path $dist $f) -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $f"
}
$lines | Set-Content -Path (Join-Path $dist "SHA256SUMS.txt") -Encoding ASCII
Get-Content (Join-Path $dist "SHA256SUMS.txt")

Write-Host "=== Release Build Complete! ===" -ForegroundColor Green
Write-Host "Installer: $dist\$setupName"
Write-Host "Portable:  $dist\$zipName"
