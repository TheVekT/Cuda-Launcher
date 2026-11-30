using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Sockets;
using CommunityToolkit.Mvvm.Messaging;
using FluentResults;
using Launcher.Engine.Common.Enums;
using Launcher.Engine.Common.Messages;
using Launcher.Engine.Game.Abstractions;
using Launcher.Engine.Game.Exceptions;
using Launcher.Engine.Game.Models;
using Launcher.Engine.Instances.Abstractions;
using Launcher.Engine.Instances.Models;
using Launcher.UI.WPF.Helpers.Localization;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Models.Shell;
using Launcher.UI.WPF.Services.Shell.Abstractions;
using Launcher.UI.WPF.Services.Windows.Abstractions;
using Launcher.UI.WPF.Stores;
using Launcher.UI.WPF.ViewModels.Identity;

namespace Launcher.UI.WPF.Services.Shell;

public sealed class GameLaunchCoordinator : IGameLaunchCoordinator
{
    private readonly ILaunchService _launchService;
    private readonly IGameSessionManager _gameSessionManager;
    private readonly IInstanceBackupService _backupService;
    private readonly IViewModelFactory _viewModelFactory;
    private readonly IOverlayService _overlayService;
    private readonly IDispatcherService _dispatcherService;
    private readonly INotificationService _notificationService;
    private readonly IdentityStore _identityStore;
    private readonly SettingsStore _settingsStore;
    private readonly InstancesStore _instancesStore;
    private readonly AppStore _appStore;

    private bool _disposed;

    public GameLaunchCoordinator(
        ILaunchService launchService,
        IGameSessionManager gameSessionManager,
        IInstanceBackupService backupService,
        IViewModelFactory viewModelFactory,
        IOverlayService overlayService,
        IDispatcherService dispatcherService,
        INotificationService notificationService,
        IdentityStore identityStore,
        SettingsStore settingsStore,
        InstancesStore instancesStore,
        AppStore appStore)
    {
        _launchService = launchService;
        _gameSessionManager = gameSessionManager;
        _backupService = backupService;
        _viewModelFactory = viewModelFactory;
        _overlayService = overlayService;
        _dispatcherService = dispatcherService;
        _notificationService = notificationService;
        _identityStore = identityStore;
        _settingsStore = settingsStore;
        _instancesStore = instancesStore;
        _appStore = appStore;

        _launchService.GameCrashed += OnGameCrashed;
    }

    public async Task HandlePlayActionAsync()
    {
        if (_gameSessionManager.IsRunning || _appStore.IsGameRunning)
        {
            _launchService.GameCrashed -= OnGameCrashed;
            try
            {
                await _gameSessionManager.StopGameAsync();
            }
            finally
            {
                if (!_disposed)
                    _launchService.GameCrashed += OnGameCrashed;
            }
        }
        else if (!_appStore.IsLoading)
        {
            await LaunchGameAsync();
        }
    }

    private void OnGameCrashed(MinecraftInstance instance, GameCrashReport report)
    {
        _ = _dispatcherService.InvokeAsync(() =>
        {
            try
            {
                var crashVm = _viewModelFactory.CreateCrash(report.ExitCode, report.StackTrace, report.CrashReportFilePath);
                _overlayService.Show(crashVm);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[GameLaunchCoordinator] Failed to show crash overlay: {ex.Message}");
            }
        });
    }

