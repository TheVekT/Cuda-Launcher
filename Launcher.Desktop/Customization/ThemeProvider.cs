using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using FluentResults;
using Launcher.Desktop.Customization.Abstractions;
using Launcher.Desktop.Customization.Internal;
using Launcher.Desktop.Customization.Models;
using Launcher.Desktop.Customization.Security;
using Launcher.Engine.Config.Abstractions;

namespace Launcher.Desktop.Customization;

public sealed partial class ThemeProvider : IThemeProvider
{
    private const string LogPrefix = nameof(ThemeProvider);

    private readonly ILauncherPathsService _pathsService;
    private readonly IXamlSecurityValidator _xamlValidator;
    private readonly string _themesRoot;
    private readonly string _cacheRoot;
    private readonly string[] _defaultThemeFiles = [IconPackConstants.DefaultDarkThemeFile, "default-light.zip"];
    private readonly ConcurrentDictionary<string, XamlValidationResult> _validationCache = new(StringComparer.Ordinal);
    private volatile IReadOnlyList<ThemePackage> _cachedThemes = [];

    [GeneratedRegex(@"(^|[\s,'""])(?:\.[\\/]|[\\/])?Fonts[\\/]", RegexOptions.IgnoreCase)]
    private static partial Regex FontsRelativeRegex();

    [GeneratedRegex(@"(^|[\s,'""])(?:\.[\\/]|[\\/])?Images[\\/]", RegexOptions.IgnoreCase)]
    private static partial Regex ImagesRelativeRegex();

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
        var activeThemeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var zipPath in zipFiles)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var package = await ProcessThemeArchiveAsync(zipPath, ct).ConfigureAwait(false);
                if (package != null)
                {
                    list.Add(package);
                    activeThemeIds.Add(package.Metadata.Id);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Debug.WriteLine($"[{LogPrefix}] Error loading theme from '{zipPath}': {ex.Message}");
            }
        }

        PackageArchiveStore.CleanupOrphanedCacheDirs(_cacheRoot, activeThemeIds, LogPrefix);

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
        string themeId = Path.GetFileNameWithoutExtension(zipPath);
        string fileName = Path.GetFileName(zipPath);
        string themeHash = await PackageArchiveStore.ComputeFileSha256Async(zipPath, ct).ConfigureAwait(false);
        string themeCacheDir = Path.Combine(_cacheRoot, themeId, themeHash);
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
                    new PackageMetadata(themeId, themeId, "Unknown", string.Empty, "1.0.0"),
                    fileName,
                    string.Empty,
                    null,
                    themeHash,
                    XamlValidationResult.Fail("Theme.xaml was not found at the root of the archive."),
                    ThemePreviewData.Empty);
            }

            try
            {
                string rawXaml = await File.ReadAllTextAsync(themeXamlPath, Encoding.UTF8, ct).ConfigureAwait(false);
                string baseUri = new Uri(themeCacheDir + Path.DirectorySeparatorChar).AbsoluteUri;
                string rewritten = RewriteRelativeAssetPaths(rawXaml, baseUri);
                await File.WriteAllTextAsync(themeXamlPath, rewritten, Encoding.UTF8, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Debug.WriteLine($"[{LogPrefix}] Failed to rewrite relative asset paths in Theme.xaml: {ex.Message}");
            }
        }

        PackageArchiveStore.CleanupStaleHashDirs(_cacheRoot, themeId, themeHash, LogPrefix);

        var metadata = await PackageArchiveStore.ReadManifestAsync(themeCacheDir, themeId, LogPrefix, ct).ConfigureAwait(false);
        string? bannerPath = FindBannerPath(themeCacheDir);
        var (validation, preview) = await ValidateAndExtractPreviewAsync(themeXamlPath, ct).ConfigureAwait(false);

        return new ThemePackage(metadata, fileName, themeXamlPath, bannerPath, themeHash, validation, preview);
    }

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

    private static string RewriteRelativeAssetPaths(string xamlContent, string baseUri)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };

        using var sr = new StringReader(xamlContent);
        using var xr = XmlReader.Create(sr, settings);
        var doc = XDocument.Load(xr, LoadOptions.PreserveWhitespace);

        foreach (var element in doc.Descendants())
        {
            foreach (var attr in element.Attributes())
            {
                if (attr.IsNamespaceDeclaration) continue;
                string updated = RewriteRelativeValue(attr.Value, baseUri);
                if (!string.Equals(updated, attr.Value, StringComparison.Ordinal))
                    attr.Value = updated;
            }

            foreach (var textNode in element.Nodes().OfType<XText>())
            {
                string updated = RewriteRelativeValue(textNode.Value, baseUri);
                if (!string.Equals(updated, textNode.Value, StringComparison.Ordinal))
                    textNode.Value = updated;
            }
        }

        return doc.ToString(SaveOptions.DisableFormatting);
    }

    private static string RewriteRelativeValue(string value, string baseUri)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Contains("://", StringComparison.Ordinal))
            return value;

        string result = FontsRelativeRegex().Replace(value, $"$1{baseUri}Fonts/");
        result = ImagesRelativeRegex().Replace(result, $"$1{baseUri}Images/");
        return result;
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
