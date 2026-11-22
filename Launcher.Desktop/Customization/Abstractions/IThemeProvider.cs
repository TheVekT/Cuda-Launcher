using Launcher.Desktop.Customization.Models;

namespace Launcher.Desktop.Customization.Abstractions;

public interface IThemeProvider
{
    List<ThemeModel> GetAllThemes();
    
    ThemeModel? GetThemeByFileName(string fileName);
    
    Task<ImportResult> ImportThemeAsync(string themeFilePath);
    
    ThemeModel? ExtractAndProcessTheme(string themeFileNameOrZipPath);
}
