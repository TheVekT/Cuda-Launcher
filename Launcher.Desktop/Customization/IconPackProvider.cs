using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using Launcher.Desktop.Customization.Abstractions;
using Launcher.Desktop.Customization.Models;
using Launcher.Desktop.Customization.Security;
using Launcher.Engine.Config.Abstractions;

namespace Launcher.Desktop.Customization;

public class IconPackProvider : IIconPackProvider
{
    private static readonly string[] PreviewIconKeys =
    [
        "Icon.Play",
        "Icon.Settings",
        "Icon.Skin",
        "Icon.Folder",
        "Icon.Search",
        "Icon.Add"
    ];

    private readonly IXamlSecurityValidator _xamlValidator;
    private readonly string _iconPacksRoot;
    private readonly string _cacheRoot;
    private readonly ConcurrentDictionary<string, XamlValidationResult> _validationCache = new(StringComparer.Ordinal);
    private List<IconPackModel> _cachedPacks = [];

    public IconPackProvider(ILauncherPathsService pathsService, IXamlSecurityValidator xamlValidator)
    {
        _xamlValidator = xamlValidator;
        _iconPacksRoot = Path.Combine(pathsService.AssetsDirectory, "IconPacks");
        _cacheRoot = Path.Combine(pathsService.CacheDirectory, "IconPacks");

        Directory.CreateDirectory(_iconPacksRoot);
        Directory.CreateDirectory(_cacheRoot);
    }

    public Task<List<IconPackModel>> GetAllIconPacksAsync()
    {
        var list = new List<IconPackModel>();
        if (!Directory.Exists(_iconPacksRoot))
        {
            _cachedPacks = list;
            return Task.FromResult(list);
        }

        Directory.CreateDirectory(_cacheRoot);

        var files = Directory.GetFiles(_iconPacksRoot, "*.zip")
            .Concat(Directory.GetFiles(_iconPacksRoot, "*.xaml"))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase);

