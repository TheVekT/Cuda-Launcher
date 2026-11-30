using FluentResults;
using Launcher.Desktop.Customization.Models;

namespace Launcher.Desktop.Customization.Abstractions;

public interface IThemeProvider
{
    Task<IReadOnlyList<ThemePackage>> GetAllThemesAsync(CancellationToken ct = default);

    Task<ThemePackage?> ResolveThemeAsync(string fileNameOrPath, CancellationToken ct = default);

    Task<Result> ImportThemeAsync(string themeFilePath, CancellationToken ct = default);
}
