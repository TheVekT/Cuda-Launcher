using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Launcher.Engine.Common.Enums;
using Launcher.Engine.Game.Abstractions;
using Launcher.Engine.Instances.Models;
using Launcher.Desktop.Assets.Abstractions;
using Launcher.UI.WPF.Helpers.Collections;
using Launcher.UI.WPF.Helpers.Validation;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Models.Instances;
using Launcher.UI.WPF.Services.Windows.Abstractions;
using Launcher.UI.WPF.Stores;

namespace Launcher.UI.WPF.ViewModels.Instances;

public partial class AddInstanceViewModel : ObservableObject, IDisposable
{
    //Services
    private readonly IGameVersionService _versionService;
    private readonly IDispatcherService _dispatcherService;
    private readonly IBrowserService _browserService;
    private readonly IIconsService _iconsService;
    private readonly JvmValidationController _jvmValidation;
    private bool _isInitializing;
    
    //Stores
    private readonly InstancesStore _instancesStore;
    private readonly SettingsStore _settingsStore;
    
    public bool CreatingPage1Visible { get; set; } = true;
    public bool CreatingPage2Visible { get; set; } = false;
    
    //Attributes
    public List<ModLoaderItem> AvailableLoaders { get; } = new()
    {
        new("Vanilla", "150px-Grass_Block_JE7_BE6.png"),
        // new("OptiFine", "optifine-default.png"),
        new("Forge", "forge-default.png"),
        new("NeoForge", "neoforge-default.png"),
        new("Fabric", "fabric-default.png"),
        new("Quilt", "quilt-default.png")
    };

