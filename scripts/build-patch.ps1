param(
    [Parameter(Mandatory = $true)]
    [string]$Version,
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [string]$BaselineDir = "",
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$DistRoot = Join-Path $RepoRoot "dist"
$PortableDir = Join-Path $DistRoot "MotiWall"
$CleanVersion = $Version.TrimStart('v', 'V')
$PatchZip = Join-Path $DistRoot "MotiWall-update-v$CleanVersion.zip"
$StagingDir = Join-Path $DistRoot "_patch_staging"

if (-not $SkipBuild) {
    $buildScript = Join-Path $PSScriptRoot "build-portable.ps1"
    & $buildScript -Configuration $Configuration
    if ($LASTEXITCODE -ne 0) {
        throw "build-portable.ps1 failed with exit code $LASTEXITCODE"
    }
}

if (-not (Test-Path $PortableDir)) {
    throw "Portable directory not found: $PortableDir"
}

if (Test-Path $StagingDir) { Remove-Item -Path $StagingDir -Recurse -Force }
if (Test-Path $PatchZip) { Remove-Item -Path $PatchZip -Force }
New-Item -ItemType Directory -Force -Path $StagingDir | Out-Null

$portablePrefixLen = $PortableDir.TrimEnd('\', '/').Length + 1
$allFiles = Get-ChildItem -Path $PortableDir -Recurse -File | Where-Object {
    $rel = $_.FullName.Substring($portablePrefixLen)
    -not ($rel -like "custom-wallpapers\cache\*") -and
    -not ($_.Extension -eq ".pdb")
}

$copied = 0
if (-not [string]::IsNullOrWhiteSpace($BaselineDir) -and (Test-Path $BaselineDir)) {
    Write-Host "[Patch] Diffing against baseline: $BaselineDir" -ForegroundColor Cyan
    foreach ($f in $allFiles) {
        $rel = $f.FullName.Substring($portablePrefixLen)
        $baseFile = Join-Path $BaselineDir $rel
        $changed = -not (Test-Path $baseFile)
        if (-not $changed) {
            $h1 = (Get-FileHash -Path $f.FullName -Algorithm SHA256).Hash
            $h2 = (Get-FileHash -Path $baseFile -Algorithm SHA256).Hash
            $changed = ($h1 -ne $h2)
        }
        if ($changed) {
            $dst = Join-Path $StagingDir $rel
            New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dst) | Out-Null
            Copy-Item -Path $f.FullName -Destination $dst -Force
            $copied++
        }
    }
}
else {
    Write-Host "[Patch] Packing core MotiWall + UI + WebView2 + custom-wallpapers (excluding cef/vlc/wmf)..." -ForegroundColor Cyan
    foreach ($f in $allFiles) {
        $rel = $f.FullName.Substring($portablePrefixLen)
        if ($rel -like "plugins\cef\*" -or $rel -like "plugins\vlc\*" -or $rel -like "plugins\wmf\*") {
            continue
        }
        $dst = Join-Path $StagingDir $rel
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dst) | Out-Null
        Copy-Item -Path $f.FullName -Destination $dst -Force
        $copied++
    }
}

if ($copied -eq 0) {
    Remove-Item -Path $StagingDir -Recurse -Force -ErrorAction SilentlyContinue
    throw "No changed files detected for patch."
}

Compress-Archive -Path (Join-Path $StagingDir "*") -DestinationPath $PatchZip -CompressionLevel Optimal -Force
Remove-Item -Path $StagingDir -Recurse -Force -ErrorAction SilentlyContinue

$sizeMb = [Math]::Round((Get-Item $PatchZip).Length / 1MB, 2)
Write-Host "Patch created: $PatchZip ($sizeMb MB, $copied files)" -ForegroundColor Green
Write-Host "Upload to GitHub Release: gh release create v$CleanVersion `"$PatchZip`" --title `"MotiWall v$CleanVersion`"" -ForegroundColor DarkGray
