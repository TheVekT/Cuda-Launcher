using CommunityToolkit.Mvvm.ComponentModel;
using Launcher.Engine.Common.Enums;
using Launcher.Engine.Instances.Models;

namespace Launcher.UI.WPF.ViewModels.Instances.Items;

/// <summary>
/// Observable UI wrapper around <see cref="MinecraftInstance"/> so ComboBox and list bindings react to mutations.
/// </summary>
public partial class InstanceItemViewModel : ObservableObject
{
    public MinecraftInstance CoreModel { get; }

    public string Id => CoreModel.Id;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _iconPath = "logo.png";

    [ObservableProperty]
    private string _gameVersion = string.Empty;

    [ObservableProperty]
    private GameLoaderType _loaderType;

    [ObservableProperty]
    private string? _loaderVersion;

    [ObservableProperty]
    private IsolationType _isolationType;

    [ObservableProperty]
    private DateTime? _lastPlayedDate;

    public InstanceItemViewModel(MinecraftInstance coreModel)
    {
        CoreModel = coreModel ?? throw new ArgumentNullException(nameof(coreModel));
        UpdateFrom(coreModel);
    }

    /// <summary>
    /// Synchronizes observable UI properties from the underlying domain model.
    /// </summary>
    public void UpdateFrom(MinecraftInstance instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        Name = instance.Name;
        IconPath = instance.IconPath;
        GameVersion = instance.GameVersion;
        LoaderType = instance.LoaderType;
        LoaderVersion = instance.LoaderVersion;
        IsolationType = instance.IsolationType;
        LastPlayedDate = instance.LastPlayedDate;

        OnPropertyChanged(nameof(CoreModel));
    }
}
