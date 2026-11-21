using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Launcher.Engine.Game.Abstractions;
using Launcher.Desktop.Customization.Models;
using Launcher.UI.WPF.Helpers.Validation;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Services.Customization.Abstractions;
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
    private readonly JvmValidationController _jvmValidation;

    [ObservableProperty]
    private bool? _isJvmArgumentsValid;

    [ObservableProperty]
    private string? _jvmArgumentsValidationError;

    public SettingsStore SettingsStore => _settingsStore;
    public AppStore AppStore => _appStore;

    public SettingsViewModel(
        SettingsStore settingsStore,
        IThemeService themeService,
        ILocalizationService localizationService,
        AppStore appStore,
        IBrowserService browserService,
        IJvmValidationService jvmValidationService)
    {
        _settingsStore = settingsStore;
        _themeService = themeService;
        _localizationService = localizationService;
        _appStore = appStore;
        _browserService = browserService;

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
        var openFileDialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Zip files (*.zip)|*.zip",
            Title = "Select a theme zip file"
        };
        if (openFileDialog.ShowDialog() == true)
        {
            var selectedFile = openFileDialog.FileName;
            await _themeService.ImportTheme(selectedFile);
        }
    }

    private async Task ExecuteImportLanguage(object _)
    {
        var openFileDialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "JSON files (*.json)|*.json",
            Title = "Select a localization json file"
        };
        if (openFileDialog.ShowDialog() == true)
        {
            var selectedFile = openFileDialog.FileName;
            await _localizationService.ImportLocalization(selectedFile);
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
    private async Task ImportLanguage(object parameter) =>
        await ExecuteImportLanguage(parameter);

    [RelayCommand]
    private void OpenGitHub(string? url = null) =>
        _browserService.OpenUrl(!string.IsNullOrWhiteSpace(url) ? url : "https://github.com/TheVekT/Cuda-Launcher");

    [RelayCommand]
    private Task ValidateJvmArgumentsAsync() =>
        _jvmValidation.ValidateNowAsync(_settingsStore.JvmArguments);
}
