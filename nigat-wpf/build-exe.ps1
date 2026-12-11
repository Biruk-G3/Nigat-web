<#
.SYNOPSIS
  Builds Nigat (ንጋት) as a standalone self-contained single-file Nigat.exe
  that runs on any new Windows 10/11 PC without installing .NET 8 first.
.EXAMPLE
  .\build-exe.ps1
  .\build-exe.ps1 -Arch all
  .\build-exe.ps1 -SkipTests
#>
param(
  [ValidateSet("win-x64", "win-arm64", "all")]
  [string]$Arch = "win-x64",
  [switch]$SkipTests
)

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

Write-Host "Stopping any running Nigat instance..." -ForegroundColor DarkGray
Stop-Process -Name "Nigat" -Force -ErrorAction SilentlyContinue

if (-not $SkipTests) {
  Write-Host "`n[1/4] Running Nigat unit tests..." -ForegroundColor Cyan
  dotnet test Tests\Nigat.Tests.csproj -c Release
  if ($LASTEXITCODE -ne 0) { throw "Unit tests failed. Aborting EXE build." }
}

$targets = if ($Arch -eq "all") { @("win-x64", "win-arm64") } else { @($Arch) }
$distRoot = Join-Path $PSScriptRoot "dist"
if (!(Test-Path $distRoot)) { New-Item -ItemType Directory -Force -Path $distRoot | Out-Null }

foreach ($rid in $targets) {
  Write-Host "`n[2/4] Publishing self-contained single-file EXE ($rid)..." -ForegroundColor Cyan
  $outDir = Join-Path $distRoot "Nigat-Portable-$rid"
  if (Test-Path $outDir) { Remove-Item $outDir -Recurse -Force }

  dotnet publish Nigat.App.csproj `
    -c Release `
    -r $rid `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:IncludeAllContentForSelfExtract=true `
    -p:EnableCompressionInSingleFile=false `
    -p:PublishTrimmed=false `
    -p:PublishReadyToRun=false `
    -p:DebugSymbols=false `
    -p:DebugType=none `
    -o $outDir

  if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for $rid" }

  $exePath = Join-Path $outDir "Nigat.exe"
  if (!(Test-Path $exePath)) { throw "Expected Nigat.exe not found at $exePath" }

  $looseDlls = Get-ChildItem -Path $outDir -Filter "*.dll" -ErrorAction SilentlyContinue
  if ($looseDlls.Count -gt 0) {
    Write-Warning "Found loose DLLs alongside Nigat.exe ($($looseDlls.Name -join ', ')). Copy the ZIP when sharing."
  }

  # Copy one-click installer helpers alongside Nigat.exe
  $installPs1Src = Join-Path $PSScriptRoot "Installer\Install-Nigat.ps1"
  if (Test-Path $installPs1Src) {
    Copy-Item $installPs1Src (Join-Path $outDir "Install-Nigat.ps1") -Force
    $batContent = "@echo off`r`npowershell -NoProfile -ExecutionPolicy Bypass -File `"%~dp0Install-Nigat.ps1`"`r`npause`r`n"
    [System.IO.File]::WriteAllText((Join-Path $outDir "Install-Nigat.bat"), $batContent, [System.Text.Encoding]::ASCII)
  }

  $sizeMb = [Math]::Round((Get-Item $exePath).Length / 1MB, 1)
  if ($sizeMb -lt 30) { throw "Nigat.exe ($sizeMb MB) is unexpectedly small and may not be self-contained." }
  Write-Host "[3/4] Built standalone EXE ($sizeMb MB): $exePath" -ForegroundColor Green

  # Create shareable portable ZIP for copying to any new PC
  $zipPath = Join-Path $distRoot "Nigat-Portable-$rid.zip"
  if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
  Compress-Archive -Path (Join-Path $outDir "*") -DestinationPath $zipPath -CompressionLevel Optimal
  Write-Host "[4/4] Packaged portable ZIP: $zipPath" -ForegroundColor Green
}

# Optional: compile Inno Setup wizard EXE automatically if Inno Setup 6 is installed
$isccPaths = @(
  "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
  "${env:ProgramFiles}\Inno Setup 6\ISCC.exe"
)
$iscc = $isccPaths | Where-Object { Test-Path $_ } | Select-Object -First 1
$issPath = Join-Path $PSScriptRoot "Installer\NigatInstaller.iss"
if ($iscc -and (Test-Path $issPath) -and ($targets -contains "win-x64")) {
  Write-Host "`nInno Setup detected -> compiling Nigat-Setup-win-x64.exe..." -ForegroundColor Cyan
  & $iscc $issPath
}

Write-Host "`nDone! Copy dist\Nigat-Portable-win-x64\Nigat.exe (or the .zip) to any new Windows 10/11 PC and double-click to run." -ForegroundColor Yellow
