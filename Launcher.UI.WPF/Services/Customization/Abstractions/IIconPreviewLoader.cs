using Launcher.Desktop.Customization.Models;

namespace Launcher.UI.WPF.Services.Customization.Abstractions;

public interface IIconPreviewLoader
{
    IReadOnlyList<object> LoadPreviews(IReadOnlyList<IconPreviewItem> items);
    IReadOnlyList<object> GetAutoPreviewIcons();
}
