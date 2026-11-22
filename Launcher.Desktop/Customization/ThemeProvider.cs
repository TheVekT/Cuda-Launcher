using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Launcher.Desktop.Customization.Abstractions;
using Launcher.Desktop.Customization.Models;
using Launcher.Desktop.Customization.Security;
using Launcher.Engine.Config.Abstractions;

namespace Launcher.Desktop.Customization;

public class ThemeProvider : IThemeProvider
{
    private readonly ILauncherPathsService _pathsService;
    private readonly IXamlSecurityValidator _xamlValidator;
    private readonly string _themesRoot;
    private readonly string _cacheRoot;
    private readonly string[] _defaultThemeFiles = ["default-dark.zip", "default-light.zip"];
    private readonly ConcurrentDictionary<string, XamlValidationResult> _validationCache = new(StringComparer.Ordinal);
    private List<ThemeModel> _cachedThemes = [];

    public ThemeProvider(ILauncherPathsService pathsService, IXamlSecurityValidator xamlValidator)
    {
        _pathsService = pathsService;
        _xamlValidator = xamlValidator;
        _themesRoot = Path.Combine(_pathsService.AssetsDirectory, "Themes");
        _cacheRoot = Path.Combine(_pathsService.CacheDirectory, "Themes");

        Directory.CreateDirectory(_themesRoot);
        Directory.CreateDirectory(_cacheRoot);
    }

    public List<ThemeModel> GetAllThemes()
    {
        var list = new List<ThemeModel>();
        if (!Directory.Exists(_themesRoot))
        {
            return list;
        }

        Directory.CreateDirectory(_cacheRoot);

        var zipFiles = Directory.GetFiles(_themesRoot, "*.zip");
        var activeThemeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var zipPath in zipFiles)
        {
            try
            {
                var model = ExtractAndProcessTheme(zipPath);
                if (model != null)
                {
                    list.Add(model);
                    activeThemeIds.Add(Path.GetFileNameWithoutExtension(zipPath));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ThemeProvider] Error loading theme from '{zipPath}': {ex.Message}");
            }
        }

        // Granular cleanup of orphaned caches for deleted themes (non-blocking for in-use files)
        CleanupOrphanedThemeCaches(activeThemeIds);

        var sortedThemes = list.OrderBy(t =>
            {
                var fName = Path.GetFileName(t.ZipPath);
                int index = Array.IndexOf(_defaultThemeFiles, fName);
                return index >= 0 ? index : int.MaxValue;
            })
            .ThenBy(t => t.Name)
            .ToList();

