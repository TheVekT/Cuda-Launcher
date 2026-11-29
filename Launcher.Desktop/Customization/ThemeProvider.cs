using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using FluentResults;
using Launcher.Desktop.Customization.Abstractions;
using Launcher.Desktop.Customization.Internal;
using Launcher.Desktop.Customization.Models;
using Launcher.Desktop.Customization.Security;
using Launcher.Engine.Config.Abstractions;

namespace Launcher.Desktop.Customization;

public sealed class ThemeProvider : IThemeProvider
{
    private const string LogPrefix = nameof(ThemeProvider);
    private static readonly string[] ThemePatchTargetFiles = ["Theme.xaml", "Icons.xaml"];

    private readonly ILauncherPathsService _pathsService;
    private readonly IXamlSecurityValidator _xamlValidator;
    private readonly string _themesRoot;
    private readonly string _cacheRoot;
    private readonly string[] _defaultThemeFiles = [IconPackConstants.DefaultDarkThemeFile, "default-light.zip"];
    private readonly ConcurrentDictionary<string, XamlValidationResult> _validationCache = new(StringComparer.Ordinal);
    private volatile IReadOnlyList<ThemePackage> _cachedThemes = [];

    public ThemeProvider(ILauncherPathsService pathsService, IXamlSecurityValidator xamlValidator)
    {
        _pathsService = pathsService;
        _xamlValidator = xamlValidator;
        _themesRoot = Path.Combine(_pathsService.AssetsDirectory, "Themes");
        _cacheRoot = Path.Combine(_pathsService.CacheDirectory, "Themes");

        Directory.CreateDirectory(_themesRoot);
        Directory.CreateDirectory(_cacheRoot);
    }

    public async Task<IReadOnlyList<ThemePackage>> GetAllThemesAsync(CancellationToken ct = default)
    {
        if (!Directory.Exists(_themesRoot))
        {
            _cachedThemes = [];
            return _cachedThemes;
        }

        Directory.CreateDirectory(_cacheRoot);

        var zipFiles = Directory.GetFiles(_themesRoot, "*.zip");
        var list = new List<ThemePackage>(zipFiles.Length);
        var activeHashesById = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var zipPath in zipFiles)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var package = await ProcessThemeArchiveAsync(zipPath, ct).ConfigureAwait(false);
                if (package != null)
                {
                    list.Add(package);
                    if (!string.IsNullOrEmpty(package.XamlPath))
                    {
                        if (!activeHashesById.TryGetValue(package.Metadata.Id, out var hashes))
                        {
                            hashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                            activeHashesById[package.Metadata.Id] = hashes;
                        }
                        hashes.Add(package.ContentHash);
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Debug.WriteLine($"[{LogPrefix}] Error loading theme from '{zipPath}': {ex.Message}");
            }
        }

        foreach (var (id, hashes) in activeHashesById)
        {
            PackageArchiveStore.CleanupStaleHashDirs(_cacheRoot, id, hashes, LogPrefix);
        }

        var activeIds = new HashSet<string>(activeHashesById.Keys, StringComparer.OrdinalIgnoreCase);
        PackageArchiveStore.CleanupOrphanedCacheDirs(_cacheRoot, activeIds, LogPrefix);

        var sortedThemes = list.OrderBy(t =>
            {
                int index = Array.IndexOf(_defaultThemeFiles, t.FileName);
                return index >= 0 ? index : int.MaxValue;
            })
            .ThenBy(t => t.Metadata.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        _cachedThemes = sortedThemes;
        return sortedThemes;
    }

    public async Task<ThemePackage?> ResolveThemeAsync(string fileNameOrPath, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(fileNameOrPath))
            return null;

        string zipPath = File.Exists(fileNameOrPath)
            ? fileNameOrPath
            : Path.Combine(_themesRoot, fileNameOrPath);

        if (!File.Exists(zipPath))
            return null;

        string fileName = Path.GetFileName(zipPath);
        string currentHash = await PackageArchiveStore.ComputeFileSha256Async(zipPath, ct).ConfigureAwait(false);

