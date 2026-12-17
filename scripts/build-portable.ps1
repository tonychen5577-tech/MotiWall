param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",
    [string]$OutputDir = "",
    [switch]$SkipBuild,
    [switch]$Launch
)

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutputDir)) {
    $OutputDir = Join-Path $RepoRoot "dist\MotiWall"
}

$SlnPath = Join-Path $RepoRoot "src\Lively\Lively.sln"
$MsBuild = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
if (-not (Test-Path $MsBuild)) {
    $MsBuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
}

if (-not $SkipBuild) {
    Write-Host "[1/3] Building Lively.sln ($Configuration | x64)..." -ForegroundColor Cyan
    & $MsBuild $SlnPath /t:Restore,Build /p:Configuration=$Configuration /p:Platform=x64 /v:minimal /m
    if ($LASTEXITCODE -ne 0) {
        throw "MSBuild failed with exit code $LASTEXITCODE"
    }
}

Write-Host "[2/3] Stopping running MotiWall/Lively processes (if any)..." -ForegroundColor Cyan
Get-Process -Name "MotiWall", "Lively", "Lively.UI.WinUI", "Lively.Player.*" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 500

Write-Host "[3/3] Syncing portable build to $OutputDir..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

function Sync-Folder($Source, $Target) {
    if (-not (Test-Path $Source)) {
        Write-Warning "Source not found, skipping: $Source"
        return
    }
    New-Item -ItemType Directory -Force -Path $Target | Out-Null
    $null = robocopy $Source $Target /E /R:2 /W:1 /NFL /NDL /NJH /NJS /NP
    if ($LASTEXITCODE -ge 8) {
        throw "robocopy failed ($LASTEXITCODE): $Source -> $Target"
    }
}

function Sync-FirstExisting($Candidates, $Target) {
    foreach ($src in $Candidates) {
        if (Test-Path $src) {
            Sync-Folder $src $Target
            return
        }
    }
    Write-Warning "No source found for $Target"
}

# Core
Sync-FirstExisting @(
    (Join-Path $RepoRoot "src\Lively\Lively\bin\x64\$Configuration\net9.0-windows10.0.18362.0"),
    (Join-Path $RepoRoot "src\Lively\Lively\bin\$Configuration\net9.0-windows10.0.18362.0")
) $OutputDir

# WinUI UI
Sync-FirstExisting @(
    (Join-Path $RepoRoot "src\Lively\Lively.UI.WinUI\bin\x64\$Configuration\net9.0-windows10.0.22621.0"),
    (Join-Path $RepoRoot "src\Lively\Lively.UI.WinUI\bin\$Configuration\net9.0-windows10.0.22621.0")
) (Join-Path $OutputDir "plugins\UI")

# Players & Watchdog
Sync-FirstExisting @(
    (Join-Path $RepoRoot "src\Lively\Lively.Player.WebView2\bin\x64\$Configuration"),
    (Join-Path $RepoRoot "src\Lively\Lively.Player.WebView2\bin\$Configuration")
) (Join-Path $OutputDir "plugins\webview2")
Sync-FirstExisting @(
    (Join-Path $RepoRoot "src\Lively\Lively.Player.CefSharp\bin\x64\$Configuration"),
    (Join-Path $RepoRoot "src\Lively\Lively.Player.CefSharp\bin\$Configuration")
) (Join-Path $OutputDir "plugins\cef")
Sync-FirstExisting @(
    (Join-Path $RepoRoot "src\Lively\Lively.Player.Wmf\bin\x64\$Configuration"),
    (Join-Path $RepoRoot "src\Lively\Lively.Player.Wmf\bin\$Configuration")
) (Join-Path $OutputDir "plugins\wmf")
Sync-FirstExisting @(
    (Join-Path $RepoRoot "src\Lively\Lively.Player.Vlc\bin\x64\$Configuration"),
    (Join-Path $RepoRoot "src\Lively\Lively.Player.Vlc\bin\$Configuration")
) (Join-Path $OutputDir "plugins\vlc")
Sync-FirstExisting @(
    (Join-Path $RepoRoot "src\Lively\Lively.Utility.Watchdog\bin\x64\$Configuration"),
    (Join-Path $RepoRoot "src\Lively\Lively.Utility.Watchdog\bin\$Configuration")
) (Join-Path $OutputDir "plugins\Watchdog")

# Custom HTML wallpapers (without runtime cache)
$CustomDst = Join-Path $OutputDir "custom-wallpapers"
New-Item -ItemType Directory -Force -Path $CustomDst | Out-Null
Copy-Item (Join-Path $RepoRoot "custom-wallpapers\*.html") $CustomDst -Force -ErrorAction SilentlyContinue
Sync-Folder (Join-Path $RepoRoot "custom-wallpapers\desktop-hub") (Join-Path $CustomDst "desktop-hub")

# Remove legacy Lively.exe if present after rename to MotiWall.exe
Remove-Item (Join-Path $OutputDir "Lively.exe"), (Join-Path $OutputDir "Lively.dll"), (Join-Path $OutputDir "Lively.pdb"), (Join-Path $OutputDir "Lively.deps.json"), (Join-Path $OutputDir "Lively.runtimeconfig.json") -ErrorAction SilentlyContinue

$ExePath = Join-Path $OutputDir "MotiWall.exe"
Write-Host "Portable build ready: $ExePath" -ForegroundColor Green

if ($Launch) {
    Write-Host "Launching MotiWall.exe..." -ForegroundColor Cyan
    Start-Process -FilePath $ExePath -WorkingDirectory $OutputDir
}
