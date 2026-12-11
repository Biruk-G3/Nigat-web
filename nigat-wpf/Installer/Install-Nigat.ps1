<#
.SYNOPSIS
  Installs Nigat.exe to the current user's LocalAppData\Programs\Nigat folder
  and creates Start Menu + Desktop shortcuts (no administrator privileges required).
#>
param(
  [switch]$Uninstall
)

$ErrorActionPreference = "Stop"
$installDir = Join-Path $env:LOCALAPPDATA "Programs\Nigat"
$targetExe = Join-Path $installDir "Nigat.exe"
$startMenuDir = Join-Path ([Environment]::GetFolderPath("StartMenu")) "Programs"
$startShortcut = Join-Path $startMenuDir "Nigat.lnk"
$desktopShortcut = Join-Path ([Environment]::GetFolderPath("Desktop")) "Nigat.lnk"

Stop-Process -Name "Nigat" -Force -ErrorAction SilentlyContinue

if ($Uninstall) {
  Remove-Item $startShortcut -Force -ErrorAction SilentlyContinue
  Remove-Item $desktopShortcut -Force -ErrorAction SilentlyContinue
  Remove-ItemProperty -Path "HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Run" -Name "Nigat" -ErrorAction SilentlyContinue
  if (Test-Path $installDir) { Remove-Item $installDir -Recurse -Force }
  Write-Host "Nigat has been uninstalled." -ForegroundColor Yellow
  exit 0
}

$sourceExe = Join-Path $PSScriptRoot "Nigat.exe"
if (!(Test-Path $sourceExe)) {
  throw "Nigat.exe was not found next to Install-Nigat.ps1 ($PSScriptRoot)."
}

New-Item -ItemType Directory -Force -Path $installDir | Out-Null
Copy-Item $sourceExe $targetExe -Force

$shell = New-Object -ComObject WScript.Shell
foreach ($lnkPath in @($startShortcut, $desktopShortcut)) {
  $lnk = $shell.CreateShortcut($lnkPath)
  $lnk.TargetPath = $targetExe
  $lnk.WorkingDirectory = $installDir
  $lnk.Description = "Nigat (ንጋት) — Windows Notch"
  $lnk.IconLocation = "$targetExe,0"
  $lnk.Save()
}

Write-Host "Installed Nigat to: $targetExe" -ForegroundColor Green
Write-Host "Created Start Menu & Desktop shortcuts." -ForegroundColor Cyan
Start-Process -FilePath $targetExe