    private async Task LaunchGameAsync()
    {
        if (_appStore.IsLoading || _appStore.IsGameRunning)
            return;

        var targetInstance = _instancesStore.SelectedInstance?.CoreModel;
        if (targetInstance == null)
            return;

        if (_identityStore.CurrentAccount == null)
        {
            var loginVm = _viewModelFactory.Create<LoginViewModel>();
            loginVm.IsAddAccPageOpen = true;
            _overlayService.Show(loginVm);
            return;
        }

        try
        {
            _appStore.IsLoading = true;

            await RunPreLaunchBackupIfDueAsync(targetInstance);

            _appStore.LoadingProgress = 0;
            _appStore.LoadingStatusText = "Preparing...";

            var globalSettings = new GlobalLaunchSettings(
                allocatedMemory: _settingsStore.SelectedMaxRam,
                fullscreen: _settingsStore.IsGameFullScreen,
                gameResolution: _settingsStore.IsGameFullScreen ? "Auto" : _settingsStore.SelectedResolution,
                jvmArgs: _settingsStore.JvmArguments);

            var progress = new Progress<GameLaunchProgressMessage>(p =>
            {
                _appStore.LoadingProgress = p.Percent;
                _appStore.LoadingStatusText = p.Status;
            });

            var result = await _launchService.LaunchGameAsync(
                targetInstance,
                _identityStore.CurrentAccount,
                globalSettings,
                progress);

            if (result.IsSuccess)
            {
                _appStore.IsGameRunning = true;
                _appStore.IsLoading = false;

                if (result.Value.IsPerformanceModsInstalled == false || result.Value.IsEssentialApisInstalled == false)
                {
                    _notificationService.ShowError(
                        LocalizableText.Key(LocKey.Errors_CantInstallMods_Title),
                        LocalizableText.Key(LocKey.Errors_CantInstallMods_Desc, targetInstance.Name));
                }

                if (!string.IsNullOrEmpty(result.Value.SkippedGlobalJvmArguments))
                {
                    _notificationService.ShowWarning(
                        LocalizableText.Key(LocKey.Warnings_InvalidGlobalJvmArgs_Title),
                        LocalizableText.Key(LocKey.Warnings_InvalidGlobalJvmArgs_Desc));
                }

                if (!_settingsStore.IsKeepLauncherOpen)
                    WeakReferenceMessenger.Default.Send(new LauncherVisibilityMessage(false));

                await _gameSessionManager.WaitForExitAsync();
            }
            else if (result.IsFailed)
            {
                NotifyLaunchFailure(targetInstance, result);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            _notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_LaunchError_Title),
                LocalizableText.Key(LocKey.Errors_LaunchError_Desc, ex.Message));
        }
        finally
        {
            await _dispatcherService.InvokeAsync(() =>
            {
                _appStore.IsLoading = false;
                _appStore.IsGameRunning = false;
                WeakReferenceMessenger.Default.Send(new LauncherVisibilityMessage(true));
            });
        }
    }

    private async Task RunPreLaunchBackupIfDueAsync(MinecraftInstance targetInstance)
    {
        var globalBackupSettings = new GlobalBackupSettings(
            savesMaxBackups: _settingsStore.MaxBackupCount,
            savesBackupFrequency: _settingsStore.SelectedBackupFrequency);

        bool shouldBackup = (targetInstance.BackupSettings.SavesBackupSettings == BackupPolicy.ForceOn ||
                             (targetInstance.BackupSettings.SavesBackupSettings != BackupPolicy.ForceOff && _settingsStore.IsEnableAutoBackups))
                            && _backupService.IsBackupDue(targetInstance, globalBackupSettings)
                            && _backupService.HasSavesToBackup(targetInstance);

        if (!shouldBackup)
            return;

        _appStore.LoadingProgress = 0;
        _appStore.LoadingStatusText = "Making backups...";

        var backupProgress = new Progress<InstanceBackupProgress>(p =>
        {
            _appStore.LoadingProgress = p.Percent;
            _appStore.LoadingStatusText = p.StatusText;
        });

        var backupResult = await _backupService.CreateBackupAsync(
            targetInstance,
            _instancesStore.GetCoreModels().ToList(),
            globalBackupSettings,
            backupProgress);

        if (backupResult.IsFailed)
        {
            Debug.WriteLine($"[Backup Warning] Backup failed: {backupResult.Errors.FirstOrDefault()?.Message}");
        }
    }

    private void NotifyLaunchFailure(MinecraftInstance targetInstance, Result<GameLaunchResult> result)
    {
        var rootException = result.Errors
            .SelectMany(e => e.Reasons.OfType<ExceptionalError>())
            .Select(e => e.Exception)
            .FirstOrDefault();

        if (rootException is HttpRequestException or SocketException)
        {
            Debug.WriteLine($"[Launch Error] Network error: {rootException.Message}");
            _notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_CantInstallVersion_Title),
                LocalizableText.Key(LocKey.Errors_CantInstallVersion_Desc, targetInstance.Name));
        }
        else if (rootException is InvalidJvmArgumentsException jvmEx)
        {
            Debug.WriteLine($"[Launch Error] Invalid JVM arguments: {jvmEx.Message}");
            _notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_InvalidInstanceJvmArgs_Title),
                LocalizableText.Key(LocKey.Errors_InvalidInstanceJvmArgs_Desc));
        }
        else if (rootException is FileNotFoundException or DirectoryNotFoundException)
        {
            Debug.WriteLine($"[Launch Error] File or directory not found: {rootException.Message}");
            _notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_LaunchError_Title),
                LocalizableText.Key(LocKey.Errors_LaunchError_Desc, rootException.Message));
        }
        else
        {
            var errorMessage = string.Join(Environment.NewLine, result.Errors.Select(x => x.Message));
            _notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_LaunchError_Title),
                LocalizableText.Key(LocKey.Errors_LaunchError_Desc, errorMessage));
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _launchService.GameCrashed -= OnGameCrashed;
    }
}
