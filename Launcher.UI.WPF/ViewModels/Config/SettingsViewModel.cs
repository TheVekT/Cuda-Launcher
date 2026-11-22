using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Launcher.Engine.Game.Abstractions;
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

    public ObservableRangeCollection<ThemeItemViewModel> AvailableThemes => _settingsStore.AvailableThemes;
    public ObservableRangeCollection<IconPackItemViewModel> AvailableIconPacks => _settingsStore.AvailableIconPacks;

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

    // Commands
    [RelayCommand]
    private void CloseSelf() =>
        WeakReferenceMessenger.Default.Send(new CloseOverlayMessage());

    [RelayCommand]
    private async Task SelectThemeAsync(ThemeItemViewModel? theme)
    {
        if (theme == null) return;

        var result = await _settingsStore.SelectThemeAsync(theme);
        if (result.IsFailed)
        {
            string reason = result.Errors.FirstOrDefault()?.Message ?? "Invalid XAML";
            _notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_ThemeValidation_Title),
                LocalizableText.Key(LocKey.Errors_ThemeValidation_Desc, theme.Name, reason));
        }
    }

    [RelayCommand]
    private async Task ImportThemeAsync()
    {
        var selectedFile = _fileDialogService.OpenFile("Zip files (*.zip)|*.zip", "Select a theme zip file");
        if (string.IsNullOrEmpty(selectedFile)) return;

        var result = await _themeService.ImportThemeAsync(selectedFile);
        if (result.IsFailed)
        {
            _notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_ImportTheme_Title),
                LocalizableText.Key(LocKey.Errors_ImportTheme_Desc, result.Errors.FirstOrDefault()?.Message ?? "Unknown error"));
            return;
        }

        WeakReferenceMessenger.Default.Send(new ThemeImportedMessage());
    }

    [RelayCommand]
    private async Task SelectIconPackAsync(IconPackItemViewModel? iconPack)
    {
        if (iconPack == null) return;

        var result = await _settingsStore.SelectIconPackAsync(iconPack);
        if (result.IsFailed)
        {
            string reason = result.Errors.FirstOrDefault()?.Message ?? "Invalid XAML";
            _notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_IconPackValidation_Title),
                LocalizableText.Key(LocKey.Errors_IconPackValidation_Desc, iconPack.Name, reason));
        }
    }

    [RelayCommand]
    private async Task ImportIconPackAsync()
    {
        var selectedFile = _fileDialogService.OpenFile("Icon pack files (*.zip;*.xaml)|*.zip;*.xaml", "Select an icon pack");
        if (string.IsNullOrEmpty(selectedFile)) return;

        var result = await _themeService.ImportIconPackAsync(selectedFile);
        if (result.IsFailed)
        {
            _notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_ImportIconPack_Title),
                LocalizableText.Key(LocKey.Errors_ImportIconPack_Desc, result.Errors.FirstOrDefault()?.Message ?? "Unknown error"));
            return;
        }

        WeakReferenceMessenger.Default.Send(new IconPackImportedMessage());
    }

    [RelayCommand]
    private async Task ImportLanguageAsync()
    {
        var selectedFile = _fileDialogService.OpenFile("JSON files (*.json)|*.json", "Select a localization json file");
        if (string.IsNullOrEmpty(selectedFile)) return;

        var result = await _localizationService.ImportLocalizationAsync(selectedFile);
        if (result.IsFailed)
        {
            _notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_ImportLanguage_Title),
                LocalizableText.Key(LocKey.Errors_ImportLanguage_Desc, result.Errors.FirstOrDefault()?.Message ?? "Unknown error"));
            return;
        }

        WeakReferenceMessenger.Default.Send(new LanguageImportedMessage());
    }

    [RelayCommand]
    private void OpenGitHub(string? url = null) =>
        _browserService.OpenUrl(!string.IsNullOrWhiteSpace(url) ? url : "https://github.com/TheVekT/Cuda-Launcher");

    [RelayCommand]
    private Task ValidateJvmArgumentsAsync() =>
        _jvmValidation.ValidateNowAsync(_settingsStore.JvmArguments);
}
