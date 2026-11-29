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

public partial class EditInstanceViewModel : ObservableObject, IDisposable
{
    //Services
    private readonly IGameVersionService _versionService;
    private readonly IDispatcherService _dispatcherService;
    private readonly IIconsService _iconsService;
    private readonly JvmValidationController _jvmValidation;
    
    //Stores
    private readonly InstancesStore _instancesStore;
    private readonly SettingsStore _settingsStore;
    
    //Attributes
    public List<ModLoaderItem> AvailableLoaders { get; } =
    [
        new("Vanilla", "150px-Grass_Block_JE7_BE6.png"),
        // new("OptiFine", "optifine-default.png"),
        new("Forge", "forge-default.png"),
        new("NeoForge", "neoforge-default.png"),
        new("Fabric", "fabric-default.png"),
        new("Quilt", "quilt-default.png")
    ];
    
    private readonly MinecraftInstance _instance;
    
    [ObservableProperty]
    private string? _selectedIcon;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SuggestedName))]
    private string? _selectedGameVersion;
    [ObservableProperty]
    private string? _installationName;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SuggestedName))]
    private ModLoaderItem? _selectedModLoader;
    [ObservableProperty]
    private string? _selectedLoaderVersion;
    [ObservableProperty]
    private IsolationType _selectedIsolation = IsolationType.Global;
    [ObservableProperty]
    private bool _useGlobalGameSettings;
    [ObservableProperty]
    private bool _useGlobalBackupSettings;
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
    public ObservableRangeCollection<string> LoaderVersions { get; } = new();
    
    //public properties
    public InstancesStore InstancesStore => _instancesStore;
    public SettingsStore SettingsStore => _settingsStore;
    
    public EditInstanceViewModel(MinecraftInstance instance,
        IGameVersionService versionService,
        IDispatcherService dispatcherService,
        IIconsService iconsService,
        IJvmValidationService jvmValidationService,
        InstancesStore instancesStore, 
        SettingsStore settingsStore)
    {
        _instance = instance;
        
        _versionService = versionService;
        _dispatcherService = dispatcherService;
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
        IsViewReady = false;

        // Let WPF paint the skeleton frame immediately before populating bindings and fetching loader versions.
        await _dispatcherService.YieldToRenderAsync();

        InstallationName = _instance.Name;
        SelectedGameVersion = _instance.GameVersion;
        SelectedLoaderVersion = _instance.LoaderType == GameLoaderType.Vanilla ? null : _instance.LoaderVersion;
        SelectedIcon = _instancesStore.IconList.FirstOrDefault(fullPath =>
            _iconsService.GetIconName(fullPath) == _instance.IconPath);
        UseGlobalGameSettings = _instance.GameSettings.AllocatedMemory == null;
        if (UseGlobalGameSettings)
        {
            RefreshGlobalGameSettings();
        }
        else
        {
            SelectedMaxRam = _instance.GameSettings.AllocatedMemory!.Value;
            IsGameFullscreen = _instance.GameSettings.Fullscreen!.Value;
            SelectedResolution = _instance.GameSettings.GameResolution;
            JvmArguments = _instance.GameSettings.JvmArgs;
        }
        UseGlobalBackupSettings = _instance.BackupSettings.SavesBackupSettings == BackupPolicy.Inherit;
        if (UseGlobalBackupSettings)
        {
            RefreshGlobalBackupSettings();
        }
        else
        {
            IsEnableAutoBackups = _instance.BackupSettings.SavesBackupSettings == BackupPolicy.ForceOn;
            SelectedBackupFrequency = _instance.BackupSettings.SavesBackupFrequency!.Value;
            MaxBackupCount = _instance.BackupSettings.SavesMaxBackups!.Value;
        }

        string targetLoaderName = _instance.LoaderType.ToString();
        SelectedModLoader = AvailableLoaders.FirstOrDefault(l => l.Name == targetLoaderName)
                            ?? AvailableLoaders.FirstOrDefault();
        SelectedIsolation = _instance.IsolationType;

        await RefreshLoaderVersions();

        IsViewReady = true;
    }
    
    private void SaveNewInstanceSettings()
    {
        var finalName = string.IsNullOrWhiteSpace(InstallationName) 
            ? SuggestedName 
            : InstallationName;

        _instance.Name = finalName;
        _instance.IconPath = !string.IsNullOrEmpty(SelectedIcon) 
            ? _iconsService.GetIconName(SelectedIcon) 
            : _iconsService.GetIconName(_instancesStore.IconList.FirstOrDefault() ?? "");
        _instance.LoaderVersion = (SelectedModLoader?.Name == "Vanilla") ? null : SelectedLoaderVersion;
        _instance.GameSettings.AllocatedMemory = UseGlobalGameSettings ? null : SelectedMaxRam;
        _instance.GameSettings.Fullscreen = UseGlobalGameSettings ? null : IsGameFullscreen;
        _instance.GameSettings.GameResolution =
            UseGlobalGameSettings ? null : (IsGameFullscreen ? "Auto" : SelectedResolution);
        _instance.GameSettings.JvmArgs = UseGlobalGameSettings ? null : JvmArguments;
        _instance.BackupSettings.SavesBackupSettings = UseGlobalBackupSettings
            ? BackupPolicy.Inherit
            : (IsEnableAutoBackups ? BackupPolicy.ForceOn : BackupPolicy.ForceOff);
        _instance.BackupSettings.SavesBackupFrequency =
            UseGlobalBackupSettings ? null : SelectedBackupFrequency;
        _instance.BackupSettings.SavesMaxBackups = UseGlobalBackupSettings ? null : MaxBackupCount;
        
        WeakReferenceMessenger.Default.Send(new InstanceUpdatedMessage(_instance)); 
        WeakReferenceMessenger.Default.Send(new CloseOverlayMessage());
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
            var currentSavedVersion = SelectedLoaderVersion;
            
            await _dispatcherService.InvokeAsync(() => 
            {
                LoaderVersions.ReplaceRange(versionList);

                if (!string.IsNullOrEmpty(currentSavedVersion) && LoaderVersions.Contains(currentSavedVersion))
                {
                    SelectedLoaderVersion = currentSavedVersion;
                }
                else
                {
                    SelectedLoaderVersion = LoaderVersions.FirstOrDefault();
                }
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[VM] Ошибка RefreshLoaderVersions: {ex.Message}");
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
    
    //Getters and Setters
    partial void OnUseGlobalGameSettingsChanged(bool value)
    {
        if (value) RefreshGlobalGameSettings();
    }
    
    partial void OnUseGlobalBackupSettingsChanged(bool value)
    {
        if (value) RefreshGlobalBackupSettings();
    }

    public string SuggestedName
    {
        get
        {
            if (string.IsNullOrEmpty(SelectedGameVersion)) return "New Installation";
            return $"{SelectedModLoader?.Name} {SelectedGameVersion}";
        }
    }
    
    #region Relay Commands
    
    [RelayCommand]
    private void CloseSelf() =>
        WeakReferenceMessenger.Default.Send(new CloseOverlayMessage());

    [RelayCommand]
    private void Save() =>
        SaveNewInstanceSettings();
    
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
    
    #endregion
}