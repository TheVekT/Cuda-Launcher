using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using Launcher.Engine.Instances.Abstractions;
using Launcher.Engine.Instances.Models;
using Launcher.Desktop.Assets.Abstractions;
using Launcher.Desktop.Config.Abstractions;
using Launcher.Desktop.Config.Models;
using Launcher.UI.WPF.Helpers;
using Launcher.UI.WPF.Helpers.Collections;
using Launcher.UI.WPF.Helpers.Localization;
using Launcher.UI.WPF.Models.Shell;
using Launcher.UI.WPF.Services.Shell.Abstractions;
using Launcher.UI.WPF.Services.Windows.Abstractions;
using Launcher.UI.WPF.ViewModels.Instances.Items;

namespace Launcher.UI.WPF.Stores;

public partial class InstancesStore: ObservableObject
{
    //Services
    private readonly IInstanceFileSystemService _instanceFileSystemService;
    private readonly IInstanceService _instanceService;
    private readonly IIconsService _iconsService;
    private readonly IFileDialogService _fileDialogService;
    private readonly INotificationService _notificationService;

    //Attributes
    [ObservableProperty]
    private InstanceItemViewModel? _selectedInstance;
    [ObservableProperty]
    [property: SettingProperty]
    private string? _lastSelectedInstanceId;
    [ObservableProperty]
    [property: SettingProperty]
    private int _selectedSortIndex;
    
    //Collections
    public ObservableRangeCollection<InstanceItemViewModel> Instances { get; } = new();
    
    public ObservableRangeCollection<string> IconList { get; } = new();
    
    public InstancesStore(
        IInstanceFileSystemService instanceFileSystemService,
        IInstanceService instanceService,
        ISettingsService settingsService,
        IIconsService iconsService,
        IFileDialogService fileDialogService,
        INotificationService notificationService)
    {
        _instanceFileSystemService = instanceFileSystemService;
        _instanceService = instanceService;
        _iconsService = iconsService;
        _fileDialogService = fileDialogService;
        _notificationService = notificationService;

        LoadIcons();
        LoadSavedInstances();
        
        settingsService.Initialize(this);

        if (!string.IsNullOrEmpty(LastSelectedInstanceId))
        {
            var lastSelected = Instances.FirstOrDefault(i => i.Id == LastSelectedInstanceId);
            SelectedInstance = lastSelected ?? Instances.FirstOrDefault();
        }
        ApplySort(SelectedSortIndex);
    }
    
    public string? SelectIconFromFileDialog()
    {
        var filePaths = _fileDialogService.OpenMultipleFiles(
            filter: "Image Files|*.png;*.jpg;*.jpeg;*.ico;*.gif", 
            title: "Select icons");

        return filePaths is { Length: > 0 } ? ProcessIconFiles(filePaths) : null;
    }

    public string? HandleIconDrop(string[]? files)
    {
        return files is { Length: > 0 } ? ProcessIconFiles(files) : null;
    }

    private string? ProcessIconFiles(string[] files)
    {
        string? lastImportedPath = null;
        int importedCount = 0;
        var failedMessages = new List<string>();

        foreach (var filePath in files)
        {
            var result = _iconsService.ImportIcon(filePath);
            if (result.IsSuccess)
            {
                importedCount++;
                lastImportedPath = result.Value;
                CachedImageHelper.Invalidate(result.Value);
            }
            else
            {
                string fileName = Path.GetFileName(filePath);
                string error = result.Errors.FirstOrDefault()?.Message ?? "Unknown error";
                failedMessages.Add($"{fileName} ({error})");
            }
        }

        if (importedCount > 0)
        {
            LoadIcons();
        }

        if (failedMessages.Count > 0)
        {
            string details = failedMessages.Count == 1
                ? failedMessages[0]
                : $"{failedMessages.Count} file(s): {string.Join("; ", failedMessages.Take(3))}" +
                  (failedMessages.Count > 3 ? $" (+{failedMessages.Count - 3} more)" : string.Empty);

            _notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_ImportInstanceIcon_Title),
                LocalizableText.Key(LocKey.Errors_ImportInstanceIcon_Desc, details));
        }

        return lastImportedPath;
    }
    
    
    public InstanceItemViewModel? FindById(string? id) =>
        string.IsNullOrEmpty(id) ? null : Instances.FirstOrDefault(i => i.Id == id);

    public IEnumerable<MinecraftInstance> GetCoreModels() =>
        Instances.Select(i => i.CoreModel);

    private void LoadSavedInstances()
    {
        var loaded = _instanceService.LoadInstances()
            .Select(i => new InstanceItemViewModel(i))
            .ToList();
        Instances.ReplaceRange(loaded);

        if (Instances.Count > 0) SelectedInstance = Instances[0];
    }

    public void DeleteInstance(InstanceItemViewModel instance)
    {
        bool wasSelected = (SelectedInstance == instance);

        _instanceService.DeleteInstance(instance.Id);

        Instances.Remove(instance);

        _instanceFileSystemService.DeleteInstance(instance.CoreModel);

        if (wasSelected)
        {
            SelectedInstance = Instances.FirstOrDefault();
        }
    }
    
    private void LoadIcons()
    {
        var icons = _iconsService.GetAvailableIcons();
    
        IconList.ReplaceRange(icons);
        OnPropertyChanged(nameof(IconList));
    }
    
    public void ApplySort(int sortIndex)
    {
        var lastSelectedInstance = SelectedInstance;
        var items = Instances.ToList();
        IEnumerable<InstanceItemViewModel> sortedItems;

        switch (sortIndex)
        {
            case 0: // Last Played
                sortedItems = items.OrderByDescending(x => x.LastPlayedDate.HasValue)
                    .ThenByDescending(x => x.LastPlayedDate);
                break;

            case 1: // Name
                sortedItems = items.OrderBy(x => x.Name);
                break;

            case 2: // Game Version 
                // Using TryParse to sort versions correctly, treating them as Version objects rather than strings
                sortedItems = items.OrderByDescending(x => 
                {
                    if (Version.TryParse(x.GameVersion, out var v)) return v;
                    return new Version(0, 0);
                });
                break;

            case 3: // Mod Loader
                sortedItems = items.OrderBy(x => x.LoaderType.ToString())
                    .ThenBy(x => x.GameVersion);
                break;
                
            default:
                return;
        }
        Instances.ReplaceRange(sortedItems);

        SelectedInstance = lastSelectedInstance;
    }
    
    //Getters and Setters
    
    partial void OnSelectedInstanceChanged(InstanceItemViewModel? value)
    {
        if (value != null) LastSelectedInstanceId = value.Id;
        else LastSelectedInstanceId = null;
    }
    
    partial void OnSelectedSortIndexChanged(int value) =>
        ApplySort(value);
}
