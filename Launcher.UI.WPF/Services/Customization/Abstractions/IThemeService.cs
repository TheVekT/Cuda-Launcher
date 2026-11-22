using System.Windows.Media;
using Launcher.Desktop.Customization.Models;

namespace Launcher.UI.WPF.Services.Customization.Abstractions;

public interface IThemeService
{
    ThemeModel? CurrentTheme { get; }

    ThemeModel? GetThemeByFileName(string fileName);

    Task<bool> ImportTheme(string themeFilePath);

    Task<bool> ImportIconPackAsync(string iconPackFilePath);

    List<ThemeModel> ReloadThemes();

    void ChangeTheme(string themeFileName);

    Task ApplyIconPackAsync(IconPackModel iconPack);

    void ResetIconPack();

    IReadOnlyList<Geometry> GetAutoPreviewGeometries();
}
