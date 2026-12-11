using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Nigat.Core;
using Nigat.Localization;
using Nigat.Services;
using Nigat.Settings;

namespace Nigat.App;

/// <summary>
/// Application entry point for Nigat (ንጋት).
/// Wires SettingsService, StartupService, NotchWindow, TrayIconService, and FirstLaunchWindow.
/// </summary>
public partial class App : Application
{
    private SettingsService? _settingsService;
    private StartupService? _startupService;
    private ITrialService? _trialService;
    private ILicenseService? _licenseService;
    private TrayIconService? _trayIconService;
    private NotchWindow? _notchWindow;
    private SettingsWindow? _openSettingsWindow;
    private FirstLaunchWindow? _openFirstLaunchWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                LogFatalError("UnhandledException", ex);
                if (args.IsTerminating && _notchWindow is null)
                {
                    ShowFatalErrorPrompt("Nigat encountered a fatal error", ex);
                }
            }
        };

        DispatcherUnhandledException += (_, args) =>
        {
            LogFatalError("DispatcherUnhandledException", args.Exception);
            if (_notchWindow is null)
            {
                ShowFatalErrorPrompt("Nigat encountered a startup error", args.Exception);
            }
        };

        base.OnStartup(e);

        try
        {
            _settingsService = new SettingsService();
            _startupService = new StartupService();
            _trialService = new TrialService(new DpapiFileTrialStore(), new RegistryTrialStore());
            _licenseService = new LicenseService(
                new DpapiLicenseStore(),
                null,
                DpapiLicenseStore.ReadWindowsMachineIdentifier());

            LocalizationService.Instance.SetLanguage(_settingsService.Current.Language);

            _notchWindow = new NotchWindow(_settingsService, _trialService, _licenseService);
            MainWindow = _notchWindow;

            try
            {
                _trayIconService = new TrayIconService();
                SyncTrayState();

                _trayIconService.ToggleNotchRequested += () => Dispatcher.BeginInvoke(() => _notchWindow?.ToggleByHotkey());
                _trayIconService.PauseResumeRequested += () => Dispatcher.BeginInvoke(() =>
                {
                    if (_notchWindow is not null)
                    {
                        _notchWindow.SetPaused(!_notchWindow.IsPaused);
                    }
                });
                _trayIconService.SettingsRequested += () => Dispatcher.BeginInvoke(ShowSettingsWindow);
                _trayIconService.StartupToggleRequested += enable => Dispatcher.BeginInvoke(() =>
                {
                    _startupService?.SetEnabled(enable);
                    SyncTrayState();
                });
                _trayIconService.QuitRequested += () => Dispatcher.BeginInvoke(() =>
                {
                    _openSettingsWindow?.Close();
                    _openFirstLaunchWindow?.Close();
                    _trayIconService?.Dispose();
                    _notchWindow?.Close();
                    Shutdown(0);
                });
            }
            catch (Exception trayEx)
            {
                LogFatalError("TrayIconService", trayEx);
            }

            _notchWindow.SettingsRequested += () => Dispatcher.BeginInvoke(ShowSettingsWindow);
            _notchWindow.PausedChanged += _ => SyncTrayState();
            _notchWindow.LicenseStateChanged += SyncTrayState;
            _settingsService.SettingsChanged += _ => SyncTrayState();
            LocalizationService.Instance.PropertyChanged += (_, _) => _trayIconService?.RefreshLabels();

            // ShowActivated=False on NotchWindow ensures startup never steals keyboard focus.
            _notchWindow.Show();

            if (!_settingsService.Current.FirstLaunchCompleted)
            {
                ShowFirstLaunchWizard();
            }
        }
        catch (Exception ex)
        {
            LogFatalError("OnStartup", ex);
            ShowFatalErrorPrompt("Nigat could not start on this PC", ex);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIconService?.Dispose();
        base.OnExit(e);
    }

    private void SyncTrayState()
    {
        if (_trayIconService is null || _settingsService is null || _startupService is null)
        {
            return;
        }

        _trayIconService.UpdateState(
            _notchWindow?.IsPaused ?? false,
            _startupService.IsEnabled(),
            _settingsService.Current.GlobalHotkey);

        if (_notchWindow is not null)
        {
            _trayIconService.UpdateLicenseStatus(
                _notchWindow.CurrentLicenseState,
                _notchWindow.CurrentTrialStatus.DaysRemaining,
                _licenseService?.CurrentLicense?.Buyer);
        }
    }

    private void ShowSettingsWindow()
    {
        if (_settingsService is null ||
            _startupService is null ||
            _trialService is null ||
            _licenseService is null ||
            _notchWindow is null)
        {
            return;
        }

        if (_openSettingsWindow is not null)
        {
            if (_openSettingsWindow.WindowState == WindowState.Minimized)
            {
                _openSettingsWindow.WindowState = WindowState.Normal;
            }
            _openSettingsWindow.Activate();
            return;
        }

        _openSettingsWindow = new SettingsWindow(
            _settingsService,
            _startupService,
            _trialService,
            _licenseService,
            _notchWindow.NotesService,
            () => _notchWindow.IsHotkeyRegistered,
            ShowFirstLaunchWizard,
            () => _notchWindow.RefreshTrialAndLicenseState());
        _openSettingsWindow.Closed += (_, _) =>
        {
            _openSettingsWindow = null;
            _notchWindow?.RefreshTrialAndLicenseState();
            SyncTrayState();
        };
        _openSettingsWindow.Show();
        _openSettingsWindow.Activate();
    }

    private void ShowFirstLaunchWizard()
    {
        if (_settingsService is null || _startupService is null)
        {
            return;
        }

        if (_openFirstLaunchWindow is not null)
        {
            _openFirstLaunchWindow.Activate();
            return;
        }

        _openFirstLaunchWindow = new FirstLaunchWindow(
            _settingsService,
            _startupService,
            _licenseService,
            () => _notchWindow?.RefreshTrialAndLicenseState());
        _openFirstLaunchWindow.Closed += (_, _) =>
        {
            _openFirstLaunchWindow = null;
            _notchWindow?.RefreshTrialAndLicenseState();
            SyncTrayState();
        };
        _openFirstLaunchWindow.Show();
        _openFirstLaunchWindow.Activate();
    }

    private static void LogFatalError(string source, Exception ex)
    {
        try
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Nigat");
            Directory.CreateDirectory(dir);
            string logPath = Path.Combine(dir, "crash.log");
            File.AppendAllText(logPath, $"[{DateTime.Now:O}] {source}: {ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch
        {
        }

        Console.Error.WriteLine($"Nigat startup error ({source}): {ex}");
    }

    private static void ShowFatalErrorPrompt(string title, Exception ex)
    {
        try
        {
            string logPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Nigat",
                "crash.log");
            System.Windows.Forms.MessageBox.Show(
                $"{ex.Message}\n\nDetails were saved to:\n{logPath}",
                title,
                System.Windows.Forms.MessageBoxButtons.OK,
                System.Windows.Forms.MessageBoxIcon.Error);
        }
        catch
        {
        }
    }
}
