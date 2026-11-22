using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Launcher.Engine.Game.Abstractions;
using Launcher.Desktop.Customization.Models;
using Launcher.UI.WPF.Helpers.Collections;
using Launcher.UI.WPF.Helpers.Localization;
using Launcher.UI.WPF.Helpers.Validation;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Models.Shell;
using Launcher.UI.WPF.Services.Customization.Abstractions;
using Launcher.UI.WPF.Services.Shell.Abstractions;
using Launcher.UI.WPF.Services.Windows.Abstractions;
using Launcher.UI.WPF.Stores;

namespace Launcher.UI.WPF.ViewModels.Config;

public partial class SettingsViewModel : ObservableObject, IDisposable
{
    private readonly SettingsStore _settingsStore;
    private readonly IThemeService _themeService;
    private readonly ILocalizationService _localizationService;
    private readonly AppStore _appStore;
    private readonly IBrowserService _browserService;
    private readonly IFileDialogService _fileDialogService;
    private readonly INotificationService _notificationService;
    private readonly JvmValidationController _jvmValidation;

    [ObservableProperty]
    private bool? _isJvmArgumentsValid;

    [ObservableProperty]
    private string? _jvmArgumentsValidationError;

    public ObservableRangeCollection<IconPackModel> AvailableIconPacks => _settingsStore.AvailableIconPacks;

    public SettingsStore SettingsStore => _settingsStore;
    public AppStore AppStore => _appStore;

    public SettingsViewModel(
        SettingsStore settingsStore,
        IThemeService themeService,
        ILocalizationService localizationService,
        AppStore appStore,
        IBrowserService browserService,
        IFileDialogService fileDialogService,
        INotificationService notificationService,
        IJvmValidationService jvmValidationService)
    {
        _settingsStore = settingsStore;
        _themeService = themeService;
        _localizationService = localizationService;
        _appStore = appStore;
        _browserService = browserService;
        _fileDialogService = fileDialogService;
        _notificationService = notificationService;

        _jvmValidation = new JvmValidationController(
            jvmValidationService,
            (isValid, error) =>
            {
                IsJvmArgumentsValid = isValid;
                JvmArgumentsValidationError = error;
            });

        PropertyChangedEventManager.AddHandler(
            _settingsStore,
            OnSettingsStorePropertyChanged,
            nameof(SettingsStore.JvmArguments));

        if (!string.IsNullOrWhiteSpace(_settingsStore.JvmArguments))
        {
            _ = _jvmValidation.ValidateNowAsync(_settingsStore.JvmArguments);
        }
    }

    private void OnSettingsStorePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsStore.JvmArguments))
        {
            _jvmValidation.ScheduleValidation(_settingsStore.JvmArguments);
        }
    }

    public void Dispose()
    {
        PropertyChangedEventManager.RemoveHandler(
            _settingsStore,
            OnSettingsStorePropertyChanged,
            nameof(SettingsStore.JvmArguments));
        _jvmValidation.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task ExecuteImportTheme(object _)
    {
        var selectedFile = _fileDialogService.OpenFile("Zip files (*.zip)|*.zip", "Select a theme zip file");
        if (!string.IsNullOrEmpty(selectedFile))
        {
            await _themeService.ImportTheme(selectedFile);
        }
    }

    private async Task ExecuteImportLanguage(object _)
    {
        var selectedFile = _fileDialogService.OpenFile("JSON files (*.json)|*.json", "Select a localization json file");
        if (!string.IsNullOrEmpty(selectedFile))
        {
            var result = await _localizationService.ImportLocalization(selectedFile);
            if (!result.IsSuccess)
            {
                _notificationService.ShowError(
                    LocalizableText.Key(LocKey.Errors_ImportLanguage_Title),
                    LocalizableText.Key(LocKey.Errors_ImportLanguage_Desc, result.Error ?? "Unknown error"));
            }
        }
    }

    // Commands
    [RelayCommand]
    private void CloseSelf() =>
        WeakReferenceMessenger.Default.Send(new CloseOverlayMessage());

    [RelayCommand]
    private void SelectTheme(object parameter)
    {
        if (parameter is ThemeModel theme)
        {
            _settingsStore.CurrentThemePath = theme.ZipPath;
        }
    }

    [RelayCommand]
    private async Task ImportTheme(object parameter) =>
        await ExecuteImportTheme(parameter);

    [RelayCommand]
    private void SelectIconPack(object parameter)
    {
        if (parameter is IconPackModel iconPack)
        {
            _settingsStore.CurrentIconPackPath = iconPack.IsAuto ? "auto" : iconPack.FilePath;
        }
    }

    [RelayCommand]
    private async Task ImportIconPack()
    {
        var selectedFile = _fileDialogService.OpenFile("Icon pack files (*.zip;*.xaml)|*.zip;*.xaml", "Select an icon pack");
        if (!string.IsNullOrEmpty(selectedFile))
        {
            await _themeService.ImportIconPackAsync(selectedFile);
        }
    }

    [RelayCommand]
    private async Task ImportLanguage(object parameter) =>
        await ExecuteImportLanguage(parameter);

    [RelayCommand]
    private void OpenGitHub(string? url = null) =>
        _browserService.OpenUrl(!string.IsNullOrWhiteSpace(url) ? url : "https://github.com/TheVekT/Cuda-Launcher");

    [RelayCommand]
    private Task ValidateJvmArgumentsAsync() =>
        _jvmValidation.ValidateNowAsync(_settingsStore.JvmArguments);
}
