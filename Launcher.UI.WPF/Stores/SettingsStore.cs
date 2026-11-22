using System.Collections.ObjectModel; 
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Launcher.Engine.Instances.Models;
using Launcher.Engine.System.Abstractions;
using Launcher.Desktop.Config.Abstractions;
using Launcher.Desktop.Config.Models;
using Launcher.Desktop.Customization.Abstractions;
using Launcher.Desktop.Customization.Models;
using Launcher.Desktop.Localization.Models;
using Launcher.UI.WPF.Helpers.Collections;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Services.Customization;
using Launcher.UI.WPF.Services.Customization.Abstractions;

namespace Launcher.UI.WPF.Stores;

public partial class SettingsStore: ObservableObject, 
    IRecipient<ThemeImportedMessage>,
    IRecipient<IconPackImportedMessage>,
    IRecipient<LanguageImportedMessage>
{
    //Services
    private readonly IThemeService _themeService;
    private readonly ILocalizationService _localizationService;
    private readonly IIconPackProvider _iconPackProvider;
    private readonly SemaphoreSlim _iconPackSync = new(1, 1);
    private bool _isInitialized;


    //General settings
    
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
    
    //Game settings
    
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
    
    //Localization Settings
    
    private LanguageModel? _selectedLanguage;
    
    //Theme Settings
    
    [ObservableProperty]
    [property: SettingProperty]
    private string _currentThemePath;

    [ObservableProperty]
    [property: SettingProperty]
    private string _currentIconPackPath;
    
    //Collections
    public ObservableRangeCollection<ThemeModel> AvailableThemes { get; set; } = [];
    public ObservableRangeCollection<IconPackModel> AvailableIconPacks { get; set; } = [];
    public ObservableRangeCollection<LanguageModel> AvailableLanguages { get; set; } = [];
    public ObservableCollection<string> AvailableResolutions { get; set; } = ["Auto"];
    
    public IEnumerable<BackupFrequency> BackupFrequencyValues => Enum.GetValues(typeof(BackupFrequency)).Cast<BackupFrequency>();
    
    public SettingsStore(
        IThemeService themeService,
        ISysInfoService sysInfoService,
        ISettingsService settingsService,
        ILocalizationService localizationService,
        IIconPackProvider iconPackProvider)
    {
        _themeService = themeService;
        _localizationService = localizationService;
        _iconPackProvider = iconPackProvider;
        
        var themes = _themeService.ReloadThemes();
        AvailableThemes.ReplaceRange(themes);

        MaxPhysicalRam = sysInfoService.GetTotalRAMInMB();
        var availableRes = sysInfoService.GetPrimaryMonitorResolutions();
        AvailableResolutions.Clear();
        AvailableResolutions.Add("Auto");
        foreach (var res in availableRes){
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
        
        _currentThemePath = "default-dark.zip";
        _currentIconPackPath = "auto";
        
        settingsService.Initialize(this);

        if (string.Equals(_currentIconPackPath, "theme-default", StringComparison.OrdinalIgnoreCase))
            _currentIconPackPath = "auto";
        
        _themeService.ChangeTheme(_currentThemePath);
        
        WeakReferenceMessenger.Default.RegisterAll(this);
    }

    public async Task InitializeAsync()
    {
        await _iconPackSync.WaitAsync();
        try
        {
            if (_isInitialized)
                return;

            await ReloadIconPacksInternalAsync();
            await ApplyCurrentIconPackInternalAsync(CurrentIconPackPath);
            _isInitialized = true;
        }
        finally
        {
            _iconPackSync.Release();
        }
    }

    public async Task ReloadIconPacksAsync()
    {
        await _iconPackSync.WaitAsync();
        try
        {
            await ReloadIconPacksInternalAsync();
        }
        finally
        {
            _iconPackSync.Release();
        }
    }

    private async Task ReloadIconPacksInternalAsync()
    {
        var packs = await _iconPackProvider.GetAllIconPacksAsync();
        var items = new List<IconPackModel>
        {
            new()
            {
                Id = "auto",
                Name = "Auto",
                Author = "Theme / Default",
                FilePath = "auto",
                IsAuto = true,
                IsValid = true
            }
        };
        items.AddRange(packs);

        AvailableIconPacks.ReplaceRange(items);
    }

    private async Task ApplyCurrentIconPackAsync(string iconPackPath)
    {
        await _iconPackSync.WaitAsync();
        try
        {
            await ApplyCurrentIconPackInternalAsync(iconPackPath);
        }
        finally
        {
            _iconPackSync.Release();
        }
    }

    private async Task ApplyCurrentIconPackInternalAsync(string iconPackPath)
    {
        if (string.IsNullOrWhiteSpace(iconPackPath) ||
            iconPackPath.Equals("auto", StringComparison.OrdinalIgnoreCase) ||
            iconPackPath.Equals("theme-default", StringComparison.OrdinalIgnoreCase))
        {
            _themeService.ResetIconPack();
            return;
        }

        var pack = await _iconPackProvider.ResolveIconPackAsync(iconPackPath);
        if (pack != null)
        {
            await _themeService.ApplyIconPackAsync(pack);
        }
        else
        {
            _themeService.ResetIconPack();
        }
    }
    
    public void Receive(ThemeImportedMessage message)
    {
        var lastThemePath = CurrentThemePath;
        var themes = _themeService.ReloadThemes();
        AvailableThemes.ReplaceRange(themes);
        CurrentThemePath = lastThemePath;
    }

    public async void Receive(IconPackImportedMessage message)
    {
        var lastIconPackPath = CurrentIconPackPath;
        await ReloadIconPacksAsync();
        CurrentIconPackPath = lastIconPackPath;
    }
    
    public void Receive(LanguageImportedMessage message)
    {
        var lastLangCode = SelectedLanguage?.Code;
        var langs = _localizationService.GetAvailableLanguages();
        AvailableLanguages.ReplaceRange(langs);

        var lang = AvailableLanguages.FirstOrDefault(l => l.Code == lastLangCode);
        if (lang != null)
        {
            SelectedLanguage = lang;
        }
        else
        {
            SelectedLanguage = AvailableLanguages.FirstOrDefault(l => l.Code == "en-US") ?? AvailableLanguages.FirstOrDefault()!;
        }
    }
    
    
    //Getters and Setters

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
    
    partial void OnCurrentThemePathChanged(string value)
    {
        _themeService.ChangeTheme(value);
    }

    partial void OnCurrentIconPackPathChanged(string value)
    {
        if (!_isInitialized)
            return;

        _ = ApplyCurrentIconPackAsync(value);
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