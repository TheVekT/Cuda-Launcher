using System.Diagnostics;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.Messaging;
using FluentResults;
using Launcher.Desktop.Customization.Abstractions;
using Launcher.Desktop.Customization.Models;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Services.Customization.Abstractions;

namespace Launcher.UI.WPF.Services.Customization;

public sealed class ThemeService(
    IThemeProvider themeProvider,
    IIconPackProvider iconPackProvider,
    ThemeXamlLoader xamlLoader,
    ResourceDictionarySlotManager slotManager) : IThemeService
{
    private ThemePackage? _currentTheme;

    public ThemePackage? CurrentTheme => _currentTheme;

    public Task<IReadOnlyList<ThemePackage>> GetAllThemesAsync(CancellationToken ct = default) =>
        themeProvider.GetAllThemesAsync(ct);

    public Task<IReadOnlyList<IconPackPackage>> GetAllIconPacksAsync(CancellationToken ct = default) =>
        iconPackProvider.GetAllIconPacksAsync(ct);

    public Task<ThemePackage?> ResolveThemeAsync(string fileName, CancellationToken ct = default) =>
        themeProvider.ResolveThemeAsync(fileName, ct);

    public Task<Result> ImportThemeAsync(string themeFilePath, CancellationToken ct = default) =>
        themeProvider.ImportThemeAsync(themeFilePath, ct);

    public Task<Result> ImportIconPackAsync(string iconPackFilePath, CancellationToken ct = default) =>
        iconPackProvider.ImportIconPackAsync(iconPackFilePath, ct);

    public async Task<Result<ThemePackage>> ApplyThemeAsync(string themeFileName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(themeFileName))
            return Result.Fail<ThemePackage>("Theme file name is empty.");

        var result = await TryApplySpecificThemeAsync(themeFileName, ct);
        if (result.IsSuccess)
            return result;

        // If no theme is active yet (e.g. startup with broken/deleted theme), fall back to default-dark.zip.
        if (_currentTheme == null &&
            !themeFileName.Equals(IconPackConstants.DefaultDarkThemeFile, StringComparison.OrdinalIgnoreCase))
        {
            var fallback = await TryApplySpecificThemeAsync(IconPackConstants.DefaultDarkThemeFile, ct);
            if (fallback.IsSuccess)
                return fallback;
        }

        return result;
    }

    public async Task<Result> ApplyIconPackAsync(string iconPackFileNameOrId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(iconPackFileNameOrId) ||
            iconPackFileNameOrId.Equals(IconPackConstants.AutoPackId, StringComparison.OrdinalIgnoreCase) ||
            iconPackFileNameOrId.Equals(IconPackConstants.LegacyAutoPackId, StringComparison.OrdinalIgnoreCase))
        {
            ResetIconPack();
            return Result.Ok();
        }

        var iconPack = await iconPackProvider.ResolveIconPackAsync(iconPackFileNameOrId, ct);
        if (iconPack == null)
        {
            ResetIconPack();
            return Result.Fail($"Icon pack '{iconPackFileNameOrId}' could not be found.");
        }

        if (!iconPack.IsValid || string.IsNullOrEmpty(iconPack.XamlPath) || !File.Exists(iconPack.XamlPath))
        {
            return Result.Fail(iconPack.ValidationError ?? "Icon pack XAML failed security validation.");
        }

        var dictResult = xamlLoader.LoadDictionaryFromFile(iconPack.XamlPath, isIconPack: true);
        if (dictResult.IsFailed)
        {
            return Result.Fail(dictResult.Errors);
        }

        slotManager.SetIconPackSlot(dictResult.Value);
        WeakReferenceMessenger.Default.Send(new IconPackChangedMessage(iconPack.FileName));
        return Result.Ok();
    }

    public void ResetIconPack()
    {
        slotManager.SetIconPackSlot(null);
        WeakReferenceMessenger.Default.Send(new IconPackChangedMessage(IconPackConstants.AutoPackId));
    }

    private async Task<Result<ThemePackage>> TryApplySpecificThemeAsync(string themeFileName, CancellationToken ct)
    {
        var theme = await themeProvider.ResolveThemeAsync(themeFileName, ct);
        if (theme == null)
            return Result.Fail<ThemePackage>($"Theme '{themeFileName}' was not found.");

        if (!theme.IsValid || string.IsNullOrEmpty(theme.XamlPath) || !File.Exists(theme.XamlPath))
            return Result.Fail<ThemePackage>(theme.ValidationError ?? "Theme XAML failed security validation.");

        string? themeDir = Path.GetDirectoryName(theme.XamlPath);
        string? themeIconsPath = !string.IsNullOrEmpty(themeDir) ? Path.Combine(themeDir, "Icons.xaml") : null;
        bool hasBundledIcons = !string.IsNullOrEmpty(themeIconsPath) && File.Exists(themeIconsPath);

        try
        {
            var loadResult = slotManager.ExecuteThemeSwap(
                () =>
                {
                    var themeDictResult = xamlLoader.LoadDictionaryFromFile(theme.XamlPath, isIconPack: false);
                    if (themeDictResult.IsFailed)
                        return Result.Fail<(ResourceDictionary ThemeDict, ResourceDictionary? IconsDict)>(themeDictResult.Errors);

                    ResourceDictionary? iconsDict = null;
                    if (hasBundledIcons)
                    {
                        var iconsResult = xamlLoader.LoadDictionaryFromFile(themeIconsPath!, isIconPack: true);
                        if (iconsResult.IsFailed)
                        {
                            Debug.WriteLine($"[ThemeService] Bundled Icons.xaml in '{theme.FileName}' rejected: {iconsResult.Errors[0].Message}");
                            return Result.Fail<(ResourceDictionary ThemeDict, ResourceDictionary? IconsDict)>(
                                $"Bundled Icons.xaml is invalid: {iconsResult.Errors[0].Message}");
                        }

                        iconsDict = iconsResult.Value;
                    }

                    return Result.Ok<(ResourceDictionary ThemeDict, ResourceDictionary? IconsDict)>((themeDictResult.Value, iconsDict));
                },
                res => res.IsSuccess
                    ? (true, res.Value.ThemeDict, res.Value.IconsDict)
                    : (false, null, null));

            if (loadResult.IsFailed)
                return Result.Fail<ThemePackage>(loadResult.Errors);

            _currentTheme = theme;
            WeakReferenceMessenger.Default.Send(new ThemeChangedMessage(theme.FileName));
            return Result.Ok(theme);
        }
        catch (Exception ex)
        {
            return Result.Fail<ThemePackage>(ex.Message);
        }
    }
}