        var cached = _cachedThemes.FirstOrDefault(t =>
            t.FileName.Equals(fileName, StringComparison.OrdinalIgnoreCase) &&
            t.ContentHash.Equals(currentHash, StringComparison.Ordinal) &&
            File.Exists(t.XamlPath));

        if (cached != null)
            return cached;

        return await ProcessThemeArchiveAsync(zipPath, ct).ConfigureAwait(false);
    }

    public async Task<Result> ImportThemeAsync(string themeFilePath, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(themeFilePath) || !File.Exists(themeFilePath))
            return Result.Fail("Selected file does not exist.");

        if (!Path.GetExtension(themeFilePath).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            return Result.Fail("Theme archive must be a .zip file.");

        return await Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                using var archive = ZipFile.OpenRead(themeFilePath);

                var contractResult = PackageArchiveStore.ValidateArchiveManifestContract(archive, PackageManifestConstants.TypeTheme);
                if (contractResult.IsFailed)
                    return contractResult;

                var themeEntry = PackageArchiveStore.FindRootEntry(archive, "Theme.xaml");
                if (themeEntry == null)
                    return Result.Fail("Theme.xaml was not found at the root of the archive.");

                string themeContent;
                using (var reader = new StreamReader(themeEntry.Open(), Encoding.UTF8))
                {
                    themeContent = reader.ReadToEnd();
                }

                var themeValidation = _xamlValidator.Validate(themeContent);
                if (!themeValidation.IsValid)
                    return Result.Fail(themeValidation.Error ?? "Theme.xaml failed security validation.");

                var iconsEntry = PackageArchiveStore.FindRootEntry(archive, "Icons.xaml");
                if (iconsEntry != null)
                {
                    using var iconsReader = new StreamReader(iconsEntry.Open(), Encoding.UTF8);
                    var iconsValidation = _xamlValidator.ValidateIconPack(iconsReader.ReadToEnd());
                    if (!iconsValidation.IsValid)
                        return Result.Fail(iconsValidation.Error ?? "Bundled Icons.xaml failed security validation.");
                }

                Directory.CreateDirectory(_themesRoot);
                var destPath = Path.Combine(_themesRoot, Path.GetFileName(themeFilePath));
                File.Copy(themeFilePath, destPath, overwrite: true);

                return Result.Ok();
            }
            catch (InvalidDataException)
            {
                return Result.Fail("File is not a valid ZIP archive.");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return Result.Fail(ex.Message);
            }
        }, ct).ConfigureAwait(false);
    }

    private async Task<ThemePackage?> ProcessThemeArchiveAsync(string zipPath, CancellationToken ct)
    {
        string fallbackName = Path.GetFileNameWithoutExtension(zipPath);
        string fileName = Path.GetFileName(zipPath);
        string themeHash = await PackageArchiveStore.ComputeFileSha256Async(zipPath, ct).ConfigureAwait(false);

        var manifestResult = await PackageArchiveStore.ReadManifestFromZipAsync(
            zipPath,
            PackageManifestConstants.TypeTheme,
            LogPrefix,
            ct).ConfigureAwait(false);

        if (manifestResult.IsFailed)
        {
            return new ThemePackage(
                CreateInvalidMetadata(fallbackName),
                fileName,
                string.Empty,
                null,
                themeHash,
                XamlValidationResult.Fail(manifestResult.Errors[0].Message),
                ThemePreviewData.Empty);
        }

        var metadata = manifestResult.Value;
        string themeCacheDir = Path.Combine(_cacheRoot, metadata.Id, themeHash);
        string themeXamlPath = Path.Combine(themeCacheDir, "Theme.xaml");

        if (!Directory.Exists(themeCacheDir) || !File.Exists(themeXamlPath))
        {
            try
            {
                await PackageArchiveStore.ExtractZipSafelyAsync(zipPath, themeCacheDir, LogPrefix, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Debug.WriteLine($"[{LogPrefix}] Failed to extract theme '{zipPath}': {ex.Message}");
                return null;
            }

            if (!File.Exists(themeXamlPath))
            {
                Debug.WriteLine($"[{LogPrefix}] Theme.xaml not found at archive root '{zipPath}'.");
                return new ThemePackage(
                    metadata,
                    fileName,
                    string.Empty,
                    null,
                    themeHash,
                    XamlValidationResult.Fail("Theme.xaml was not found at the root of the archive."),
                    ThemePreviewData.Empty);
            }
        }

        await XamlAssetPathRewriter.EnsurePackagePatchedAsync(
            themeCacheDir,
            ThemePatchTargetFiles,
            LogPrefix,
            ct).ConfigureAwait(false);

        string? bannerPath = FindBannerPath(themeCacheDir);
        var (validation, preview) = await ValidateAndExtractPreviewAsync(themeXamlPath, ct).ConfigureAwait(false);

        return new ThemePackage(metadata, fileName, themeXamlPath, bannerPath, themeHash, validation, preview);
    }

    private static PackageMetadata CreateInvalidMetadata(string cacheKey) =>
        new(
            SchemaVersion: PackageManifestConstants.CurrentSchemaVersion,
            Id: cacheKey,
            Type: PackageManifestConstants.TypeTheme,
            Name: cacheKey,
            Version: PackageManifestConstants.DefaultVersion,
            Author: "Unknown",
            Description: string.Empty,
            MinLauncherVersion: null,
            ThemeApi: null,
            License: null);

    private async Task<(XamlValidationResult Validation, ThemePreviewData Preview)> ValidateAndExtractPreviewAsync(
        string themeXamlPath,
        CancellationToken ct)
    {
        try
        {
            string xamlContent = await File.ReadAllTextAsync(themeXamlPath, Encoding.UTF8, ct).ConfigureAwait(false);
            string contentHash = PackageArchiveStore.ComputeStringSha256(xamlContent);

            var validationResult = _validationCache.GetOrAdd(contentHash, _ => _xamlValidator.Validate(xamlContent));
            if (!validationResult.IsValid)
            {
                Debug.WriteLine($"[{LogPrefix}] Theme XAML rejected '{themeXamlPath}': {validationResult.Error}");
                return (validationResult, ThemePreviewData.Empty);
            }

            var preview = ExtractPreviewMetadata(xamlContent);
            return (validationResult, preview);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return (XamlValidationResult.Fail(ex.Message), ThemePreviewData.Empty);
        }
    }

    private static string? FindBannerPath(string themeCacheDir)
    {
        var possibleDirs = new[] { themeCacheDir, Path.Combine(themeCacheDir, "Banner") };

        foreach (var dir in possibleDirs)
        {
            if (!Directory.Exists(dir)) continue;

            var file = Directory.GetFiles(dir)
                .FirstOrDefault(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                                     f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                                     f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase));

            if (file != null)
                return file;
        }

        return null;
    }

    private static ThemePreviewData ExtractPreviewMetadata(string xamlContent)
    {
        var colors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? font = null;

        var settings = XamlSecurityValidator.CreateSecureXmlReaderSettings();
        using var stringReader = new StringReader(xamlContent);
        using var reader = XmlReader.Create(stringReader, settings);
        var doc = XDocument.Load(reader);
        if (doc.Root == null)
            return ThemePreviewData.Empty;

        XNamespace xNs = "http://schemas.microsoft.com/winfx/2006/xaml";
        foreach (var el in doc.Root.Elements())
        {
            string? key = el.Attribute(xNs + "Key")?.Value;
            if (string.IsNullOrEmpty(key)) continue;

            if (el.Name.LocalName == "Color")
            {
                string val = el.Value.Trim();
                if (!string.IsNullOrEmpty(val))
                    colors[key] = val;
            }
            else if (el.Name.LocalName == "FontFamily" && key == "GlobalFont")
            {
                string val = el.Value.Trim();
                if (!string.IsNullOrEmpty(val))
                    font = val;
            }
        }

        return new ThemePreviewData(font, colors);
    }
}
