using System.Windows;
using System.Windows.Media;
using Launcher.Desktop.Customization.Models;
using Launcher.UI.WPF.Services.Customization.Abstractions;

namespace Launcher.UI.WPF.Services.Customization;

public sealed class IconPreviewLoader(
    ThemeXamlLoader xamlLoader,
    ResourceDictionarySlotManager slotManager) : IIconPreviewLoader
{
    public IReadOnlyList<object> LoadPreviews(IReadOnlyList<IconPreviewItem> items)
    {
        if (items.Count == 0)
            return [];

        var visuals = new List<object>(Math.Min(items.Count, 6));

        foreach (var item in items.Take(6))
        {
            try
            {
                object? icon = item.Kind switch
                {
                    IconPreviewKind.GeometryPath => Geometry.Parse(item.Payload),
                    IconPreviewKind.XamlFragment => xamlLoader.LoadValidatedIconFragment(item.Payload).ValueOrDefault,
                    _ => null
                };

                if (icon is Freezable freezable && freezable.CanFreeze)
                    freezable.Freeze();

                if (icon != null)
                    visuals.Add(icon);
            }
            catch
            {
                // Skip malformed preview entries without breaking the settings list
            }
        }

        return visuals;
    }

    public IReadOnlyList<object> GetAutoPreviewIcons()
    {
        var result = new List<object>(IconPackConstants.PreviewIconKeys.Length);

        foreach (var key in IconPackConstants.PreviewIconKeys)
        {
            var icon = slotManager.FindEffectiveAutoIcon(key);
            if (icon != null)
                result.Add(icon);
        }

        return result;
    }
}
