param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",
    [string]$OutputDir = "",
    [switch]$FrameworkDependent,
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
    if ($Configuration -eq "Release") {
        $scFlag = if ($FrameworkDependent) { "false" } else { "true" }
        $coreOutArgs = if ($FrameworkDependent) { @("-o", (Join-Path $RepoRoot "src\Lively\Lively\bin\x64\Release\net9.0-windows10.0.18362.0\win-x64\publish-lite")) } else { @() }
        $uiOutArgs = if ($FrameworkDependent) { @("-o", (Join-Path $RepoRoot "src\Lively\Lively.UI.WinUI\bin\x64\Release\net9.0-windows10.0.22621.0\win-x64\publish-lite")) } else { @() }
        Write-Host "[1b/3] Publishing MotiWall & WinUI (win-x64, self-contained=$scFlag)..." -ForegroundColor Cyan
        & dotnet publish (Join-Path $RepoRoot "src\Lively\Lively\Lively.csproj") -c Release -r win-x64 --self-contained $scFlag /p:Platform=x64 @coreOutArgs
        if ($LASTEXITCODE -ne 0) { throw "dotnet publish Lively failed with exit code $LASTEXITCODE" }
        & dotnet publish (Join-Path $RepoRoot "src\Lively\Lively.UI.WinUI\Lively.UI.WinUI.csproj") -c Release -r win-x64 --self-contained $scFlag /p:Platform=x64 @uiOutArgs
        if ($LASTEXITCODE -ne 0) { throw "dotnet publish Lively.UI.WinUI failed with exit code $LASTEXITCODE" }
    }
}

Write-Host "[2/3] Stopping running MotiWall/Lively processes (if any)..." -ForegroundColor Cyan
Get-Process -Name "MotiWall", "MotiWall.*", "Lively", "Lively.*" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 500

Write-Host "[3/3] Syncing portable build to $OutputDir..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

function Sync-Folder($Source, $Target) {
    if (-not (Test-Path $Source)) {
        Write-Warning "Source not found, skipping: $Source"
        return
    }
    New-Item -ItemType Directory -Force -Path $Target | Out-Null
    $xdArgs = if ($FrameworkDependent) { @("/XD", (Join-Path $Source "win-x64")) } else { @() }
    $null = robocopy $Source $Target /E @xdArgs /R:2 /W:1 /NFL /NDL /NJH /NJS /NP
    if ($LASTEXITCODE -ge 8) {
        throw "robocopy failed ($LASTEXITCODE): $Source -> $Target"
    }
}

function Sync-FirstExisting($Candidates, $Target) {
    $existing = @($Candidates | Where-Object { Test-Path $_ })
    if ($existing.Count -eq 0) {
        Write-Warning "No source found for $Target"
        return
    }
    $best = $existing | Sort-Object {
        $latest = Get-ChildItem -Path $_ -File -Include *.dll,*.exe -ErrorAction SilentlyContinue | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
        if ($latest) { $latest.LastWriteTimeUtc } else { [datetime]::MinValue }
    } -Descending | Select-Object -First 1
    Sync-Folder $best $Target
}

# Core
if ($Configuration -eq "Release") {
    $CorePublishSub = if ($FrameworkDependent) { "publish-lite" } else { "publish" }
    $CorePublish = Join-Path $RepoRoot "src\Lively\Lively\bin\x64\Release\net9.0-windows10.0.18362.0\win-x64\$CorePublishSub"
    if (-not (Test-Path (Join-Path $CorePublish "MotiWall.exe"))) {
        throw "Core publish not found: $CorePublish"
    }
    Remove-Item (Join-Path $OutputDir "win-x64") -Recurse -Force -ErrorAction SilentlyContinue
    Sync-Folder $CorePublish $OutputDir
} else {
    $CoreCandidates = @(
        (Join-Path $RepoRoot "src\Lively\Lively\bin\x64\$Configuration\net9.0-windows10.0.18362.0"),
        (Join-Path $RepoRoot "src\Lively\Lively\bin\$Configuration\net9.0-windows10.0.18362.0")
    )
    Sync-FirstExisting $CoreCandidates $OutputDir
}

