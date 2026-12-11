import slnContent from '../../nigat-wpf/Nigat.sln?raw';
import csprojContent from '../../nigat-wpf/Nigat.App.csproj?raw';
import manifestContent from '../../nigat-wpf/App/app.manifest?raw';
import appXamlContent from '../../nigat-wpf/App/App.xaml?raw';
import appCsContent from '../../nigat-wpf/App/App.xaml.cs?raw';
import tokensContent from '../../nigat-wpf/App/Resources/BrandTokens.xaml?raw';
import win32Content from '../../nigat-wpf/Core/Win32Interop.cs?raw';
import positionerContent from '../../nigat-wpf/Core/DisplayPositioner.cs?raw';
import springContent from '../../nigat-wpf/Core/SpringPhysics.cs?raw';
import hoverContent from '../../nigat-wpf/Core/HoverTracker.cs?raw';
import fullscreenContent from '../../nigat-wpf/Core/FullscreenDetector.cs?raw';
import calendarContent from '../../nigat-wpf/Core/EthiopianCalendarService.cs?raw';
import hotkeyParserContent from '../../nigat-wpf/Core/GlobalHotkeyParser.cs?raw';
import hotkeyServiceContent from '../../nigat-wpf/Core/GlobalHotkeyService.cs?raw';
import notchXamlContent from '../../nigat-wpf/Core/NotchWindow.xaml?raw';
import notchCsContent from '../../nigat-wpf/Core/NotchWindow.xaml.cs?raw';
import settingsModelContent from '../../nigat-wpf/Settings/NigatSettings.cs?raw';
import settingsServiceContent from '../../nigat-wpf/Settings/SettingsService.cs?raw';
import panelOrderHelperContent from '../../nigat-wpf/Settings/PanelOrderHelper.cs?raw';
import settingsWindowXamlContent from '../../nigat-wpf/Settings/SettingsWindow.xaml?raw';
import settingsWindowCsContent from '../../nigat-wpf/Settings/SettingsWindow.xaml.cs?raw';
import firstLaunchXamlContent from '../../nigat-wpf/Settings/FirstLaunchWindow.xaml?raw';
import firstLaunchCsContent from '../../nigat-wpf/Settings/FirstLaunchWindow.xaml.cs?raw';
import ipanelContent from '../../nigat-wpf/Panels/IPanel.cs?raw';
import homePanelXamlContent from '../../nigat-wpf/Panels/HomePanel.xaml?raw';
import homePanelCsContent from '../../nigat-wpf/Panels/HomePanel.xaml.cs?raw';
import timersPanelXamlContent from '../../nigat-wpf/Panels/TimersPanel.xaml?raw';
import timersPanelCsContent from '../../nigat-wpf/Panels/TimersPanel.xaml.cs?raw';
import notesPanelXamlContent from '../../nigat-wpf/Panels/NotesPanel.xaml?raw';
import notesPanelCsContent from '../../nigat-wpf/Panels/NotesPanel.xaml.cs?raw';
import musicPanelXamlContent from '../../nigat-wpf/Panels/MusicPanel.xaml?raw';
import musicPanelCsContent from '../../nigat-wpf/Panels/MusicPanel.xaml.cs?raw';
import powerPanelXamlContent from '../../nigat-wpf/Panels/PowerPanel.xaml?raw';
import powerPanelCsContent from '../../nigat-wpf/Panels/PowerPanel.xaml.cs?raw';
import statsPanelXamlContent from '../../nigat-wpf/Panels/StatsPanel.xaml?raw';
import statsPanelCsContent from '../../nigat-wpf/Panels/StatsPanel.xaml.cs?raw';
import soundsPanelXamlContent from '../../nigat-wpf/Panels/SoundsPanel.xaml?raw';
import soundsPanelCsContent from '../../nigat-wpf/Panels/SoundsPanel.xaml.cs?raw';
import licensePanelXamlContent from '../../nigat-wpf/Panels/LicensePanel.xaml?raw';
import licensePanelCsContent from '../../nigat-wpf/Panels/LicensePanel.xaml.cs?raw';
import timerServiceContent from '../../nigat-wpf/Services/TimerService.cs?raw';
import notesServiceContent from '../../nigat-wpf/Services/NotesService.cs?raw';
import mediaServiceContent from '../../nigat-wpf/Services/MediaService.cs?raw';
import systemVolumeServiceContent from '../../nigat-wpf/Services/SystemVolumeService.cs?raw';
import powerServiceContent from '../../nigat-wpf/Services/PowerService.cs?raw';
import systemStatsServiceContent from '../../nigat-wpf/Services/SystemStatsService.cs?raw';
import ambientSoundServiceContent from '../../nigat-wpf/Services/AmbientSoundService.cs?raw';
import quickControlsServiceContent from '../../nigat-wpf/Services/QuickControlsService.cs?raw';
import screenTimeServiceContent from '../../nigat-wpf/Services/ScreenTimeService.cs?raw';
import weatherServiceContent from '../../nigat-wpf/Services/WeatherService.cs?raw';
import clipboardServiceContent from '../../nigat-wpf/Services/ClipboardService.cs?raw';
import downloadsShelfConverterServiceContent from '../../nigat-wpf/Services/DownloadsShelfConverterService.cs?raw';
import workspaceDataServiceContent from '../../nigat-wpf/Services/WorkspaceDataService.cs?raw';
import volumePanelXamlContent from '../../nigat-wpf/Panels/VolumePanel.xaml?raw';
import volumePanelCsContent from '../../nigat-wpf/Panels/VolumePanel.xaml.cs?raw';
import calendarPanelXamlContent from '../../nigat-wpf/Panels/CalendarPanel.xaml?raw';
import calendarPanelCsContent from '../../nigat-wpf/Panels/CalendarPanel.xaml.cs?raw';
import clipboardPanelXamlContent from '../../nigat-wpf/Panels/ClipboardPanel.xaml?raw';
import clipboardPanelCsContent from '../../nigat-wpf/Panels/ClipboardPanel.xaml.cs?raw';
import downloadsPanelXamlContent from '../../nigat-wpf/Panels/DownloadsPanel.xaml?raw';
import downloadsPanelCsContent from '../../nigat-wpf/Panels/DownloadsPanel.xaml.cs?raw';
import quickControlsPanelXamlContent from '../../nigat-wpf/Panels/QuickControlsPanel.xaml?raw';
import quickControlsPanelCsContent from '../../nigat-wpf/Panels/QuickControlsPanel.xaml.cs?raw';
import shelfPanelXamlContent from '../../nigat-wpf/Panels/ShelfPanel.xaml?raw';
import shelfPanelCsContent from '../../nigat-wpf/Panels/ShelfPanel.xaml.cs?raw';
import converterPanelXamlContent from '../../nigat-wpf/Panels/ConverterPanel.xaml?raw';
import converterPanelCsContent from '../../nigat-wpf/Panels/ConverterPanel.xaml.cs?raw';
import screenTimePanelXamlContent from '../../nigat-wpf/Panels/ScreenTimePanel.xaml?raw';
import screenTimePanelCsContent from '../../nigat-wpf/Panels/ScreenTimePanel.xaml.cs?raw';
import weatherPanelXamlContent from '../../nigat-wpf/Panels/WeatherPanel.xaml?raw';
import weatherPanelCsContent from '../../nigat-wpf/Panels/WeatherPanel.xaml.cs?raw';
import linksPanelXamlContent from '../../nigat-wpf/Panels/LinksPanel.xaml?raw';
import linksPanelCsContent from '../../nigat-wpf/Panels/LinksPanel.xaml.cs?raw';
import emojiPanelXamlContent from '../../nigat-wpf/Panels/EmojiPanel.xaml?raw';
import emojiPanelCsContent from '../../nigat-wpf/Panels/EmojiPanel.xaml.cs?raw';
import colorPanelXamlContent from '../../nigat-wpf/Panels/ColorPanel.xaml?raw';
import colorPanelCsContent from '../../nigat-wpf/Panels/ColorPanel.xaml.cs?raw';
import messagePanelXamlContent from '../../nigat-wpf/Panels/MessagePanel.xaml?raw';
import messagePanelCsContent from '../../nigat-wpf/Panels/MessagePanel.xaml.cs?raw';
import snippetsPanelXamlContent from '../../nigat-wpf/Panels/SnippetsPanel.xaml?raw';
import snippetsPanelCsContent from '../../nigat-wpf/Panels/SnippetsPanel.xaml.cs?raw';
import scratchpadPanelXamlContent from '../../nigat-wpf/Panels/ScratchpadPanel.xaml?raw';
import scratchpadPanelCsContent from '../../nigat-wpf/Panels/ScratchpadPanel.xaml.cs?raw';
import startupServiceContent from '../../nigat-wpf/Services/StartupService.cs?raw';
import themeServiceContent from '../../nigat-wpf/Services/ThemeService.cs?raw';
import trayIconServiceContent from '../../nigat-wpf/Services/TrayIconService.cs?raw';
import trialServiceContent from '../../nigat-wpf/Services/TrialService.cs?raw';
import windowsTrialStoresContent from '../../nigat-wpf/Services/WindowsTrialStores.cs?raw';
import licenseTokenCodecContent from '../../nigat-wpf/Services/LicenseTokenCodec.cs?raw';
import licenseServiceContent from '../../nigat-wpf/Services/LicenseService.cs?raw';
import windowsLicenseStoreContent from '../../nigat-wpf/Services/WindowsLicenseStore.cs?raw';
import dataExportServiceContent from '../../nigat-wpf/Services/DataExportService.cs?raw';
import cloudSyncServiceContent from '../../nigat-wpf/Services/CloudSyncService.cs?raw';
import qrMatrixGeneratorContent from '../../nigat-wpf/Services/QrMatrixGenerator.cs?raw';
import phoneRemoteServerContent from '../../nigat-wpf/Services/PhoneRemoteServer.cs?raw';
import portWatcherServiceContent from '../../nigat-wpf/Services/PortWatcherService.cs?raw';
import devToolsServiceContent from '../../nigat-wpf/Services/DevToolsService.cs?raw';
import macroServiceContent from '../../nigat-wpf/Services/MacroService.cs?raw';
import remotePanelXamlContent from '../../nigat-wpf/Panels/RemotePanel.xaml?raw';
import remotePanelCsContent from '../../nigat-wpf/Panels/RemotePanel.xaml.cs?raw';
import portsPanelXamlContent from '../../nigat-wpf/Panels/PortsPanel.xaml?raw';
import portsPanelCsContent from '../../nigat-wpf/Panels/PortsPanel.xaml.cs?raw';
import devToolsPanelXamlContent from '../../nigat-wpf/Panels/DevToolsPanel.xaml?raw';
import devToolsPanelCsContent from '../../nigat-wpf/Panels/DevToolsPanel.xaml.cs?raw';
import macrosPanelXamlContent from '../../nigat-wpf/Panels/MacrosPanel.xaml?raw';
import macrosPanelCsContent from '../../nigat-wpf/Panels/MacrosPanel.xaml.cs?raw';
import locServiceContent from '../../nigat-wpf/Localization/LocalizationService.cs?raw';
import stringsEnContent from '../../nigat-wpf/Localization/Strings.resx?raw';
import stringsAmContent from '../../nigat-wpf/Localization/Strings.am.resx?raw';
import holidaysContent from '../../nigat-wpf/Assets/holidays.json?raw';
import testsCsprojContent from '../../nigat-wpf/Tests/Nigat.Tests.csproj?raw';
import springTestsContent from '../../nigat-wpf/Tests/SpringPhysicsTests.cs?raw';
import calendarTestsContent from '../../nigat-wpf/Tests/EthiopianCalendarTests.cs?raw';
import timerNotesTestsContent from '../../nigat-wpf/Tests/TimerAndNotesTests.cs?raw';
import powerTestsContent from '../../nigat-wpf/Tests/PowerServiceTests.cs?raw';
import settingsHotkeyTestsContent from '../../nigat-wpf/Tests/SettingsAndHotkeyTests.cs?raw';
import trialLicenseTestsContent from '../../nigat-wpf/Tests/TrialAndLicenseTests.cs?raw';
import devToolsAndRemoteTestsContent from '../../nigat-wpf/Tests/DevToolsAndRemoteTests.cs?raw';
import issuerCsprojContent from '../../nigat-wpf/Tools/LicenseIssuer/LicenseIssuer.csproj?raw';
import issuerProgramContent from '../../nigat-wpf/Tools/LicenseIssuer/Program.cs?raw';
import issuerReadmeContent from '../../nigat-wpf/Tools/LicenseIssuer/README.md?raw';
import buildExePs1Content from '../../nigat-wpf/build-exe.ps1?raw';
import buildExeCmdContent from '../../nigat-wpf/build-exe.cmd?raw';
import pubxmlX64Content from '../../nigat-wpf/Properties/PublishProfiles/win-x64.pubxml?raw';
import pubxmlArm64Content from '../../nigat-wpf/Properties/PublishProfiles/win-arm64.pubxml?raw';
import installNigatPs1Content from '../../nigat-wpf/Installer/Install-Nigat.ps1?raw';
import innoSetupContent from '../../nigat-wpf/Installer/NigatInstaller.iss?raw';
import readmeContent from '../../nigat-wpf/README.md?raw';