        _cachedThemes = sortedThemes;
        return sortedThemes;
    }

    public ThemeModel? GetThemeByFileName(string fileName)
    {
        return _cachedThemes.FirstOrDefault(t => t.ZipPath.Equals(fileName, StringComparison.OrdinalIgnoreCase));
    }

    public Task<ImportResult> ImportThemeAsync(string themeFilePath)
    {
        if (string.IsNullOrEmpty(themeFilePath) || !File.Exists(themeFilePath))
            return Task.FromResult(ImportResult.Fail("Selected file does not exist."));

        if (!Path.GetExtension(themeFilePath).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(ImportResult.Fail("Theme archive must be a .zip file."));

        try
        {
            using var archive = ZipFile.OpenRead(themeFilePath);

            var themeEntry = archive.Entries.FirstOrDefault(e =>
                e.FullName.Replace('\\', '/').Equals("theme.xaml", StringComparison.OrdinalIgnoreCase) ||
                e.FullName.Replace('\\', '/').EndsWith("/theme.xaml", StringComparison.OrdinalIgnoreCase));

            if (themeEntry == null)
                return Task.FromResult(ImportResult.Fail("Theme.xaml was not found in the archive."));

            string themeContent;
            using (var reader = new StreamReader(themeEntry.Open(), Encoding.UTF8))
            {
                themeContent = reader.ReadToEnd();
            }

            var themeValidation = _xamlValidator.Validate(themeContent);
            if (!themeValidation.IsValid)
                return Task.FromResult(ImportResult.Fail(themeValidation.Error ?? "Theme.xaml failed security validation."));

            var iconsEntry = archive.Entries.FirstOrDefault(e =>
                e.FullName.Replace('\\', '/').Equals("icons.xaml", StringComparison.OrdinalIgnoreCase) ||
                e.FullName.Replace('\\', '/').EndsWith("/icons.xaml", StringComparison.OrdinalIgnoreCase));

            if (iconsEntry != null)
            {
                using var iconsReader = new StreamReader(iconsEntry.Open(), Encoding.UTF8);
                var iconsValidation = _xamlValidator.ValidateIconPack(iconsReader.ReadToEnd());
                if (!iconsValidation.IsValid)
                    return Task.FromResult(ImportResult.Fail(iconsValidation.Error ?? "Bundled Icons.xaml failed security validation."));
            }

            Directory.CreateDirectory(_themesRoot);
            var destPath = Path.Combine(_themesRoot, Path.GetFileName(themeFilePath));
            File.Copy(themeFilePath, destPath, overwrite: true);

            return Task.FromResult(ImportResult.Success);
        }
        catch (InvalidDataException)
        {
            return Task.FromResult(ImportResult.Fail("File is not a valid ZIP archive."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(ImportResult.Fail(ex.Message));
        }
    }

    public ThemeModel? ExtractAndProcessTheme(string themeFileNameOrZipPath)
    {
        string zipPath = File.Exists(themeFileNameOrZipPath)
            ? themeFileNameOrZipPath
            : Path.Combine(_themesRoot, themeFileNameOrZipPath);

        if (!File.Exists(zipPath))
        {
            return null;
        }

        string themeId = Path.GetFileNameWithoutExtension(zipPath);
        string themeHash = ComputeFileSha256(zipPath);
        string themeCacheDir = Path.Combine(_cacheRoot, themeId, themeHash);
        string themeXamlPath = Path.Combine(themeCacheDir, "Theme.xaml");

        // If the cache for this exact version/hash is already unpacked and valid, skip re-extracting
        if (!Directory.Exists(themeCacheDir) || !File.Exists(themeXamlPath))
        {
            try
            {
                ExtractZipArchiveSafely(zipPath, themeCacheDir);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ThemeProvider] Failed to safely extract theme '{zipPath}': {ex.Message}");
                return null;
            }

            if (!File.Exists(themeXamlPath))
            {
                Debug.WriteLine($"[ThemeProvider] Theme.xaml not found in extracted archive '{zipPath}'.");
                return null;
            }

            try
            {
                string xamlContent = File.ReadAllText(themeXamlPath);
                var baseUri = new Uri(themeCacheDir + Path.DirectorySeparatorChar).AbsoluteUri;

                xamlContent = Regex.Replace(xamlContent, @"([\""']?)[\\/]?Fonts[\\/]", $"$1{baseUri}Fonts/", RegexOptions.IgnoreCase);
                xamlContent = Regex.Replace(xamlContent, @"([\""']?)[\\/]?Images[\\/]", $"$1{baseUri}Images/", RegexOptions.IgnoreCase);

                File.WriteAllText(themeXamlPath, xamlContent);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ThemeProvider] Failed to rewrite relative resource paths in Theme.xaml: {ex.Message}");
                return null;
            }
        }

        // Clean up older cache versions of this specific theme (safe against locked in-memory files)
        CleanupStaleThemeCaches(themeId, themeHash);

        var manifestPath = Path.Combine(themeCacheDir, "manifest.json");
        string name = themeId;
        string author = "Unknown";
        string description = string.Empty;
        string version = "1.0.0";

        if (File.Exists(manifestPath))
        {
            try
            {
                var json = File.ReadAllText(manifestPath, Encoding.UTF8);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var manifest = JsonSerializer.Deserialize<ThemeModel>(json, options);

                if (manifest != null)
                {
                    if (!string.IsNullOrWhiteSpace(manifest.Name)) name = manifest.Name;
                    if (!string.IsNullOrWhiteSpace(manifest.Author)) author = manifest.Author;
                    if (!string.IsNullOrWhiteSpace(manifest.Description)) description = manifest.Description;
                    if (!string.IsNullOrWhiteSpace(manifest.Version)) version = manifest.Version;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ThemeProvider] Error deserializing manifest for theme '{themeId}': {ex.Message}");
            }
        }

        string? bannerPath = null;
        var possibleDirs = new[] { themeCacheDir, Path.Combine(themeCacheDir, "Banner") };

        foreach (var dir in possibleDirs)
        {
            if (Directory.Exists(dir))
            {
                var file = Directory.GetFiles(dir)
                    .FirstOrDefault(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                                         f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                                         f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase));

                if (file != null)
                {
                    bannerPath = file;
                    break;
                }
            }
        }

        // Validate Theme.xaml with SHA-256 content caching
        var (isValid, validationError, previewFont, previewColors) = ValidateAndExtractPreview(themeXamlPath);

        return new ThemeModel
        {
            ZipPath = Path.GetFileName(zipPath),
            XamlPath = themeXamlPath,
            Name = name,
            Author = author,
            Description = description,
            Version = version,
            BannerPath = bannerPath,
            IsValid = isValid,
            ValidationError = validationError,
            PreviewFont = previewFont,
            PreviewColors = previewColors
        };
    }

    private (bool IsValid, string? ValidationError, string? PreviewFont, Dictionary<string, string> PreviewColors)
        ValidateAndExtractPreview(string themeXamlPath)
    {
        var colors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? font = null;

        try
        {
            string xamlContent = File.ReadAllText(themeXamlPath, Encoding.UTF8);
            string contentHash = ComputeStringSha256(xamlContent);

            if (!_validationCache.TryGetValue(contentHash, out var validationResult) || !validationResult.IsValid)
            {
                validationResult = _xamlValidator.Validate(xamlContent);
                _validationCache[contentHash] = validationResult;
            }

            if (!validationResult.IsValid)
            {
                Debug.WriteLine($"[ThemeProvider] Theme XAML rejected '{themeXamlPath}': {validationResult.Error}");
                return (false, validationResult.Error, null, colors);
            }

            ExtractPreviewMetadata(xamlContent, out font, colors);
            return (true, null, font, colors);
        }
        catch (Exception ex)
        {
            return (false, ex.Message, null, colors);
        }
    }

    private static void ExtractPreviewMetadata(string xamlContent, out string? font, Dictionary<string, string> colors)
    {
        font = null;

        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreWhitespace = true
        };

        using var stringReader = new StringReader(xamlContent);
        using var reader = XmlReader.Create(stringReader, settings);
        var doc = XDocument.Load(reader);
        if (doc.Root == null) return;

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
    }

    private static string ComputeStringSha256(string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var hashBytes = SHA256.HashData(bytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    private static void ExtractZipArchiveSafely(string zipPath, string targetDir)
    {
        string fullTargetDir = Path.GetFullPath(targetDir);
        string targetWithSeparator = fullTargetDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                                     + Path.DirectorySeparatorChar;

        Directory.CreateDirectory(fullTargetDir);

        using var archive = ZipFile.OpenRead(zipPath);
        foreach (var entry in archive.Entries)
        {
            string destinationPath = Path.GetFullPath(Path.Combine(fullTargetDir, entry.FullName));

            // Zip Slip protection: ensure entry destination resides strictly within targetWithSeparator
            if (!destinationPath.StartsWith(targetWithSeparator, StringComparison.OrdinalIgnoreCase))
            {
                Debug.WriteLine($"[ThemeProvider] Security alert: Skipping Zip Slip entry: '{entry.FullName}'");
                continue;
            }

            // Check if entry represents a directory
            if (string.IsNullOrEmpty(entry.Name) || entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\'))
            {
                Directory.CreateDirectory(destinationPath);
                continue;
            }

            string? parentDir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(parentDir) && !Directory.Exists(parentDir))
            {
                Directory.CreateDirectory(parentDir);
            }

            entry.ExtractToFile(destinationPath, overwrite: true);
        }
    }

    private static string ComputeFileSha256(string filePath)
    {
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(stream);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    private void CleanupStaleThemeCaches(string themeId, string currentHash)
    {
        try
        {
            var themeFolder = Path.Combine(_cacheRoot, themeId);
            if (!Directory.Exists(themeFolder))
            {
                return;
            }

            foreach (var subDir in Directory.GetDirectories(themeFolder))
            {
                var subDirName = Path.GetFileName(subDir);
                if (!string.Equals(subDirName, currentHash, StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        Directory.Delete(subDir, recursive: true);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        Debug.WriteLine($"[ThemeProvider] Could not delete locked stale cache '{subDir}': {ex.Message}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ThemeProvider] Stale cache cleanup failed for '{themeId}': {ex.Message}");
        }
    }

    private void CleanupOrphanedThemeCaches(HashSet<string> activeThemeIds)
    {
        try
        {
            if (!Directory.Exists(_cacheRoot))
            {
                return;
            }

            foreach (var dir in Directory.GetDirectories(_cacheRoot))
            {
                var id = Path.GetFileName(dir);
                if (!activeThemeIds.Contains(id))
                {
                    try
                    {
                        Directory.Delete(dir, recursive: true);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        Debug.WriteLine($"[ThemeProvider] Could not delete locked orphaned cache '{dir}': {ex.Message}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ThemeProvider] Orphaned cache cleanup failed: {ex.Message}");
        }
    }
}
