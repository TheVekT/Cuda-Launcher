using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Launcher.Core.Config.Abstractions;
using Launcher.Infrastructure.Customization.Abstractions;
using Launcher.Infrastructure.Customization.Models;

namespace Launcher.Infrastructure.Customization;

public class ThemeProvider : IThemeProvider
{
    private readonly ILauncherPathsService _pathsService;
    private readonly string _themesRoot;
    private readonly string _cacheRoot;
    private readonly string[] _defaultThemeFiles = ["default-dark.zip", "default-light.zip"];
    private List<ThemeModel> _cachedThemes = [];

    public ThemeProvider(ILauncherPathsService pathsService)
    {
        _pathsService = pathsService;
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

    public Task ImportThemeAsync(string themeFilePath)
    {
        if (string.IsNullOrEmpty(themeFilePath) || !File.Exists(themeFilePath))
        {
            return Task.CompletedTask;
        }

        var destPath = Path.Combine(_themesRoot, Path.GetFileName(themeFilePath));
        File.Copy(themeFilePath, destPath, overwrite: true);

        return Task.CompletedTask;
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

        return new ThemeModel
        {
            ZipPath = Path.GetFileName(zipPath),
            XamlPath = themeXamlPath,
            Name = name,
            Author = author,
            Description = description,
            Version = version,
            BannerPath = bannerPath
        };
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
