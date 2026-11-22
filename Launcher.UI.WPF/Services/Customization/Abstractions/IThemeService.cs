using FluentResults;
using Launcher.Desktop.Customization.Models;

namespace Launcher.UI.WPF.Services.Customization.Abstractions;

public interface IThemeService
{
    ThemePackage? CurrentTheme { get; }

    Task<IReadOnlyList<ThemePackage>> GetAllThemesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<IconPackPackage>> GetAllIconPacksAsync(CancellationToken ct = default);

    Task<ThemePackage?> ResolveThemeAsync(string fileName, CancellationToken ct = default);

    Task<Result> ImportThemeAsync(string themeFilePath, CancellationToken ct = default);

    Task<Result> ImportIconPackAsync(string iconPackFilePath, CancellationToken ct = default);

    Task<Result<ThemePackage>> ApplyThemeAsync(string themeFileName, CancellationToken ct = default);

    Task<Result> ApplyIconPackAsync(string iconPackFileNameOrId, CancellationToken ct = default);

    void ResetIconPack();
}
