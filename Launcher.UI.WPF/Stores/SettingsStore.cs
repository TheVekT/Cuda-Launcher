using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using FluentResults;
using Launcher.Desktop.Config.Abstractions;
using Launcher.Desktop.Config.Models;
using Launcher.Desktop.Customization.Models;
using Launcher.Desktop.Localization.Models;
using Launcher.Engine.Instances.Models;
using Launcher.Engine.System.Abstractions;
using Launcher.UI.WPF.Helpers.Collections;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Services.Customization.Abstractions;
using Launcher.UI.WPF.ViewModels.Config;

namespace Launcher.UI.WPF.Stores;

public partial class SettingsStore : ObservableObject,
    IRecipient<ThemeImportedMessage>,
    IRecipient<IconPackImportedMessage>,
    IRecipient<ThemeChangedMessage>,
    IRecipient<LanguageImportedMessage>
{
    private readonly IThemeService _themeService;
    private readonly IIconPreviewLoader _iconPreviewLoader;
    private readonly ILocalizationService _localizationService;
    private readonly SemaphoreSlim _customizationSync = new(1, 1);
    private bool _isInitialized;

    // General settings
    [ObservableProperty]
    [property: SettingProperty]
    private bool _isKeepLauncherOpen;

    [ObservableProperty]
    [property: SettingProperty]
    private bool _isEnableAutoUpdates;

    [ObservableProperty]
    [property: SettingProperty]
    private bool _isEnableDiscordRichPresence;

    private double _uiScale;

    // Game settings
    [ObservableProperty]
    private long _maxPhysicalRam;

    [ObservableProperty]
    [property: SettingProperty]
    private int _selectedMaxRam;

    [ObservableProperty]
    [property: SettingProperty]
    private bool _isEnableSnapshots;

    [ObservableProperty]
    [property: SettingProperty]
    private bool _isGameFullScreen;

    [ObservableProperty]
    [property: SettingProperty]
    private string _selectedResolution;

    [ObservableProperty]
    [property: SettingProperty]
    private bool _isEnableAutoBackups;

    [ObservableProperty]
    [property: SettingProperty]
    private BackupFrequency _selectedBackupFrequency;

    [ObservableProperty]
    [property: SettingProperty]
    private int _maxBackupCount;

    [ObservableProperty]
    [property: SettingProperty]
    private string _jvmArguments;

    // Localization settings
    private LanguageModel? _selectedLanguage;

    // Theme settings
    [ObservableProperty]
    [property: SettingProperty]
    private string _currentThemePath;

    [ObservableProperty]
    [property: SettingProperty]
    private string _currentIconPackPath;

    // Collections
    public ObservableRangeCollection<ThemeItemViewModel> AvailableThemes { get; } = [];
    public ObservableRangeCollection<IconPackItemViewModel> AvailableIconPacks { get; } = [];
    public ObservableRangeCollection<LanguageModel> AvailableLanguages { get; } = [];
    public ObservableCollection<string> AvailableResolutions { get; } = ["Auto"];

    public IEnumerable<BackupFrequency> BackupFrequencyValues => Enum.GetValues(typeof(BackupFrequency)).Cast<BackupFrequency>();

    public SettingsStore(
        IThemeService themeService,
        IIconPreviewLoader iconPreviewLoader,
        ISysInfoService sysInfoService,
        ISettingsService settingsService,
        ILocalizationService localizationService)
    {
        _themeService = themeService;
        _iconPreviewLoader = iconPreviewLoader;
        _localizationService = localizationService;

        MaxPhysicalRam = sysInfoService.GetTotalRAMInMB();
        var availableRes = sysInfoService.GetPrimaryMonitorResolutions();
        AvailableResolutions.Clear();
        AvailableResolutions.Add("Auto");
        foreach (var res in availableRes)
        {
            AvailableResolutions.Add(res);
        }

        var langs = _localizationService.GetAvailableLanguages();
        AvailableLanguages.ReplaceRange(langs);

        SelectedLanguage = AvailableLanguages.FirstOrDefault(l => l.Code == "en-US") ?? AvailableLanguages.FirstOrDefault()!;

        _isKeepLauncherOpen = false;
        _isEnableAutoUpdates = true;
        _isEnableDiscordRichPresence = true;
        _uiScale = 1.0;

        _selectedMaxRam = MaxPhysicalRam > 16000 ? 4096 : 2048;
        _isEnableSnapshots = false;
        _isGameFullScreen = false;
        _selectedResolution = AvailableResolutions.FirstOrDefault()!;
        _isEnableAutoBackups = true;
        _selectedBackupFrequency = BackupFrequency.Weekly;
        _maxBackupCount = 3;
        _jvmArguments = "";

        _currentThemePath = IconPackConstants.DefaultDarkThemeFile;
        _currentIconPackPath = IconPackConstants.AutoPackId;

        settingsService.Initialize(this);

        if (string.IsNullOrWhiteSpace(_currentIconPackPath) ||
            string.Equals(_currentIconPackPath, IconPackConstants.LegacyAutoPackId, StringComparison.OrdinalIgnoreCase))
        {
            _currentIconPackPath = IconPackConstants.AutoPackId;
        }

        WeakReferenceMessenger.Default.RegisterAll(this);
    }

    public async Task InitializeAsync()
    {
        await _customizationSync.WaitAsync();
        try
        {
            if (_isInitialized)
                return;

            await ReloadThemesInternalAsync();

            var themeResult = await _themeService.ApplyThemeAsync(CurrentThemePath);
            if (themeResult.IsSuccess && !string.Equals(CurrentThemePath, themeResult.Value.FileName, StringComparison.OrdinalIgnoreCase))
            {
                CurrentThemePath = themeResult.Value.FileName;
            }
            UpdateThemeSelectionState();

            await ReloadIconPacksInternalAsync();

            var packResult = await _themeService.ApplyIconPackAsync(CurrentIconPackPath);
            if (packResult.IsFailed)
            {
                CurrentIconPackPath = IconPackConstants.AutoPackId;
                _themeService.ResetIconPack();
            }
            UpdateIconPackSelectionState();

            _isInitialized = true;
        }
        finally
        {
            _customizationSync.Release();
        }
    }

    public async Task<Result> SelectThemeAsync(ThemeItemViewModel item)
    {
        if (!item.IsValid)
            return Result.Fail(item.ValidationError ?? "Theme failed security validation.");

        await _customizationSync.WaitAsync();
        try
        {
            var result = await _themeService.ApplyThemeAsync(item.FileName);
            if (result.IsFailed)
                return result.ToResult();

            CurrentThemePath = result.Value.FileName;
            UpdateThemeSelectionState();
            return Result.Ok();
        }
        finally
        {
            _customizationSync.Release();
        }
    }

    public async Task<Result> SelectIconPackAsync(IconPackItemViewModel item)
    {
        if (!item.IsValid)
            return Result.Fail(item.ValidationError ?? "Icon pack failed security validation.");

        await _customizationSync.WaitAsync();
        try
        {
            string target = item.IsAuto ? IconPackConstants.AutoPackId : item.FileName;
            var result = await _themeService.ApplyIconPackAsync(target);
            if (result.IsFailed)
                return result;

            CurrentIconPackPath = target;
            UpdateIconPackSelectionState();
            return Result.Ok();
        }
        finally
        {
            _customizationSync.Release();
        }
    }

    public void Receive(ThemeImportedMessage message)
    {
        _ = HandleThemeImportedAsync();
    }

    public void Receive(IconPackImportedMessage message)
    {
        _ = HandleIconPackImportedAsync();
    }

    public void Receive(ThemeChangedMessage message)
    {
        RunOnUiThread(() =>
        {
            var autoPack = AvailableIconPacks.FirstOrDefault(p => p.IsAuto);
            autoPack?.UpdatePreviewVisuals(_iconPreviewLoader.GetAutoPreviewIcons());
        });
    }

    public void Receive(LanguageImportedMessage message)
    {
        RunOnUiThread(() =>
        {
            var lastLangCode = SelectedLanguage?.Code;
            var langs = _localizationService.GetAvailableLanguages();
            AvailableLanguages.ReplaceRange(langs);

            var lang = AvailableLanguages.FirstOrDefault(l => l.Code == lastLangCode);
            SelectedLanguage = lang ?? AvailableLanguages.FirstOrDefault(l => l.Code == "en-US") ?? AvailableLanguages.FirstOrDefault()!;
        });
    }

    private async Task HandleThemeImportedAsync()
    {
        try
        {
            await _customizationSync.WaitAsync();
            try
            {
                await ReloadThemesInternalAsync();

                // Hot-reload if the currently active theme archive was overwritten
                var active = AvailableThemes.FirstOrDefault(t =>
                    t.FileName.Equals(CurrentThemePath, StringComparison.OrdinalIgnoreCase));
                if (active is { IsValid: true })
                {
                    await _themeService.ApplyThemeAsync(active.FileName);
                }

                UpdateThemeSelectionState();
            }
            finally
            {
                _customizationSync.Release();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SettingsStore] Error reloading themes after import: {ex.Message}");
        }
    }

    private async Task HandleIconPackImportedAsync()
    {
        try
        {
            await _customizationSync.WaitAsync();
            try
            {
                await ReloadIconPacksInternalAsync();

                // Hot-reload if the currently active icon pack was overwritten
                if (!string.Equals(CurrentIconPackPath, IconPackConstants.AutoPackId, StringComparison.OrdinalIgnoreCase))
                {
                    var active = AvailableIconPacks.FirstOrDefault(p =>
                        !p.IsAuto && p.FileName.Equals(CurrentIconPackPath, StringComparison.OrdinalIgnoreCase));
                    if (active is { IsValid: true })
                    {
                        await _themeService.ApplyIconPackAsync(active.FileName);
                    }
                }

                UpdateIconPackSelectionState();
            }
            finally
            {
                _customizationSync.Release();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SettingsStore] Error reloading icon packs after import: {ex.Message}");
        }
    }

    private async Task ReloadThemesInternalAsync()
    {
        var packages = await _themeService.GetAllThemesAsync();

        await RunOnUiThreadAsync(() =>
        {
            var items = packages
                .Select(p => new ThemeItemViewModel(p, p.FileName.Equals(CurrentThemePath, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            AvailableThemes.ReplaceRange(items);
        });
    }

    private async Task ReloadIconPacksInternalAsync()
    {
        var packages = await _themeService.GetAllIconPacksAsync();

        await RunOnUiThreadAsync(() =>
        {
            bool isAutoSelected = string.IsNullOrWhiteSpace(CurrentIconPackPath) ||
                                  CurrentIconPackPath.Equals(IconPackConstants.AutoPackId, StringComparison.OrdinalIgnoreCase);

            var items = new List<IconPackItemViewModel>(packages.Count + 1)
            {
                IconPackItemViewModel.CreateAuto(_iconPreviewLoader.GetAutoPreviewIcons(), isAutoSelected)
            };

            foreach (var pack in packages)
            {
                var visuals = pack.IsValid ? _iconPreviewLoader.LoadPreviews(pack.Previews) : [];
                bool selected = !isAutoSelected &&
                                (pack.FileName.Equals(CurrentIconPackPath, StringComparison.OrdinalIgnoreCase) ||
                                 pack.Metadata.Id.Equals(CurrentIconPackPath, StringComparison.OrdinalIgnoreCase));

                items.Add(IconPackItemViewModel.CreateFromPackage(pack, visuals, selected));
            }

            AvailableIconPacks.ReplaceRange(items);
        });
    }

    private void UpdateThemeSelectionState()
    {
        RunOnUiThread(() =>
        {
            foreach (var theme in AvailableThemes)
            {
                theme.IsSelected = theme.FileName.Equals(CurrentThemePath, StringComparison.OrdinalIgnoreCase);
            }
        });
    }

    private void UpdateIconPackSelectionState()
    {
        RunOnUiThread(() =>
        {
            bool isAutoSelected = string.IsNullOrWhiteSpace(CurrentIconPackPath) ||
                                  CurrentIconPackPath.Equals(IconPackConstants.AutoPackId, StringComparison.OrdinalIgnoreCase);

            foreach (var pack in AvailableIconPacks)
            {
                pack.IsSelected = pack.IsAuto
                    ? isAutoSelected
                    : !isAutoSelected &&
                      (pack.FileName.Equals(CurrentIconPackPath, StringComparison.OrdinalIgnoreCase) ||
                       pack.Id.Equals(CurrentIconPackPath, StringComparison.OrdinalIgnoreCase));
            }
        });
    }

    private static void RunOnUiThread(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null || dispatcher.CheckAccess())
        {
            action();
            return;
        }

        dispatcher.Invoke(action);
    }

    private static Task RunOnUiThreadAsync(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null || dispatcher.CheckAccess())
        {
            action();
            return Task.CompletedTask;
        }

        return dispatcher.InvokeAsync(action).Task;
    }

    // Getters and Setters
    [SettingProperty]
    public LanguageModel? SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            var actualLanguage = AvailableLanguages.FirstOrDefault(l => l.Code == value?.Code) ?? AvailableLanguages.FirstOrDefault();

            if (_selectedLanguage != actualLanguage && actualLanguage != null)
            {
                _selectedLanguage = actualLanguage;
                OnPropertyChanged();
                Console.WriteLine($"Selected language: {actualLanguage.Name}, code: {actualLanguage.Code}");
                _localizationService.LoadLanguage(actualLanguage.Code);
            }
        }
    }

    [SettingProperty]
    public double UiScale
    {
        get => _uiScale;
        set
        {
            if (Math.Abs(_uiScale - value) >= 0.01)
            {
                _uiScale = value;
                OnPropertyChanged();
            }
        }
    }
}
