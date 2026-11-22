using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Launcher.Desktop.Customization.Models;

namespace Launcher.UI.WPF.ViewModels.Config;

public sealed partial class ThemeItemViewModel : ObservableObject
{
    public ThemePackage Package { get; }

    public string Id => Package.Metadata.Id;
    public string Name => Package.Metadata.Name;
    public string DisplayName => IsValid ? Name : $"{Name} (Invalid)";
    public string Author => Package.Metadata.Author;
    public string Description => Package.Metadata.Description;
    public string Version => Package.Metadata.Version;
    public string FileName => Package.FileName;
    public bool IsValid => Package.IsValid;
    public string? ValidationError => Package.ValidationError;
    public double CardOpacity => IsValid ? 1.0 : 0.6;

    public FontFamily PreviewFont { get; }
    public Brush AppBackgroundBrush { get; }
    public Brush BorderPrimaryBrush { get; }
    public Brush BackgroundSurfaceBrush { get; }
    public Brush BorderSecondaryBrush { get; }
    public Brush InputBackgroundBrush { get; }
    public Brush BackgroundAccentBrush { get; }
    public Brush ForegroundOnAccentBrush { get; }
    public Brush ForegroundPrimaryBrush { get; }
    public Brush ForegroundSecondaryBrush { get; }

    [ObservableProperty]
    private bool _isSelected;

    public ThemeItemViewModel(ThemePackage package, bool isSelected = false)
    {
        Package = package;
        _isSelected = isSelected;

        var colors = package.Preview.Colors;
        PreviewFont = ParseFont(package.Preview.FontFamily);
        AppBackgroundBrush = ParseBrush(colors, "AppBackground");
        BorderPrimaryBrush = ParseBrush(colors, "BorderPrimary");
        BackgroundSurfaceBrush = ParseBrush(colors, "BackgroundSurface");
        BorderSecondaryBrush = ParseBrush(colors, "BorderSecondary");
        InputBackgroundBrush = ParseBrush(colors, "InputBackground");
        BackgroundAccentBrush = ParseBrush(colors, "BackgroundAccent");
        ForegroundOnAccentBrush = ParseBrush(colors, "ForegroundOnAccent");
        ForegroundPrimaryBrush = ParseBrush(colors, "ForegroundPrimary");
        ForegroundSecondaryBrush = ParseBrush(colors, "ForegroundSecondary");
    }

    private static Brush ParseBrush(IReadOnlyDictionary<string, string> colors, string key)
    {
        if (colors.TryGetValue(key, out var raw))
        {
            try
            {
                if (ColorConverter.ConvertFromString(raw) is Color color)
                {
                    var brush = new SolidColorBrush(color);
                    brush.Freeze();
                    return brush;
                }
            }
            catch
            {
                // Fallback to transparent on malformed color literal
            }
        }

        return Brushes.Transparent;
    }

    private static FontFamily ParseFont(string? rawFont)
    {
        if (!string.IsNullOrWhiteSpace(rawFont))
        {
            try
            {
                return new FontFamily(rawFont);
            }
            catch
            {
                // Fallback to Arial
            }
        }

        return new FontFamily("Arial");
    }
}