    [ObservableProperty]
    private bool _irisAndSodiumVisible;
    [ObservableProperty]
    private bool _installPerformanceMods;
    [ObservableProperty]
    private string? _selectedIcon;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SuggestedName))]
    private string? _selectedGameVersion;
    [ObservableProperty]
    private string? _installationName;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SuggestedName))]
    [NotifyPropertyChangedFor(nameof(IsPartialIsolationVisible))]
    [NotifyPropertyChangedFor(nameof(RecommendedIsolation))]
    [NotifyPropertyChangedFor(nameof(IsGlobalIsolationRecommended))]
    [NotifyPropertyChangedFor(nameof(IsFullIsolationRecommended))]
    private ModLoaderItem? _selectedModLoader;
    [ObservableProperty]
    private string? _selectedLoaderVersion;
    [ObservableProperty]
    private bool _useGlobalGameSettings;
    [ObservableProperty]
    private bool _useGlobalBackupSettings;
    [ObservableProperty]
    private bool _isCreatingInstance;
    [ObservableProperty]
    private IsolationType _selectedIsolation = IsolationType.Global;
    [ObservableProperty]
    private int _selectedMaxRam;
    [ObservableProperty]
    private bool _isGameFullscreen;
    [ObservableProperty]
    private string? _selectedResolution;
    [ObservableProperty]
    private bool _isEnableAutoBackups;
    [ObservableProperty]
    private BackupFrequency _selectedBackupFrequency;
    [ObservableProperty]
    private int _maxBackupCount;
    [ObservableProperty]
    private string? _jvmArguments;
    [ObservableProperty]
    private bool? _isJvmArgumentsValid;
    [ObservableProperty]
    private string? _jvmArgumentsValidationError;
    
    [ObservableProperty]
    private bool _isViewReady;
    
    //Collections
    public ObservableRangeCollection<string> GameVersions { get; } = new(); 
    public ObservableRangeCollection<string> LoaderVersions { get; } = new();
    
    //public properties
    public InstancesStore InstancesStore => _instancesStore;
    public SettingsStore SettingsStore => _settingsStore;
    
    public AddInstanceViewModel(IGameVersionService versionService,
        IDispatcherService dispatcherService,
        IBrowserService browserService,
        IIconsService iconsService,
        IJvmValidationService jvmValidationService,
        InstancesStore instancesStore, 
        SettingsStore settingsStore)
    {
        _versionService = versionService;
        _dispatcherService = dispatcherService;
        _browserService = browserService;
        _iconsService = iconsService;
        
        _instancesStore = instancesStore;
        _settingsStore = settingsStore;

        _jvmValidation = new JvmValidationController(
            jvmValidationService,
            (isValid, error) =>
            {
                IsJvmArgumentsValid = isValid;
                JvmArgumentsValidationError = error;
            });
    }

    partial void OnJvmArgumentsChanged(string? value) =>
        _jvmValidation.ScheduleValidation(value);

    [RelayCommand]
    private Task ValidateJvmArgumentsAsync() =>
        _jvmValidation.ValidateNowAsync(JvmArguments);

    public void Dispose()
    {
        _jvmValidation.Dispose();
        GC.SuppressFinalize(this);
    }
    
    public async Task InitializeAsync()
    {
        _isInitializing = true;
        IsViewReady = false;

        // Let WPF render the skeleton frame immediately before populating heavy form bindings/data.
        await _dispatcherService.YieldToRenderAsync();

        try
        {
            InstallationName = string.Empty;
            SelectedIsolation = IsolationType.Global;
            SelectedMaxRam = SettingsStore.SelectedMaxRam;
            IsGameFullscreen = SettingsStore.IsGameFullScreen;
            SelectedResolution = SettingsStore.SelectedResolution;
            IsEnableAutoBackups = SettingsStore.IsEnableAutoBackups;
            SelectedBackupFrequency = SettingsStore.SelectedBackupFrequency;
            MaxBackupCount = SettingsStore.MaxBackupCount;
            JvmArguments = SettingsStore.JvmArguments;
            UseGlobalGameSettings = true;
            UseGlobalBackupSettings = true;
            InstallPerformanceMods = false;
            SelectedModLoader = AvailableLoaders.FirstOrDefault(l => l.Name == "Vanilla")
                                ?? AvailableLoaders.FirstOrDefault()!;
            CreatingPage1Visible = true;
            CreatingPage2Visible = false;
            OnPropertyChanged(nameof(CreatingPage1Visible));
            OnPropertyChanged(nameof(CreatingPage2Visible));

            if (_instancesStore.IconList.Count > 0)
            {
                SelectedIcon = _instancesStore.IconList.FirstOrDefault()!;
            }

            await RefreshGameVersions();
            RefreshPerfomanceModsVisibility();
        }
        finally
        {
            _isInitializing = false;
        }

        IsViewReady = true;
    }

    private void RefreshGlobalGameSettings()
    {
        SelectedMaxRam = SettingsStore.SelectedMaxRam;
        IsGameFullscreen = SettingsStore.IsGameFullScreen;
        SelectedResolution = SettingsStore.SelectedResolution;
        JvmArguments = SettingsStore.JvmArguments;
    }
    
    private void RefreshGlobalBackupSettings()
    {
        IsEnableAutoBackups = SettingsStore.IsEnableAutoBackups;
        SelectedBackupFrequency = SettingsStore.SelectedBackupFrequency;
        MaxBackupCount = SettingsStore.MaxBackupCount;
    }
    
    private async Task RefreshLoaderVersions()
    {
        try
        {
            var type = GetLoaderType(SelectedModLoader?.Name);
            
            if (type == GameLoaderType.Vanilla || string.IsNullOrEmpty(SelectedGameVersion))
            {
                await _dispatcherService.InvokeAsync(() => 
                {
                    LoaderVersions.Clear();
                    SelectedLoaderVersion = null;
                });
                return;
            }
            
            var loadedVersions = await _versionService.GetLoaderVersionsAsync(type, SelectedGameVersion);
            var versionList = loadedVersions.ToList();
            
            var recommendedVersion = await _versionService.GetRecommendedLoaderVersionAsync(type, SelectedGameVersion);

            await _dispatcherService.InvokeAsync(() => 
            {
                LoaderVersions.ReplaceRange(versionList);
                SelectedLoaderVersion = recommendedVersion ?? LoaderVersions.FirstOrDefault();
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[VM] Ошибка RefreshLoaderVersions: {ex.Message}");
        }
    }

    private async Task RefreshGameVersions()
    {
        try 
        {
            await _dispatcherService.InvokeAsync(() => SelectedGameVersion = null);

            GameLoaderType type = GetLoaderType(SelectedModLoader?.Name);
            
            var loadedVersions = await _versionService.GetGameVersionsByTypeAsync(type, _settingsStore.IsEnableSnapshots);
            var versionList = loadedVersions.ToList(); 

            await _dispatcherService.InvokeAsync(() => 
            {
                GameVersions.ReplaceRange(versionList);
                SelectedGameVersion = GameVersions.FirstOrDefault();
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[VM] Ошибка RefreshGameVersions: {ex.Message}");
        }
    }
    
    private GameLoaderType GetLoaderType(string? uiName)
    {
        return uiName switch
        {
            "Forge" => GameLoaderType.Forge,
            "NeoForge" => GameLoaderType.NeoForge,
            "Fabric" => GameLoaderType.Fabric,
            "Quilt" => GameLoaderType.Quilt,
            _ => GameLoaderType.Vanilla
        };
    }
    
    private Task Create()
    {
        if (string.IsNullOrEmpty(SelectedGameVersion)) return Task.CompletedTask;
        IsCreatingInstance = true;
        var finalName = string.IsNullOrWhiteSpace(InstallationName) 
            ? SuggestedName 
            : InstallationName;

        var newInstance = new MinecraftInstance
        {
            Id = Guid.NewGuid().ToString(),
            Name = finalName,
            IconPath = !string.IsNullOrEmpty(SelectedIcon) 
                ? _iconsService.GetIconName(SelectedIcon) 
                : _iconsService.GetIconName(_instancesStore.IconList.FirstOrDefault() ?? ""),
            GameVersion = SelectedGameVersion,
            LoaderVersion = (SelectedModLoader?.Name == "Vanilla") ? null : SelectedLoaderVersion,
            LoaderType = GetLoaderType(SelectedModLoader?.Name),
            IsolationType = (!IsPartialIsolationVisible && SelectedIsolation == IsolationType.Partial)
                ? RecommendedIsolation
                : SelectedIsolation,
            LastPlayedDate = null,
            GameSettings = new GameSettings
            {
                AllocatedMemory = UseGlobalGameSettings ? null : SelectedMaxRam,
                Fullscreen = UseGlobalGameSettings ? null : IsGameFullscreen,
                GameResolution = UseGlobalGameSettings ? null : (IsGameFullscreen ? "Auto" : SelectedResolution),
                JvmArgs = UseGlobalGameSettings ? null : JvmArguments
            },
            BackupSettings = new BackupSettings
            {
                SavesBackupSettings = UseGlobalBackupSettings 
                    ? BackupPolicy.Inherit 
                    : (IsEnableAutoBackups ? BackupPolicy.ForceOn : BackupPolicy.ForceOff),
                SavesBackupFrequency = UseGlobalBackupSettings ? null : SelectedBackupFrequency,
                SavesMaxBackups = UseGlobalBackupSettings ? null : MaxBackupCount,
                LastBackupDate = null
            },
            RequestPerformanceMods = InstallPerformanceMods
        };
        
        WeakReferenceMessenger.Default.Send(new InstanceCreatedMessage(newInstance));
        IsCreatingInstance = false;
        return Task.CompletedTask;
    }

    private void RefreshPerfomanceModsVisibility()
    {
        var loaderName = SelectedModLoader?.Name;
        if (loaderName == "Quilt" ||
            loaderName == "NeoForge" ||
            loaderName == "Fabric")
        {
            IrisAndSodiumVisible = SelectedIsolation != IsolationType.Global;
        }
        else
        {
            IrisAndSodiumVisible = false;
        }
    }
    
    //Getters and Setters
    
    partial void OnUseGlobalGameSettingsChanged(bool value)
    {
        if (value) RefreshGlobalGameSettings();
    }
    
    partial void OnUseGlobalBackupSettingsChanged(bool value)
    {
        if (value) RefreshGlobalBackupSettings();
    }
    
    // ReSharper disable once UnusedParameterInPartialMethod
    partial void OnSelectedGameVersionChanged(string? value)
    {
        if (!_isInitializing)
            _ = RefreshLoaderVersions();
    }

    // ReSharper disable once UnusedParameterInPartialMethod
    partial void OnSelectedIsolationChanged(IsolationType value)
    {
        RefreshPerfomanceModsVisibility();
    }
    
    public string SuggestedName
    {
        get
        {
            if (string.IsNullOrEmpty(SelectedGameVersion)) return "New Installation";
            return $"{SelectedModLoader?.Name} {SelectedGameVersion}";
        }
    }

    public bool IsPartialIsolationVisible => SelectedModLoader?.Name != "Vanilla";

    public IsolationType RecommendedIsolation => 
        SelectedModLoader?.Name == "Vanilla" ? IsolationType.Global : IsolationType.Full;

    public bool IsGlobalIsolationRecommended => RecommendedIsolation == IsolationType.Global;

    public bool IsFullIsolationRecommended => RecommendedIsolation == IsolationType.Full;
    
    partial void OnSelectedModLoaderChanged(ModLoaderItem? value)
    {
        // When switching to Vanilla or if currently selected isolation is hidden/unsupported,
        // reset back to the recommended isolation.
        if (!IsPartialIsolationVisible && SelectedIsolation == IsolationType.Partial)
            SelectedIsolation = RecommendedIsolation;
        else if (value?.Name == "Vanilla")
            SelectedIsolation = IsolationType.Global;
        else if (SelectedIsolation == IsolationType.Global)
            SelectedIsolation = IsolationType.Full;
        
        if (!_isInitializing)
        {
            _ = RefreshGameVersions();
            _ = RefreshLoaderVersions();
        }
        RefreshPerfomanceModsVisibility();
    }
    
    //Commands
    [RelayCommand]
    private void ToggleCreatingPage()
    {
        // Ensure hidden partial isolation cannot remain selected when navigating between pages
        if (!IsPartialIsolationVisible && SelectedIsolation == IsolationType.Partial)
            SelectedIsolation = RecommendedIsolation;

        _dispatcherService.Invoke(() =>
        {
            CreatingPage1Visible = !CreatingPage1Visible;
            CreatingPage2Visible = !CreatingPage2Visible;
            OnPropertyChanged(nameof(CreatingPage1Visible));
            OnPropertyChanged(nameof(CreatingPage2Visible));
        });
    }

    [RelayCommand]
    private void CloseSelf() =>
        WeakReferenceMessenger.Default.Send(new CloseOverlayMessage());
    
    [RelayCommand]
    private async Task CreateInstance() =>
        await Create();

    [RelayCommand]
    private void SelectIcon()
    {
        var imported = _instancesStore.SelectIconFromFileDialog();
        if (!string.IsNullOrEmpty(imported))
            SelectedIcon = imported;
    }
    
    [RelayCommand]
    private void DropIcon(string[]? files)
    {
        var imported = _instancesStore.HandleIconDrop(files);
        if (!string.IsNullOrEmpty(imported))
            SelectedIcon = imported;
    }
    
    [RelayCommand]
    private void OpenIsolationGuide() =>
        _browserService.OpenUrl("https://github.com/TheVekT/Cuda-Launcher/blob/main/docs/Instance-Isolation.md");
    
}