using System.ComponentModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Launcher.Engine.Common.Enums;
using Launcher.Engine.Game.Abstractions;
using Launcher.Engine.System.Abstractions;
using Launcher.UI.WPF.Helpers.Localization;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Models.Shell;
using Launcher.UI.WPF.Services.Customization.Abstractions;
using Launcher.UI.WPF.Services.Shell.Abstractions;
using Launcher.UI.WPF.Services.Windows.Abstractions;
using Launcher.UI.WPF.Stores;
using Launcher.UI.WPF.ViewModels.Config;
using Launcher.UI.WPF.ViewModels.Game;
using Launcher.UI.WPF.ViewModels.Identity;
using Launcher.UI.WPF.ViewModels.Instances;

namespace Launcher.UI.WPF.ViewModels;

public partial class MainWindowViewModel : ObservableObject,
    IRecipient<LaunchGameRequestMessage>,
    IRecipient<CloseOverlayMessage>,
    IRecipient<CloseNotificationMessage>,
    IDisposable
{
    private readonly IViewModelFactory _viewModelFactory;
    private readonly IGameLaunchCoordinator _gameLaunchCoordinator;
    private readonly IGameVersionService _versionService;
    private readonly IImportOrchestratorService _importOrchestratorService;
    private readonly IOverlayService _overlayService;
    private readonly INavigationService _navigationService;
    private readonly IDispatcherService _dispatcherService;
    private readonly INotificationService _notificationService;
    private readonly IConnectivityService _connectivityService;
    private readonly ILocalizationService _localizationService;

    private readonly IdentityStore _identityStore;
    private readonly InstancesStore _instancesStore;
    private readonly SettingsStore _settingsStore;
    private readonly AppStore _appStore;

    public PlayViewModel PlayVm { get; }
    public InstallationsViewModel InstallationsVm { get; }
    public SkinsViewModel SkinsVm { get; }

    public InstancesStore InstancesStore => _instancesStore;
    public IdentityStore IdentityStore => _identityStore;
    public SettingsStore SettingsStore => _settingsStore;
    public AppStore AppStore => _appStore;
    public INotificationService NotificationService => _notificationService;

    [ObservableProperty]
    private bool _isEnabledInstancesComboBox = true;

    public MainWindowViewModel(
        IViewModelFactory viewModelFactory,
        IGameLaunchCoordinator gameLaunchCoordinator,
        IGameVersionService versionService,
        IImportOrchestratorService importOrchestratorService,
        IOverlayService overlayService,
        INavigationService navigationService,
        IDispatcherService dispatcherService,
        INotificationService notificationService,
        IConnectivityService connectivityService,
        ILocalizationService localizationService,
        IdentityStore identityStore,
        InstancesStore instancesStore,
        SettingsStore settingsStore,
        AppStore appStore)
    {
        _viewModelFactory = viewModelFactory;
        _gameLaunchCoordinator = gameLaunchCoordinator;
        _versionService = versionService;
        _importOrchestratorService = importOrchestratorService;
        _overlayService = overlayService;
        _navigationService = navigationService;
        _dispatcherService = dispatcherService;
        _notificationService = notificationService;
        _connectivityService = connectivityService;
        _localizationService = localizationService;

        _identityStore = identityStore;
        _instancesStore = instancesStore;
        _settingsStore = settingsStore;
        _appStore = appStore;

        PlayVm = _viewModelFactory.Create<PlayViewModel>();
        InstallationsVm = _viewModelFactory.Create<InstallationsViewModel>();
        SkinsVm = _viewModelFactory.Create<SkinsViewModel>();

        _overlayService.RegisterOverlaySetter(view => _appStore.CurrentOverlayView = view);
        _navigationService.RegisterNavigationHandler(view => AppStore.CurrentView = view);

        PropertyChangedEventManager.AddHandler(
            _appStore,
            OnAppStorePropertyChanged,
            nameof(AppStore.IsCurrentInstanceProcessing));

        _navigationService.Navigate(PlayVm);
        WeakReferenceMessenger.Default.RegisterAll(this);
    }

    public async Task InitializeAsync()
    {
        await InstallationsVm.InitializeAsync();
        await _identityStore.RefreshAllAccountsAsync();
        if (_identityStore.CurrentAccount is { IsOffline: false })
            await SkinsVm.SyncWithMojangAsync(_identityStore.CurrentAccount);
        _ = Task.Run(async () => await _versionService.GetGameVersionsByTypeAsync(GameLoaderType.Vanilla));

        bool isOnline = await _connectivityService.CheckInternetAccessAsync();
        if (!isOnline)
        {
            var title = LocalizableText.Key(LocKey.Warnings_NoInternetTitle);
            var desc = LocalizableText.Key(LocKey.Warnings_NoInternetDesc);
            _notificationService.ShowWarning(title, desc);
        }
    }

    private void OnAppStorePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AppStore.IsCurrentInstanceProcessing))
        {
            IsEnabledInstancesComboBox = !_appStore.IsCurrentInstanceProcessing;
        }
    }

    private void HandleDragEnter()
    {
        if (_appStore.CurrentOverlayView != null) return;
        _appStore.IsDragDropActive = true;
    }

    private void HandleDragLeave()
    {
        _appStore.IsDragDropActive = false;
    }

    private async Task HandleDropAsync(string[]? files)
    {
        _appStore.IsDragDropActive = false;

        if (files is not { Length: > 0 })
            return;

        using var cts = new CancellationTokenSource();

        var progressVm = _viewModelFactory.CreateProgress(
            onHide: () => _appStore.IsOverlayVisible = false,
            onCancel: () => cts.Cancel());

        progressVm.Title = _localizationService[LocKey.ProgressMenu_ImportingFiles_Title];
        progressVm.Message = string.Format(_localizationService[LocKey.ProgressMenu_ImportingFiles_DescriptionPreparing], files.Length);
        progressVm.IsIndeterminate = false;
        progressVm.ProgressValue = 0;
        progressVm.ProgressText = "0%";

        _overlayService.Show(progressVm);

        try
        {
            var progressHandler = new Progress<(double Percent, string FileName)>(data =>
            {
                progressVm.Report(data.Percent);
                progressVm.Message = string.Format(_localizationService[LocKey.ProgressMenu_ImportingFiles_Description], data.FileName);
            });

            int successCount = await _importOrchestratorService.ProcessDroppedFilesAsync(
                files,
                _instancesStore.SelectedInstance?.CoreModel,
                progressHandler,
                cts.Token);

            if (successCount > 0)
            {
                var title = LocalizableText.Key(LocKey.Success_SuccessImport);
                var desc = LocalizableText.Key(LocKey.Success_SuccessImportDesc, successCount, files.Length);
                _notificationService.ShowSuccess(title, desc);
            }
        }
        catch (OperationCanceledException)
        {
            var title = LocalizableText.Key(LocKey.Info_ImportCanceledTitle);
            var desc = LocalizableText.Key(LocKey.Info_ImportCanceledDesc);
            _notificationService.ShowInfo(title, desc);
        }
        finally
        {
            _overlayService.Close();
        }
    }

    public void Receive(LaunchGameRequestMessage message)
    {
        _dispatcherService.InvokeAsync(async () =>
        {
            await _gameLaunchCoordinator.HandlePlayActionAsync();
        });
    }

    public void Receive(CloseOverlayMessage message) =>
        _overlayService.Close();

    public void Receive(CloseNotificationMessage message) =>
        _notificationService.Remove(message.MessageId);

    public void Dispose()
    {
        PropertyChangedEventManager.RemoveHandler(
            _appStore,
            OnAppStorePropertyChanged,
            nameof(AppStore.IsCurrentInstanceProcessing));
        WeakReferenceMessenger.Default.UnregisterAll(this);
        GC.SuppressFinalize(this);
    }

    // Commands
    [RelayCommand]
    private void Launch() =>
        WeakReferenceMessenger.Default.Send(new LaunchGameRequestMessage());

    [RelayCommand]
    private void Navigate(string pageName)
    {
        switch (pageName)
        {
            case "Play": _navigationService.Navigate(PlayVm); break;
            case "Installations": _navigationService.Navigate(InstallationsVm); break;
            case "Skins": _navigationService.Navigate(SkinsVm); break;
        }
    }

    [RelayCommand]
    private void OpenSettings() =>
        _overlayService.Show(_viewModelFactory.Create<SettingsViewModel>());

    [RelayCommand]
    private void CloseOverlay() =>
        WeakReferenceMessenger.Default.Send(new CloseOverlayMessage());

    [RelayCommand]
    private void OpenLogin()
    {
        var loginVm = _viewModelFactory.Create<LoginViewModel>();
        loginVm.IsAddAccPageOpen = !_identityStore.IsLoggedIn;
        _overlayService.Show(loginVm);
    }

    [RelayCommand]
    private void DragEnter() =>
        HandleDragEnter();

    [RelayCommand]
    private void DragLeave() =>
        HandleDragLeave();

    [RelayCommand]
    private async Task Drop(string[]? files) =>
        await HandleDropAsync(files);
}
