# Nigat (ንጋት) — Windows Notch for Ethiopian Developers

> Phase 8: Single-File Publish Hardening, Production Deployment & MVP README (.NET 8 / WPF / Win32)

## Build, Test & Run (Windows 10 / 11)

```powershell
cd nigat-wpf
dotnet test
dotnet run --project Nigat.App.csproj
```

### Production Standalone EXE (Runs on Any New Windows 10 / 11 PC)

Run from **Command Prompt**, **PowerShell**, or double-click `build-exe.cmd`:
```powershell
cd nigat-wpf
.\build-exe.cmd
```
(Or directly in PowerShell: `powershell -ExecutionPolicy Bypass -File .\build-exe.ps1`)
This runs unit tests, publishes a **self-contained single-file** `Nigat.exe` (bundling .NET 8 Desktop Runtime, WPF, NAudio, Dawn icon, Ethiopic fonts, and Ethiopian holidays) into `dist\Nigat-Portable-win-x64\Nigat.exe`, and packages `dist\Nigat-Portable-win-x64.zip` with `Install-Nigat.bat`.

Manual CLI equivalent:
```powershell
dotnet publish Nigat.App.csproj -p:PublishProfile=win-x64 -o .\dist\Nigat-Portable-win-x64
```
For ARM64 Windows laptops (Snapdragon X):
```powershell
.\build-exe.ps1 -Arch win-arm64
```

### Application Icon (Dawn / ንጋት)
- `Assets\app.ico`: Multi-resolution Windows icon (16, 32, 48, 64, 128, 256 px) featuring the golden dawn rising sun over an obsidian horizon notch.
- Embedded as both `<ApplicationIcon>` and `Nigat.Assets.app.ico` so standalone `Nigat.exe` works with zero sidecar files.
- Loaded automatically by `TrayIconService` for the Windows taskbar notification area.

### Issuing Production Licenses (299 ETB / Mo -> @BirukGII)

```powershell
cd nigat-wpf\Tools\LicenseIssuer
dotnet run -- issue --to "Customer Name" --id "NG-2026-0001" --edition "Pro"
```

## Phase 7 Verification Checklist

1. **7-Day Trial Status & Redundant Stores:** First launch records UTC start timestamp redundantly under DPAPI (`%APPDATA%\Nigat\trial.dat`) and `HKCU\Software\Nigat\TrialState`. Home panel badge and System Tray show `Trial · 7d left` / `Trial: 7 days left`.
2. **Last-2-Days Pill Reminder:** Days 5–6 show a gentle pill swell reminder at most once per UTC day without blocking panel usage.
3. **Tamper & Expiry Lock Mode:** Rolling the system clock back beyond 1 day expires the trial immediately; on expiry, the bottom dock collapses and the notch locks onto **LicensePanel** with Telebirr / CBE Birr / Bank instructions, key entry, and **"Export my data"**.
4. **Offline Key Activation:** Issuing a `NIGAT-...` key from `Tools\LicenseIssuer` and pasting it into **LicensePanel**, **Settings**, or **First-Launch Setup** unlocks full access live without restarting and verifies 100% offline.
5. **Unit Tests:** `dotnet test` passes `TrialAndLicenseTests` alongside all Phase 1–6 test suites.
