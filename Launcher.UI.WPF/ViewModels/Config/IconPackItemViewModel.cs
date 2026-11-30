using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Launcher.Desktop.Customization.Models;

namespace Launcher.UI.WPF.ViewModels.Config;

public sealed partial class IconPackItemViewModel : ObservableObject
{
    public IconPackPackage? Package { get; }

    public bool IsAuto { get; }
    public string Id => IsAuto ? IconPackConstants.AutoPackId : Package!.Metadata.Id;
    public string Name => IsAuto ? "Auto" : Package!.Metadata.Name;
    public string DisplayName => IsValid ? Name : $"{Name} (Invalid)";
    public string Author => IsAuto ? "Theme / Default" : Package!.Metadata.Author;
    public string FileName => IsAuto ? IconPackConstants.AutoPackId : Package!.FileName;
    public bool IsValid => IsAuto || Package!.IsValid;
    public string? ValidationError => IsAuto ? null : Package!.ValidationError;
    public double CardOpacity => IsValid ? 1.0 : 0.6;

    public ObservableCollection<object> PreviewVisuals { get; } = [];

    [ObservableProperty]
    private bool _isSelected;

    private IconPackItemViewModel(IconPackPackage? package, bool isAuto, IEnumerable<object> previewVisuals, bool isSelected)
    {
        Package = package;
        IsAuto = isAuto;
        _isSelected = isSelected;

        foreach (var visual in previewVisuals)
            PreviewVisuals.Add(visual);
    }

    public static IconPackItemViewModel CreateAuto(IEnumerable<object> previewVisuals, bool isSelected) =>
        new(null, isAuto: true, previewVisuals, isSelected);

    public static IconPackItemViewModel CreateFromPackage(IconPackPackage package, IEnumerable<object> previewVisuals, bool isSelected) =>
        new(package, isAuto: false, previewVisuals, isSelected);

    public void UpdatePreviewVisuals(IEnumerable<object> visuals)
    {
        PreviewVisuals.Clear();
        foreach (var visual in visuals)
            PreviewVisuals.Add(visual);
    }
}