export interface SolutionFile {
  path: string;
  name: string;
  folder: string;
  language: 'csharp' | 'xml' | 'markdown' | 'sln' | 'json' | 'powershell' | 'ini' | 'batch';
  summary: string;
  content: string;
}

export const SOLUTION_FILES: SolutionFile[] = [
  {
    path: 'Nigat.sln',
    name: 'Nigat.sln',
    folder: 'root',
    language: 'sln',
    summary: 'Visual Studio / dotnet CLI solution referencing Nigat.App and Nigat.Tests.',
    content: slnContent,
  },
  {
    path: 'Nigat.App.csproj',
    name: 'Nigat.App.csproj',
    folder: 'root',
    language: 'xml',
    summary: '.NET 8 WPF + WinForms tray project bundling Noto Sans Ethiopic fonts and holidays.json.',
    content: csprojContent,
  },
  {
    path: 'App/app.manifest',
    name: 'app.manifest',
    folder: 'App',
    language: 'xml',
    summary: 'PerMonitorV2 DPI awareness and non-elevated Windows 10/11 manifest.',
    content: manifestContent,
  },
  {
    path: 'App/App.xaml',
    name: 'App.xaml',
    folder: 'App',
    language: 'xml',
    summary: 'WPF application definition with explicit shutdown for tray lifecycle.',
    content: appXamlContent,
  },
  {
    path: 'App/App.xaml.cs',
    name: 'App.xaml.cs',
    folder: 'App',
    language: 'csharp',
    summary: 'Startup wiring SettingsService, StartupService, TrayIconService, NotchWindow, and onboarding.',
    content: appCsContent,
  },
  {
    path: 'App/Resources/BrandTokens.xaml',
    name: 'BrandTokens.xaml',
    folder: 'App/Resources',
    language: 'xml',
    summary: 'Brand palette, Ethiopic fonts, border-only hover buttons, and dark TextBox style.',
    content: tokensContent,
  },
  {
    path: 'Settings/NigatSettings.cs',
    name: 'NigatSettings.cs',
    folder: 'Settings',
    language: 'csharp',
    summary: 'Pure .NET 8 persisted configuration model with defaults and bounds normalization.',
    content: settingsModelContent,
  },
  {
    path: 'Settings/SettingsService.cs',
    name: 'SettingsService.cs',
    folder: 'Settings',
    language: 'csharp',
    summary: 'Atomic UTF-8 JSON persistence in %APPDATA%\\Nigat\\settings.json.',
    content: settingsServiceContent,
  },
  {
    path: 'Settings/PanelOrderHelper.cs',
    name: 'PanelOrderHelper.cs',
    folder: 'Settings',
    language: 'csharp',
    summary: 'Shared drag-and-drop panel ordering rows and combo helpers synced across Setup and Settings.',
    content: panelOrderHelperContent,
  },
  {
    path: 'Settings/SettingsWindow.xaml',
    name: 'SettingsWindow.xaml',
    folder: 'Settings',
    language: 'xml',
    summary: 'System-themed settings dialog for language, calendar, dock order, monitor, and hotkey.',
    content: settingsWindowXamlContent,
  },
  {
    path: 'Settings/SettingsWindow.xaml.cs',
    name: 'SettingsWindow.xaml.cs',
    folder: 'Settings',
    language: 'csharp',
    summary: 'Live settings editor with monitor enumeration, hotkey capture, and panel reordering.',
    content: settingsWindowCsContent,
  },
  {
    path: 'Settings/FirstLaunchWindow.xaml',
    name: 'FirstLaunchWindow.xaml',
    folder: 'Settings',
    language: 'xml',
    summary: 'System-themed first-launch onboarding setup window.',
    content: firstLaunchXamlContent,
  },
  {
    path: 'Settings/FirstLaunchWindow.xaml.cs',
    name: 'FirstLaunchWindow.xaml.cs',
    folder: 'Settings',
    language: 'csharp',
    summary: 'First-launch wizard configuring defaults, startup, and optional license key stub.',
    content: firstLaunchCsContent,
  },
  {
    path: 'Services/TrayIconService.cs',
    name: 'TrayIconService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'System tray NotifyIcon with Dawn Gold sun icon and localized Toggle/Pause/Settings/Startup/Quit menu.',
    content: trayIconServiceContent,
  },
  {
    path: 'Services/StartupService.cs',
    name: 'StartupService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Non-admin HKCU Run registry toggle for launching Nigat with Windows.',
    content: startupServiceContent,
  },
  {
    path: 'Services/ThemeService.cs',
    name: 'ThemeService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Built-in Nigat themes (Obsidian Gold, Abyssinian Emerald, Midnight Sapphire, Axum Crimson, Teff Mocha) with live brush switching.',
    content: themeServiceContent,
  },
  {
    path: 'Services/TimerService.cs',
    name: 'TimerService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Deterministic Pomodoro, Countdown, and Stopwatch engine with completion events.',
    content: timerServiceContent,
  },
  {
    path: 'Services/NotesService.cs',
    name: 'NotesService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Crash-safe atomic UTF-8 persistence in %APPDATA%\\Nigat\\notes.json.',
    content: notesServiceContent,
  },
  {
    path: 'Services/MediaService.cs',
    name: 'MediaService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Windows GSMTC session wrapper fetching track metadata, frozen album art, and controls.',
    content: mediaServiceContent,
  },
  {
    path: 'Services/SystemVolumeService.cs',
    name: 'SystemVolumeService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'NAudio.Wasapi Core Audio controller for +/-5% volume stepping and mute toggle.',
    content: systemVolumeServiceContent,
  },
  {
    path: 'Services/PowerService.cs',
    name: 'PowerService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'GetSystemPowerStatus monitor with AC->battery power-cut and low/critical alert latches.',
    content: powerServiceContent,
  },
  {
    path: 'Services/SystemStatsService.cs',
    name: 'SystemStatsService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Real-time CPU %, RAM, and Disk telemetry via Win32 GetSystemTimes and GlobalMemoryStatusEx.',
    content: systemStatsServiceContent,
  },
  {
    path: 'Services/AmbientSoundService.cs',
    name: 'AmbientSoundService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Procedural looping 8-soundscape generator + sleep fade timer via Win32 winmm.',
    content: ambientSoundServiceContent,
  },
  {
    path: 'Services/QuickControlsService.cs',
    name: 'QuickControlsService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Keep Awake, Windows Dark/Light Theme, Explorer Hidden Files, and LockWorkStation utilities.',
    content: quickControlsServiceContent,
  },
  {
    path: 'Services/ScreenTimeService.cs',
    name: 'ScreenTimeService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Local foreground window tracker persisted atomically to %APPDATA%\\Nigat\\screentime.json.',
    content: screenTimeServiceContent,
  },
  {
    path: 'Services/WeatherService.cs',
    name: 'WeatherService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Live Open-Meteo weather client (Addis Ababa default + city search + local cache).',
    content: weatherServiceContent,
  },
  {
    path: 'Services/ClipboardService.cs',
    name: 'ClipboardService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Clipboard text and link history watcher with pinning and filterable lookup.',
    content: clipboardServiceContent,
  },
  {
    path: 'Services/DownloadsShelfConverterService.cs',
    name: 'DownloadsShelfConverterService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Downloads scanner, temporary file shelf, WPF WIC image converter, and GDI pixel sampler.',
    content: downloadsShelfConverterServiceContent,
  },
  {
    path: 'Services/WorkspaceDataService.cs',
    name: 'WorkspaceDataService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Atomic store for Reminders, Quick Links, Snippets, Multi-Notes, Scratchpad, and Banner.',
    content: workspaceDataServiceContent,
  },
  {
    path: 'Services/TrialService.cs',
    name: 'TrialService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Offline 7-day trial engine with dual-store reconciliation and clock-rollback tamper detection.',
    content: trialServiceContent,
  },
  {
    path: 'Services/WindowsTrialStores.cs',
    name: 'WindowsTrialStores.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Redundant DPAPI file (%APPDATA%\\Nigat\\trial.dat) and HKCU Registry trial stores.',
    content: windowsTrialStoresContent,
  },
  {
    path: 'Services/LicenseTokenCodec.cs',
    name: 'LicenseTokenCodec.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Compact ECDSA NIST P-256 + CRC16-CCITT + Base32 token codec (NIGAT-XXXX-...).',
    content: licenseTokenCodecContent,
  },
  {
    path: 'Services/LicenseService.cs',
    name: 'LicenseService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Offline ECDSA verification, machine hash binding, and optional HTTPS revocation refresh.',
    content: licenseServiceContent,
  },
  {
    path: 'Services/WindowsLicenseStore.cs',
    name: 'WindowsLicenseStore.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'DPAPI license persistence in %APPDATA%\\Nigat\\license.dat plus read-only MachineGuid.',
    content: windowsLicenseStoreContent,
  },
  {
    path: 'Services/DataExportService.cs',
    name: 'DataExportService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'UTF-8 notes exporter always accessible even when trial expires.',
    content: dataExportServiceContent,
  },
  {
    path: 'Services/CloudSyncService.cs',
    name: 'CloudSyncService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Zero-login Firestore REST sync for trial registration, subscription entitlement, 72h grace, and revocations.',
    content: cloudSyncServiceContent,
  },
  {
    path: 'Services/QrMatrixGenerator.cs',
    name: 'QrMatrixGenerator.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Self-contained QR Code Version 1–4 Byte-mode ECC-L matrix generator with zero NuGet dependencies.',
    content: qrMatrixGeneratorContent,
  },
  {
    path: 'Services/PhoneRemoteServer.cs',
    name: 'PhoneRemoteServer.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Zero-admin user-space TcpListener LAN HTTP server with 6-digit PIN pairing, lockout, and embedded mobile SPA.',
    content: phoneRemoteServerContent,
  },
  {
    path: 'Services/PortWatcherService.cs',
    name: 'PortWatcherService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Win32 GetExtendedTcpTable localhost/LAN port inspector with dev-port highlighting and safe PID termination.',
    content: portWatcherServiceContent,
  },
  {
    path: 'Services/DevToolsService.cs',
    name: 'DevToolsService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Offline developer utilities: JWT decoder, JSON formatter, Base64 UTF-8, UUID v4/v7, and Unix/Ethiopian timestamps.',
    content: devToolsServiceContent,
  },
  {
    path: 'Services/MacroService.cs',
    name: 'MacroService.cs',
    folder: 'Services',
    language: 'csharp',
    summary: 'Atomic JSON workspace macro presets and custom command runner in %APPDATA%\\Nigat\\macros.json.',
    content: macroServiceContent,
  },
  {
    path: 'Panels/IPanel.cs',
    name: 'IPanel.cs',
    folder: 'Panels',
    language: 'csharp',
    summary: 'Modular panel contract with per-panel expanded dimensions and line icon geometry.',
    content: ipanelContent,
  },
  {
    path: 'Panels/HomePanel.xaml',
    name: 'HomePanel.xaml',
    folder: 'Panels',
    language: 'xml',
    summary: 'Home panel UI with Ethiopian date, clock, holiday, and timer/music quick glance.',
    content: homePanelXamlContent,
  },
  {
    path: 'Panels/HomePanel.xaml.cs',
    name: 'HomePanel.xaml.cs',
    folder: 'Panels',
    language: 'csharp',
    summary: 'Home panel logic supporting primary calendar preference and clock/language switching.',
    content: homePanelCsContent,
  },
  {
    path: 'Panels/TimersPanel.xaml',
    name: 'TimersPanel.xaml',
    folder: 'Panels',
    language: 'xml',
    summary: 'Timers UI for Pomodoro (with task name), Countdown presets, and Stopwatch.',
    content: timersPanelXamlContent,
  },
  {
    path: 'Panels/TimersPanel.xaml.cs',
    name: 'TimersPanel.xaml.cs',
    folder: 'Panels',
    language: 'csharp',
    summary: 'Timers panel bindings to TimerService.',
    content: timersPanelCsContent,
  },
  {
    path: 'Panels/NotesPanel.xaml',
    name: 'NotesPanel.xaml',
    folder: 'Panels',
    language: 'xml',
    summary: 'Amharic-safe multi-line plain-text notes editor.',
    content: notesPanelXamlContent,
  },
  {
    path: 'Panels/NotesPanel.xaml.cs',
    name: 'NotesPanel.xaml.cs',
    folder: 'Panels',
    language: 'csharp',
    summary: 'Debounced auto-save notes panel backed by NotesService.',
    content: notesPanelCsContent,
  },
  {
    path: 'Panels/MusicPanel.xaml',
    name: 'MusicPanel.xaml',
    folder: 'Panels',
    language: 'xml',
    summary: 'Now Playing UI with album art, track progress bar, volume, and transport controls.',
    content: musicPanelXamlContent,
  },
  {
    path: 'Panels/MusicPanel.xaml.cs',
    name: 'MusicPanel.xaml.cs',
    folder: 'Panels',
    language: 'csharp',
    summary: 'Music panel wired to MediaService GSMTC playback and SystemVolumeService.',
    content: musicPanelCsContent,
  },
  {
    path: 'Panels/PowerPanel.xaml',
    name: 'PowerPanel.xaml',
    folder: 'Panels',
    language: 'xml',
    summary: 'Power & battery view with status dot, power-cut alert toggle, and threshold steppers.',
    content: powerPanelXamlContent,
  },
  {
    path: 'Panels/PowerPanel.xaml.cs',
    name: 'PowerPanel.xaml.cs',
    folder: 'Panels',
    language: 'csharp',
    summary: 'Power panel logic persisting alert toggles and thresholds via SettingsService.',
    content: powerPanelCsContent,
  },
  {
    path: 'Panels/StatsPanel.xaml',
    name: 'StatsPanel.xaml',
    folder: 'Panels',
    language: 'xml',
    summary: 'System Telemetry panel displaying live CPU %, RAM used/total GB, and disk free space.',
    content: statsPanelXamlContent,
  },
  {
    path: 'Panels/StatsPanel.xaml.cs',
    name: 'StatsPanel.xaml.cs',
    folder: 'Panels',
    language: 'csharp',
    summary: 'System Telemetry panel refreshing metrics via SystemStatsService.',
    content: statsPanelCsContent,
  },
  {
    path: 'Panels/SoundsPanel.xaml',
    name: 'SoundsPanel.xaml',
    folder: 'Panels',
    language: 'xml',
    summary: 'Ambient Focus Sounds panel with Rain, Forest, Cafe, and Addis Lo-Fi toggles plus volume slider.',
    content: soundsPanelXamlContent,
  },
  {
    path: 'Panels/SoundsPanel.xaml.cs',
    name: 'SoundsPanel.xaml.cs',
    folder: 'Panels',
    language: 'csharp',
    summary: 'Ambient Focus Sounds panel wired to AmbientSoundService.',
    content: soundsPanelCsContent,
  },
  { path: 'Panels/VolumePanel.xaml', name: 'VolumePanel.xaml', folder: 'Panels', language: 'xml', summary: 'Master & per-app WASAPI audio mixer UI.', content: volumePanelXamlContent },
  { path: 'Panels/VolumePanel.xaml.cs', name: 'VolumePanel.xaml.cs', folder: 'Panels', language: 'csharp', summary: 'Volume mixer code-behind.', content: volumePanelCsContent },
  { path: 'Panels/CalendarPanel.xaml', name: 'CalendarPanel.xaml', folder: 'Panels', language: 'xml', summary: 'Dual calendar & reminders UI.', content: calendarPanelXamlContent },
  { path: 'Panels/CalendarPanel.xaml.cs', name: 'CalendarPanel.xaml.cs', folder: 'Panels', language: 'csharp', summary: 'Calendar & reminders code-behind.', content: calendarPanelCsContent },
  { path: 'Panels/ClipboardPanel.xaml', name: 'ClipboardPanel.xaml', folder: 'Panels', language: 'xml', summary: 'Searchable clipboard history UI.', content: clipboardPanelXamlContent },
  { path: 'Panels/ClipboardPanel.xaml.cs', name: 'ClipboardPanel.xaml.cs', folder: 'Panels', language: 'csharp', summary: 'Clipboard history code-behind.', content: clipboardPanelCsContent },
  { path: 'Panels/DownloadsPanel.xaml', name: 'DownloadsPanel.xaml', folder: 'Panels', language: 'xml', summary: 'Downloads quick access UI.', content: downloadsPanelXamlContent },
  { path: 'Panels/DownloadsPanel.xaml.cs', name: 'DownloadsPanel.xaml.cs', folder: 'Panels', language: 'csharp', summary: 'Downloads quick access code-behind.', content: downloadsPanelCsContent },
  { path: 'Panels/QuickControlsPanel.xaml', name: 'QuickControlsPanel.xaml', folder: 'Panels', language: 'xml', summary: 'Windows quick utilities UI.', content: quickControlsPanelXamlContent },
  { path: 'Panels/QuickControlsPanel.xaml.cs', name: 'QuickControlsPanel.xaml.cs', folder: 'Panels', language: 'csharp', summary: 'Quick utilities code-behind.', content: quickControlsPanelCsContent },
  { path: 'Panels/ShelfPanel.xaml', name: 'ShelfPanel.xaml', folder: 'Panels', language: 'xml', summary: 'Drag-and-drop file shelf UI.', content: shelfPanelXamlContent },
  { path: 'Panels/ShelfPanel.xaml.cs', name: 'ShelfPanel.xaml.cs', folder: 'Panels', language: 'csharp', summary: 'File shelf code-behind.', content: shelfPanelCsContent },
  { path: 'Panels/ConverterPanel.xaml', name: 'ConverterPanel.xaml', folder: 'Panels', language: 'xml', summary: 'Image format & resize converter UI.', content: converterPanelXamlContent },
  { path: 'Panels/ConverterPanel.xaml.cs', name: 'ConverterPanel.xaml.cs', folder: 'Panels', language: 'csharp', summary: 'Image converter code-behind.', content: converterPanelCsContent },
  { path: 'Panels/ScreenTimePanel.xaml', name: 'ScreenTimePanel.xaml', folder: 'Panels', language: 'xml', summary: 'Foreground screen time breakdown UI.', content: screenTimePanelXamlContent },
  { path: 'Panels/ScreenTimePanel.xaml.cs', name: 'ScreenTimePanel.xaml.cs', folder: 'Panels', language: 'csharp', summary: 'Screen time code-behind.', content: screenTimePanelCsContent },
  { path: 'Panels/WeatherPanel.xaml', name: 'WeatherPanel.xaml', folder: 'Panels', language: 'xml', summary: 'Live Open-Meteo weather forecast UI.', content: weatherPanelXamlContent },
  { path: 'Panels/WeatherPanel.xaml.cs', name: 'WeatherPanel.xaml.cs', folder: 'Panels', language: 'csharp', summary: 'Weather forecast code-behind.', content: weatherPanelCsContent },
  { path: 'Panels/LinksPanel.xaml', name: 'LinksPanel.xaml', folder: 'Panels', language: 'xml', summary: 'Quick browser bookmarks UI.', content: linksPanelXamlContent },
  { path: 'Panels/LinksPanel.xaml.cs', name: 'LinksPanel.xaml.cs', folder: 'Panels', language: 'csharp', summary: 'Quick links code-behind.', content: linksPanelCsContent },
  { path: 'Panels/EmojiPanel.xaml', name: 'EmojiPanel.xaml', folder: 'Panels', language: 'xml', summary: 'Searchable emoji picker UI.', content: emojiPanelXamlContent },
  { path: 'Panels/EmojiPanel.xaml.cs', name: 'EmojiPanel.xaml.cs', folder: 'Panels', language: 'csharp', summary: 'Emoji picker code-behind.', content: emojiPanelCsContent },
  { path: 'Panels/ColorPanel.xaml', name: 'ColorPanel.xaml', folder: 'Panels', language: 'xml', summary: 'Live cursor GDI color picker UI.', content: colorPanelXamlContent },
  { path: 'Panels/ColorPanel.xaml.cs', name: 'ColorPanel.xaml.cs', folder: 'Panels', language: 'csharp', summary: 'Color picker code-behind.', content: colorPanelCsContent },
  { path: 'Panels/MessagePanel.xaml', name: 'MessagePanel.xaml', folder: 'Panels', language: 'xml', summary: 'Custom notch banner message UI.', content: messagePanelXamlContent },
  { path: 'Panels/MessagePanel.xaml.cs', name: 'MessagePanel.xaml.cs', folder: 'Panels', language: 'csharp', summary: 'Banner message code-behind.', content: messagePanelCsContent },
  { path: 'Panels/SnippetsPanel.xaml', name: 'SnippetsPanel.xaml', folder: 'Panels', language: 'xml', summary: 'Reusable text snippets UI.', content: snippetsPanelXamlContent },
  { path: 'Panels/SnippetsPanel.xaml.cs', name: 'SnippetsPanel.xaml.cs', folder: 'Panels', language: 'csharp', summary: 'Text snippets code-behind.', content: snippetsPanelCsContent },
  { path: 'Panels/ScratchpadPanel.xaml', name: 'ScratchpadPanel.xaml', folder: 'Panels', language: 'xml', summary: 'Freeform quick scratchpad UI.', content: scratchpadPanelXamlContent },
  { path: 'Panels/ScratchpadPanel.xaml.cs', name: 'ScratchpadPanel.xaml.cs', folder: 'Panels', language: 'csharp', summary: 'Scratchpad code-behind.', content: scratchpadPanelCsContent },
  {
    path: 'Panels/LicensePanel.xaml',
    name: 'LicensePanel.xaml',
    folder: 'Panels',
    language: 'xml',
    summary: 'Expired-trial lock panel with Telebirr/CBE instructions, key paste box, and Export my data.',
    content: licensePanelXamlContent,
  },
  {
    path: 'Panels/LicensePanel.xaml.cs',
    name: 'LicensePanel.xaml.cs',
    folder: 'Panels',
    language: 'csharp',
    summary: 'License activation, Device ID copy, Cloud Sync refresh, and data export handlers.',
    content: licensePanelCsContent,
  },
  {
    path: 'Panels/RemotePanel.xaml',
    name: 'RemotePanel.xaml',
    folder: 'Panels',
    language: 'xml',
    summary: 'Phone Remote panel UI showing Wi-Fi QR code, LAN URL, 6-digit PIN, and toggle controls.',
    content: remotePanelXamlContent,
  },
  {
    path: 'Panels/RemotePanel.xaml.cs',
    name: 'RemotePanel.xaml.cs',
    folder: 'Panels',
    language: 'csharp',
    summary: 'Phone Remote panel logic driving PhoneRemoteServer and rendering the native WPF QR DrawingImage.',
    content: remotePanelCsContent,
  },
  {
    path: 'Panels/PortsPanel.xaml',
    name: 'PortsPanel.xaml',
    folder: 'Panels',
    language: 'xml',
    summary: 'Localhost Port Watcher UI listing listening TCP ports with search filter and 2-click Kill.',
    content: portsPanelXamlContent,
  },
  {
    path: 'Panels/PortsPanel.xaml.cs',
    name: 'PortsPanel.xaml.cs',
    folder: 'Panels',
    language: 'csharp',
    summary: 'Localhost Port Watcher code-behind wired to PortWatcherService.',
    content: portsPanelCsContent,
  },
  {
    path: 'Panels/DevToolsPanel.xaml',
    name: 'DevToolsPanel.xaml',
    folder: 'Panels',
    language: 'xml',
    summary: 'Offline Developer Micro-Tools UI (JWT, JSON, Base64, UUID, Timestamp + Ethiopian Date).',
    content: devToolsPanelXamlContent,
  },
  {
    path: 'Panels/DevToolsPanel.xaml.cs',
    name: 'DevToolsPanel.xaml.cs',
    folder: 'Panels',
    language: 'csharp',
    summary: 'Offline Developer Micro-Tools code-behind backed by DevToolsService.',
    content: devToolsPanelCsContent,
  },
  {
    path: 'Panels/MacrosPanel.xaml',
    name: 'MacrosPanel.xaml',
    folder: 'Panels',
    language: 'xml',
    summary: 'One-click workspace & terminal macros UI with custom macro composer.',
    content: macrosPanelXamlContent,
  },
  {
    path: 'Panels/MacrosPanel.xaml.cs',
    name: 'MacrosPanel.xaml.cs',
    folder: 'Panels',
    language: 'csharp',
    summary: 'One-click macros code-behind wired to MacroService.',
    content: macrosPanelCsContent,
  },
  {
    path: 'Core/NotchWindow.xaml',
    name: 'NotchWindow.xaml',
    folder: 'Core',
    language: 'xml',
    summary: 'Notch host with IPanel ContentControl, bottom icon dock, and collapsed timer pill.',
    content: notchXamlContent,
  },
  {
    path: 'Core/NotchWindow.xaml.cs',
    name: 'NotchWindow.xaml.cs',
    folder: 'Core',
    language: 'csharp',
    summary: 'Dynamic dock ordering, WM_HOTKEY toggle, target monitor placement, and pause/resume.',
    content: notchCsContent,
  },
  {
    path: 'Core/GlobalHotkeyParser.cs',
    name: 'GlobalHotkeyParser.cs',
    folder: 'Core',
    language: 'csharp',
    summary: 'Pure .NET parser & validator for Windows global hotkey chords (e.g. Ctrl+Alt+N).',
    content: hotkeyParserContent,
  },
  {
    path: 'Core/GlobalHotkeyService.cs',
    name: 'GlobalHotkeyService.cs',
    folder: 'Core',
    language: 'csharp',
    summary: 'RegisterHotKey / UnregisterHotKey lifecycle wrapper attached to NotchWindow HWND.',
    content: hotkeyServiceContent,
  },
  {
    path: 'Core/EthiopianCalendarService.cs',
    name: 'EthiopianCalendarService.cs',
    folder: 'Core',
    language: 'csharp',
    summary: 'JDN Gregorian ↔ Ethiopian converter, 13 months, 3 clock modes, and holiday lookup.',
    content: calendarContent,
  },
  {
    path: 'Core/Win32Interop.cs',
    name: 'Win32Interop.cs',
    folder: 'Core',
    language: 'csharp',
    summary: 'P/Invoke for monitor enumeration, per-monitor DPI, RegisterHotKey, and window styles.',
    content: win32Content,
  },
  {
    path: 'Core/SpringPhysics.cs',
    name: 'SpringPhysics.cs',
    folder: 'Core',
    language: 'csharp',
    summary: 'Damped harmonic oscillator and 60 ms staggered NotchSpringController.',
    content: springContent,
  },
  {
    path: 'Core/HoverTracker.cs',
    name: 'HoverTracker.cs',
    folder: 'Core',
    language: 'csharp',
    summary: 'Configurable collapse delay and pinned hotkey toggle hover state machine.',
    content: hoverContent,
  },
  {
    path: 'Core/FullscreenDetector.cs',
    name: 'FullscreenDetector.cs',
    folder: 'Core',
    language: 'csharp',
    summary: 'SHQueryUserNotificationState + target monitor foreground bounds fullscreen detector.',
    content: fullscreenContent,
  },
  {
    path: 'Core/DisplayPositioner.cs',
    name: 'DisplayPositioner.cs',
    folder: 'Core',
    language: 'csharp',
    summary: 'PerMonitorV2 DPI-accurate top-center positioning on primary or selected monitor.',
    content: positionerContent,
  },
  {
    path: 'Localization/LocalizationService.cs',
    name: 'LocalizationService.cs',
    folder: 'Localization',
    language: 'csharp',
    summary: 'Live runtime EN/AM ResourceManager switching via INotifyPropertyChanged.',
    content: locServiceContent,
  },
  {
    path: 'Localization/Strings.resx',
    name: 'Strings.resx',
    folder: 'Localization',
    language: 'xml',
    summary: 'English localization string table (including Tray, Settings, and Onboarding).',
    content: stringsEnContent,
  },
  {
    path: 'Localization/Strings.am.resx',
    name: 'Strings.am.resx',
    folder: 'Localization',
    language: 'xml',
    summary: 'Amharic (አማርኛ) localization string table (including Tray, Settings, and Onboarding).',
    content: stringsAmContent,
  },
  {
    path: 'Assets/holidays.json',
    name: 'holidays.json',
    folder: 'Assets',
    language: 'json',
    summary: 'Fixed verified Ethiopian holidays and flagged moveable holiday dates.',
    content: holidaysContent,
  },
  {
    path: 'Tests/Nigat.Tests.csproj',
    name: 'Nigat.Tests.csproj',
    folder: 'Tests',
    language: 'xml',
    summary: 'xUnit test project covering physics, calendar, timers, notes, power, settings, and hotkeys.',
    content: testsCsprojContent,
  },
  {
    path: 'Tests/SpringPhysicsTests.cs',
    name: 'SpringPhysicsTests.cs',
    folder: 'Tests',
    language: 'csharp',
    summary: 'Unit tests for settling, 60 ms stagger, spike clamping, and 250 ms hover delay.',
    content: springTestsContent,
  },
  {
    path: 'Tests/EthiopianCalendarTests.cs',
    name: 'EthiopianCalendarTests.cs',
    folder: 'Tests',
    language: 'csharp',
    summary: 'Tests for Meskerem 1 leap years, Pagume 5/6, 25-year round-trip, and time modes.',
    content: calendarTestsContent,
  },
  {
    path: 'Tests/TimerAndNotesTests.cs',
    name: 'TimerAndNotesTests.cs',
    folder: 'Tests',
    language: 'csharp',
    summary: 'Tests for Pomodoro/Countdown completion, Stopwatch, and atomic Amharic UTF-8 notes.',
    content: timerNotesTestsContent,
  },
  {
    path: 'Tests/PowerServiceTests.cs',
    name: 'PowerServiceTests.cs',
    folder: 'Tests',
    language: 'csharp',
    summary: 'Tests for AC->battery power-cut detection, low/critical alert latches, and no-battery desktops.',
    content: powerTestsContent,
  },
  {
    path: 'Tests/SettingsAndHotkeyTests.cs',
    name: 'SettingsAndHotkeyTests.cs',
    folder: 'Tests',
    language: 'csharp',
    summary: 'Tests for atomic settings persistence, corrupt-JSON recovery, hotkey chords, and pinned toggle.',
    content: settingsHotkeyTestsContent,
  },
  {
    path: 'Tests/TrialAndLicenseTests.cs',
    name: 'TrialAndLicenseTests.cs',
    folder: 'Tests',
    language: 'csharp',
    summary: 'Tests for 7-day trial, Freemium fallback, expiring ECDSA keys, 72h cloud grace, and export.',
    content: trialLicenseTestsContent,
  },
  {
    path: 'Tests/DevToolsAndRemoteTests.cs',
    name: 'DevToolsAndRemoteTests.cs',
    folder: 'Tests',
    language: 'csharp',
    summary: 'Tests for DevToolsService, QrMatrixGenerator, MacroService, and PhoneRemoteServer pairing/auth.',
    content: devToolsAndRemoteTestsContent,
  },
  {
    path: 'Tools/LicenseIssuer/LicenseIssuer.csproj',
    name: 'LicenseIssuer.csproj',
    folder: 'Tools/LicenseIssuer',
    language: 'xml',
    summary: 'Separate offline .NET 8 CLI tool project linking LicenseTokenCodec (never bundled in Nigat.App).',
    content: issuerCsprojContent,
  },
  {
    path: 'Tools/LicenseIssuer/Program.cs',
    name: 'Program.cs',
    folder: 'Tools/LicenseIssuer',
    language: 'csharp',
    summary: 'CLI commands: init-keys (--update-app), issue, and verify using local PEM in %USERPROFILE%\\.nigat-issuer.',
    content: issuerProgramContent,
  },
  {
    path: 'Tools/LicenseIssuer/README.md',
    name: 'README.md',
    folder: 'Tools/LicenseIssuer',
    language: 'markdown',
    summary: 'Private key backup guide and manual Telebirr/CBE Birr fulfillment workflow.',
    content: issuerReadmeContent,
  },
  {
    path: 'Properties/PublishProfiles/win-x64.pubxml',
    name: 'win-x64.pubxml',
    folder: 'Properties/PublishProfiles',
    language: 'xml',
    summary: 'Self-contained single-file publish profile for 64-bit Windows PCs.',
    content: pubxmlX64Content,
  },
  {
    path: 'Properties/PublishProfiles/win-arm64.pubxml',
    name: 'win-arm64.pubxml',
    folder: 'Properties/PublishProfiles',
    language: 'xml',
    summary: 'Self-contained single-file publish profile for ARM64 Windows PCs.',
    content: pubxmlArm64Content,
  },
  {
    path: 'Installer/Install-Nigat.ps1',
    name: 'Install-Nigat.ps1',
    folder: 'Installer',
    language: 'powershell',
    summary: 'Zero-admin installer creating Start Menu & Desktop shortcuts for Nigat.exe.',
    content: installNigatPs1Content,
  },
  {
    path: 'Installer/NigatInstaller.iss',
    name: 'NigatInstaller.iss',
    folder: 'Installer',
    language: 'ini',
    summary: 'Optional Inno Setup 6 script to compile Nigat-Setup-win-x64.exe wizard.',
    content: innoSetupContent,
  },
  {
    path: 'build-exe.ps1',
    name: 'build-exe.ps1',
    folder: 'root',
    language: 'powershell',
    summary: 'PowerShell builder producing standalone Nigat.exe + portable ZIP for any new PC.',
    content: buildExePs1Content,
  },
  {
    path: 'build-exe.cmd',
    name: 'build-exe.cmd',
    folder: 'root',
    language: 'batch',
    summary: 'Double-clickable / cmd.exe launcher that runs build-exe.ps1 with ExecutionPolicy Bypass.',
    content: buildExeCmdContent,
  },
  {
    path: 'README.md',
    name: 'README.md',
    folder: 'root',
    language: 'markdown',
    summary: 'Phase 8 build, standalone EXE packaging, issuer setup, and verification checklist.',
    content: readmeContent,
  },
];