        var activeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var filePath in files)
        {
            try
            {
                var model = ProcessIconPackFile(filePath);
                if (model != null)
                {
                    list.Add(model);
                    activeIds.Add(model.Id);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[IconPackProvider] Error loading icon pack '{filePath}': {ex.Message}");
            }
        }

        CleanupOrphanedCaches(activeIds);

        var sorted = list.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
        _cachedPacks = sorted;
        return Task.FromResult(sorted);
    }

    public Task<ImportResult> ImportIconPackAsync(string sourceArchiveOrXamlPath)
    {
        if (string.IsNullOrEmpty(sourceArchiveOrXamlPath) || !File.Exists(sourceArchiveOrXamlPath))
            return Task.FromResult(ImportResult.Fail("Selected file does not exist."));

        string ext = Path.GetExtension(sourceArchiveOrXamlPath);

        try
        {
            if (ext.Equals(".zip", StringComparison.OrdinalIgnoreCase))
            {
                using var archive = ZipFile.OpenRead(sourceArchiveOrXamlPath);

                bool hasThemeXaml = archive.Entries.Any(e =>
                    e.FullName.Replace('\\', '/').Equals("theme.xaml", StringComparison.OrdinalIgnoreCase) ||
                    e.FullName.Replace('\\', '/').EndsWith("/theme.xaml", StringComparison.OrdinalIgnoreCase));

                if (hasThemeXaml)
                    return Task.FromResult(ImportResult.Fail("Archive is a launcher theme (contains Theme.xaml), not an icon pack."));

                var iconsEntry = archive.Entries.FirstOrDefault(e =>
                    e.FullName.Replace('\\', '/').Equals("icons.xaml", StringComparison.OrdinalIgnoreCase) ||
                    e.FullName.Replace('\\', '/').EndsWith("/icons.xaml", StringComparison.OrdinalIgnoreCase));

                if (iconsEntry == null)
                    return Task.FromResult(ImportResult.Fail("Icons.xaml was not found in the archive."));

                string iconsContent;
                using (var reader = new StreamReader(iconsEntry.Open(), Encoding.UTF8))
                {
                    iconsContent = reader.ReadToEnd();
                }

                var validation = _xamlValidator.ValidateIconPack(iconsContent);
                if (!validation.IsValid)
                    return Task.FromResult(ImportResult.Fail(validation.Error ?? "Icons.xaml failed security validation."));
            }
            else if (ext.Equals(".xaml", StringComparison.OrdinalIgnoreCase))
            {
                string xamlContent = File.ReadAllText(sourceArchiveOrXamlPath, Encoding.UTF8);
                var validation = _xamlValidator.ValidateIconPack(xamlContent);
                if (!validation.IsValid)
                    return Task.FromResult(ImportResult.Fail(validation.Error ?? "XAML failed icon pack validation."));

                var previews = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                ExtractPreviewGeometries(xamlContent, previews);
                if (previews.Count == 0)
                    return Task.FromResult(ImportResult.Fail("XAML file does not contain any 'Icon.*' geometries."));
            }
            else
            {
                return Task.FromResult(ImportResult.Fail("Icon pack must be a .zip archive or .xaml file."));
            }

            Directory.CreateDirectory(_iconPacksRoot);
            var destPath = Path.Combine(_iconPacksRoot, Path.GetFileName(sourceArchiveOrXamlPath));
            File.Copy(sourceArchiveOrXamlPath, destPath, overwrite: true);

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

    public async Task<IconPackModel?> ResolveIconPackAsync(string fileNameOrId)
    {
        if (string.IsNullOrWhiteSpace(fileNameOrId) ||
            fileNameOrId.Equals("auto", StringComparison.OrdinalIgnoreCase) ||
            fileNameOrId.Equals("theme-default", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var cached = _cachedPacks.FirstOrDefault(p =>
            p.FilePath.Equals(fileNameOrId, StringComparison.OrdinalIgnoreCase) ||
            p.Id.Equals(fileNameOrId, StringComparison.OrdinalIgnoreCase));

        if (cached != null)
            return cached;

        var all = await GetAllIconPacksAsync();
        return all.FirstOrDefault(p =>
            p.FilePath.Equals(fileNameOrId, StringComparison.OrdinalIgnoreCase) ||
            p.Id.Equals(fileNameOrId, StringComparison.OrdinalIgnoreCase));
    }

    private IconPackModel? ProcessIconPackFile(string filePath)
    {
        string fileName = Path.GetFileName(filePath);
        string packId = Path.GetFileNameWithoutExtension(filePath);
        string ext = Path.GetExtension(filePath);

        string name = packId;
        string author = "Unknown";
        string description = string.Empty;
        string version = "1.0.0";
        string iconsXamlPath;

        if (ext.Equals(".zip", StringComparison.OrdinalIgnoreCase))
        {
            string fileHash = ComputeFileSha256(filePath);
            string cacheDir = Path.Combine(_cacheRoot, packId, fileHash);
            iconsXamlPath = Path.Combine(cacheDir, "Icons.xaml");

            if (!Directory.Exists(cacheDir) || !File.Exists(iconsXamlPath))
            {
                ExtractZipArchiveSafely(filePath, cacheDir);
            }

            CleanupStaleCaches(packId, fileHash);

            if (!File.Exists(iconsXamlPath))
            {
                return new IconPackModel
                {
                    Id = packId,
                    Name = name,
                    Author = author,
                    FilePath = fileName,
                    ExtractedPath = string.Empty,
                    IsValid = false,
                    ValidationError = "Icons.xaml not found in icon pack archive."
                };
            }

            var manifestPath = Path.Combine(cacheDir, "manifest.json");
            if (File.Exists(manifestPath))
            {
                try
                {
                    var json = File.ReadAllText(manifestPath, Encoding.UTF8);
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var manifest = JsonSerializer.Deserialize<IconPackModel>(json, options);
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
                    Debug.WriteLine($"[IconPackProvider] Error reading manifest for '{packId}': {ex.Message}");
                }
            }
        }
        else if (ext.Equals(".xaml", StringComparison.OrdinalIgnoreCase))
        {
            iconsXamlPath = filePath;
        }
        else
        {
            return null;
        }

        var (isValid, validationError, previewIcons) = ValidateAndExtractPreview(iconsXamlPath);

        return new IconPackModel
        {
            Id = packId,
            Name = name,
            Author = author,
            Description = description,
            Version = version,
            FilePath = fileName,
            ExtractedPath = iconsXamlPath,
            IsValid = isValid,
            ValidationError = validationError,
            PreviewIcons = previewIcons
        };
    }

    private (bool IsValid, string? Error, Dictionary<string, string> PreviewIcons) ValidateAndExtractPreview(string iconsXamlPath)
    {
        var previews = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            string xamlContent = File.ReadAllText(iconsXamlPath, Encoding.UTF8);
            string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(xamlContent))).ToLowerInvariant();

            if (!_validationCache.TryGetValue(hash, out var result) || !result.IsValid)
            {
                result = _xamlValidator.ValidateIconPack(xamlContent);
                _validationCache[hash] = result;
            }

            if (!result.IsValid)
                return (false, result.Error, previews);

            ExtractPreviewGeometries(xamlContent, previews);
            return (true, null, previews);
        }
        catch (Exception ex)
        {
            return (false, ex.Message, previews);
        }
    }

    public static void ExtractPreviewGeometries(string xamlContent, Dictionary<string, string> previews)
    {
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
        var allGeometries = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var el in doc.Root.Elements())
        {
            string? key = el.Attribute(xNs + "Key")?.Value;
            if (string.IsNullOrEmpty(key) || !key.StartsWith("Icon.", StringComparison.OrdinalIgnoreCase))
                continue;

            string? pathData = null;
            if (el.Name.LocalName == "Geometry")
            {
                pathData = el.Value.Trim();
            }
            else if (el.Name.LocalName == "GeometryGroup")
            {
                var segments = el.Elements()
                    .Where(c => c.Name.LocalName == "Geometry")
                    .Select(c => c.Value.Trim())
                    .Where(s => !string.IsNullOrEmpty(s));
                pathData = string.Join(" ", segments);
            }
            else if (el.Name.LocalName == "PathGeometry")
            {
                pathData = el.Attribute("Figures")?.Value?.Trim();
            }

            if (!string.IsNullOrWhiteSpace(pathData))
                allGeometries[key] = pathData;
        }

        foreach (var key in PreviewIconKeys)
        {
            if (allGeometries.TryGetValue(key, out var data))
                previews[key] = data;
        }

        if (previews.Count < 6)
        {
            foreach (var kvp in allGeometries)
            {
                if (previews.Count >= 6) break;
                previews.TryAdd(kvp.Key, kvp.Value);
            }
        }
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

            if (!destinationPath.StartsWith(targetWithSeparator, StringComparison.OrdinalIgnoreCase))
            {
                Debug.WriteLine($"[IconPackProvider] Security alert: Skipping Zip Slip entry: '{entry.FullName}'");
                continue;
            }

            if (string.IsNullOrEmpty(entry.Name) || entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\'))
            {
                Directory.CreateDirectory(destinationPath);
                continue;
            }

            string? parentDir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(parentDir) && !Directory.Exists(parentDir))
                Directory.CreateDirectory(parentDir);

            entry.ExtractToFile(destinationPath, overwrite: true);
        }
    }

    private static string ComputeFileSha256(string filePath)
    {
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var sha256 = SHA256.Create();
        return Convert.ToHexString(sha256.ComputeHash(stream)).ToLowerInvariant();
    }

    private void CleanupStaleCaches(string packId, string currentHash)
    {
        try
        {
            var packFolder = Path.Combine(_cacheRoot, packId);
            if (!Directory.Exists(packFolder)) return;

            foreach (var subDir in Directory.GetDirectories(packFolder))
            {
                if (!string.Equals(Path.GetFileName(subDir), currentHash, StringComparison.OrdinalIgnoreCase))
                {
                    try { Directory.Delete(subDir, recursive: true); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
            }
        }
        catch { }
    }

    private void CleanupOrphanedCaches(HashSet<string> activeIds)
    {
        try
        {
            if (!Directory.Exists(_cacheRoot)) return;

            foreach (var dir in Directory.GetDirectories(_cacheRoot))
            {
                if (!activeIds.Contains(Path.GetFileName(dir)))
                {
                    try { Directory.Delete(dir, recursive: true); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
            }
        }
        catch { }
    }
}