# WinUI UI
$UiDst = Join-Path $OutputDir "plugins\UI"
if ($Configuration -eq "Release") {
    $UiPublishSub = if ($FrameworkDependent) { "publish-lite" } else { "publish" }
    $UiPublish = Join-Path $RepoRoot "src\Lively\Lively.UI.WinUI\bin\x64\Release\net9.0-windows10.0.22621.0\win-x64\$UiPublishSub"
    if (-not (Test-Path (Join-Path $UiPublish "MotiWall.UI.WinUI.exe"))) {
        throw "UI publish not found: $UiPublish"
    }
    Remove-Item (Join-Path $UiDst "win-x64") -Recurse -Force -ErrorAction SilentlyContinue
    Sync-Folder $UiPublish $UiDst
} else {
    $UiCandidates = @(
        (Join-Path $RepoRoot "src\Lively\Lively.UI.WinUI\bin\x64\$Configuration\net9.0-windows10.0.22621.0"),
        (Join-Path $RepoRoot "src\Lively\Lively.UI.WinUI\bin\$Configuration\net9.0-windows10.0.22621.0")
    )
    Sync-FirstExisting $UiCandidates $UiDst
}

# Players & Watchdog
Sync-FirstExisting @(
    (Join-Path $RepoRoot "src\Lively\Lively.Player.WebView2\bin\x64\$Configuration"),
    (Join-Path $RepoRoot "src\Lively\Lively.Player.WebView2\bin\$Configuration")
) (Join-Path $OutputDir "plugins\webview2")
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

# Slim down portable build: remove unused CEF (405MB), 32-bit VLC (win-x86), and Release PDBs
Remove-Item (Join-Path $OutputDir "plugins\cef") -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item (Join-Path $OutputDir "plugins\vlc\libvlc\win-x86") -Recurse -Force -ErrorAction SilentlyContinue
if ($Configuration -eq "Release") {
    Get-ChildItem -Path $OutputDir -Recurse -Filter "*.pdb" -File -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
}

# Custom HTML wallpapers (without runtime cache)
$CustomSrcHub = Join-Path $RepoRoot "custom-wallpapers\desktop-hub"
$CustomSrcHubZip = Join-Path $RepoRoot "custom-wallpapers\desktop-hub.zip"
if (Test-Path $CustomSrcHub) {
    Remove-Item $CustomSrcHubZip -Force -ErrorAction SilentlyContinue
    Push-Location $CustomSrcHub
    tar.exe -a -c -f $CustomSrcHubZip *
    Pop-Location
}
$CustomDst = Join-Path $OutputDir "custom-wallpapers"
New-Item -ItemType Directory -Force -Path $CustomDst | Out-Null
Copy-Item (Join-Path $RepoRoot "custom-wallpapers\*.html") $CustomDst -Force -ErrorAction SilentlyContinue
Copy-Item $CustomSrcHubZip $CustomDst -Force -ErrorAction SilentlyContinue
Sync-Folder $CustomSrcHub (Join-Path $CustomDst "desktop-hub")

# Remove legacy Lively.* binaries if present after rename to MotiWall.*
Remove-Item (Join-Path $OutputDir "Lively.exe"), (Join-Path $OutputDir "Lively.dll"), (Join-Path $OutputDir "Lively.pdb"), (Join-Path $OutputDir "Lively.deps.json"), (Join-Path $OutputDir "Lively.runtimeconfig.json") -ErrorAction SilentlyContinue
Remove-Item (Join-Path $UiDst "Lively.UI.WinUI.*"), (Join-Path $OutputDir "plugins\webview2\Lively.Player.WebView2.*"), (Join-Path $OutputDir "plugins\Watchdog\Lively.Utility.Watchdog.*"), (Join-Path $OutputDir "plugins\wmf\Lively.Player.Wmf.*"), (Join-Path $OutputDir "plugins\vlc\Lively.Player.Vlc.*") -ErrorAction SilentlyContinue

# Verify self-contained runtimeconfig.json when building Release portable
if ($Configuration -eq "Release" -and -not $FrameworkDependent) {
    foreach ($rc in @((Join-Path $OutputDir "MotiWall.runtimeconfig.json"), (Join-Path $UiDst "MotiWall.UI.WinUI.runtimeconfig.json"))) {
        if (-not ((Get-Content $rc -Raw) -match '"includedFrameworks"')) {
            throw "Expected self-contained runtimeconfig.json (includedFrameworks) at $rc"
        }
    }
}

$ExePath = Join-Path $OutputDir "MotiWall.exe"
Write-Host "Portable build ready: $ExePath" -ForegroundColor Green

if ($Launch) {
    Write-Host "Launching MotiWall.exe..." -ForegroundColor Cyan
    Start-Process -FilePath $ExePath -WorkingDirectory $OutputDir
}