export const RESERVED_DIRECTORIES: string[] = [];

function arrayBufferToBase64(buffer: ArrayBuffer): string {
  const bytes = new Uint8Array(buffer);
  let binary = '';
  const chunk = 0x8000;
  for (let i = 0; i < bytes.length; i += chunk) {
    binary += String.fromCharCode(...bytes.subarray(i, i + chunk));
  }
  return btoa(binary);
}

export async function buildPowerShellBootstrapScript(): Promise<string> {
  const lines: string[] = [
    '# Nigat (ንጋት) — Phase 9 Windows Bootstrap Script',
    '# Creates the nigat-wpf/ solution folder with Freemium Trial/Cloud Sync, QR Wi-Fi Phone Remote, Dev Power-Pack, and standalone EXE builder.',
    '$ErrorActionPreference = "Stop"',
    'Stop-Process -Name Nigat -Force -ErrorAction SilentlyContinue',
    '$root = Join-Path (Get-Location) "nigat-wpf"',
    'New-Item -ItemType Directory -Force -Path $root | Out-Null',
    '',
  ];

  for (const dir of RESERVED_DIRECTORIES) {
    lines.push(`New-Item -ItemType Directory -Force -Path (Join-Path $root "${dir.replace('/', '')}") | Out-Null`);
  }

  for (const file of SOLUTION_FILES) {
    const winRelPath = file.path.replace(/\//g, '\\');
    lines.push(`# Writing ${file.path}`);
    lines.push(`$target = Join-Path $root "${winRelPath}"`);
    lines.push('$parent = Split-Path -Parent $target');
    lines.push('if (!(Test-Path $parent)) { New-Item -ItemType Directory -Force -Path $parent | Out-Null }');
    lines.push(`$content = @'\n${file.content.trimEnd()}\n'@`);
    lines.push('[System.IO.File]::WriteAllText($target, $content, [System.Text.UTF8Encoding]::new($false))');
    lines.push('');
  }

  const binaryAssets = [
    { url: '/assets/fonts/NotoSansEthiopic-Regular.ttf', winPath: 'Assets\\Fonts\\NotoSansEthiopic-Regular.ttf', label: 'font' },
    { url: '/assets/fonts/NotoSansEthiopic-Bold.ttf', winPath: 'Assets\\Fonts\\NotoSansEthiopic-Bold.ttf', label: 'font' },
    { url: '/app.ico', winPath: 'Assets\\app.ico', label: 'application icon (dawn symbol)' },
    { url: '/app.png', winPath: 'Assets\\app.png', label: 'dawn emblem PNG' },
  ];

  for (const asset of binaryAssets) {
    try {
      const response = await fetch(asset.url);
      if (response.ok) {
        const b64 = arrayBufferToBase64(await response.arrayBuffer());
        lines.push(`# Writing binary ${asset.label}: ${asset.winPath}`);
        const targetVar = '$binTarget';
        const parentVar = '$binParent';
        lines.push(`${targetVar} = Join-Path $root "${asset.winPath}"`);
        lines.push(`${parentVar} = Split-Path -Parent ${targetVar}`);
        lines.push(`if (!(Test-Path ${parentVar})) { New-Item -ItemType Directory -Force -Path ${parentVar} | Out-Null }`);
        lines.push(`$b64 = '${b64}'`);
        lines.push(`[System.IO.File]::WriteAllBytes(${targetVar}, [System.Convert]::FromBase64String($b64))`);
        lines.push('');
      }
    } catch {
      lines.push(`# NOTE: Copy ${asset.winPath} manually if offline asset fetch was unavailable.`);
    }
  }

  lines.push('Stop-Process -Name Nigat -Force -ErrorAction SilentlyContinue');
  lines.push('Write-Host "Created nigat-wpf Phase 9 solution at $root" -ForegroundColor Green');
  lines.push('Write-Host "Run tests:  cd nigat-wpf; dotnet test" -ForegroundColor Cyan');
  lines.push('Write-Host "Run app:    dotnet run --project Nigat.App.csproj" -ForegroundColor Yellow');
  lines.push('Write-Host "Build .exe: .\\build-exe.cmd  (creates standalone Nigat.exe for any new PC)" -ForegroundColor Green');
  lines.push('Write-Host "Issue key:  cd Tools\\LicenseIssuer; dotnet run -- init-keys --update-app ..\\..\\Services\\LicenseService.cs" -ForegroundColor Magenta');
  return lines.join('\n');
}
