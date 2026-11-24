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

public sealed class IconPackProvider : IIconPackProvider
{
    private const string LogPrefix = nameof(IconPackProvider);
    private static readonly string[] IconPackPatchTargetFiles = ["Icons.xaml"];

    private readonly IXamlSecurityValidator _xamlValidator;
    private readonly string _iconPacksRoot;
    private readonly string _cacheRoot;
    private readonly ConcurrentDictionary<string, XamlValidationResult> _validationCache = new(StringComparer.Ordinal);
    private volatile IReadOnlyList<IconPackPackage> _cachedPacks = [];

    public IconPackProvider(ILauncherPathsService pathsService, IXamlSecurityValidator xamlValidator)
    {
        _xamlValidator = xamlValidator;
        _iconPacksRoot = Path.Combine(pathsService.AssetsDirectory, "IconPacks");
        _cacheRoot = Path.Combine(pathsService.CacheDirectory, "IconPacks");

        Directory.CreateDirectory(_iconPacksRoot);
        Directory.CreateDirectory(_cacheRoot);
    }

    public async Task<IReadOnlyList<IconPackPackage>> GetAllIconPacksAsync(CancellationToken ct = default)
    {
        if (!Directory.Exists(_iconPacksRoot))
        {
            _cachedPacks = [];
            return _cachedPacks;
        }

        Directory.CreateDirectory(_cacheRoot);

        var files = Directory.GetFiles(_iconPacksRoot, "*.zip")
            .Concat(Directory.GetFiles(_iconPacksRoot, "*.xaml"))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var list = new List<IconPackPackage>(files.Length);
        var activeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var filePath in files)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var package = await ProcessIconPackFileAsync(filePath, ct).ConfigureAwait(false);
                if (package != null)
                {
                    list.Add(package);
                    activeIds.Add(package.Metadata.Id);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Debug.WriteLine($"[{LogPrefix}] Error loading icon pack '{filePath}': {ex.Message}");
            }
        }

        PackageArchiveStore.CleanupOrphanedCacheDirs(_cacheRoot, activeIds, LogPrefix);

        var sorted = list.OrderBy(p => p.Metadata.Name, StringComparer.OrdinalIgnoreCase).ToList();
        _cachedPacks = sorted;
        return sorted;
    }

    public async Task<IconPackPackage?> ResolveIconPackAsync(string fileNameOrId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(fileNameOrId) ||
            fileNameOrId.Equals(IconPackConstants.AutoPackId, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var cached = _cachedPacks.FirstOrDefault(p =>
            p.FileName.Equals(fileNameOrId, StringComparison.OrdinalIgnoreCase) ||
            p.Metadata.Id.Equals(fileNameOrId, StringComparison.OrdinalIgnoreCase));

        if (cached != null && !string.IsNullOrEmpty(cached.XamlPath) && File.Exists(cached.XamlPath))
            return cached;

        var all = await GetAllIconPacksAsync(ct).ConfigureAwait(false);
        return all.FirstOrDefault(p =>
            p.FileName.Equals(fileNameOrId, StringComparison.OrdinalIgnoreCase) ||
            p.Metadata.Id.Equals(fileNameOrId, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<Result> ImportIconPackAsync(string sourceArchiveOrXamlPath, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(sourceArchiveOrXamlPath) || !File.Exists(sourceArchiveOrXamlPath))
            return Result.Fail("Selected file does not exist.");

        string ext = Path.GetExtension(sourceArchiveOrXamlPath);

        return await Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (ext.Equals(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    using var archive = ZipFile.OpenRead(sourceArchiveOrXamlPath);

                    if (PackageArchiveStore.FindRootEntry(archive, "Theme.xaml") != null)
                        return Result.Fail("Archive is a launcher theme (contains Theme.xaml), not an icon pack.");

                    var iconsEntry = PackageArchiveStore.FindRootEntry(archive, "Icons.xaml");
                    if (iconsEntry == null)
                        return Result.Fail("Icons.xaml was not found at the root of the archive.");

                    string iconsContent;
                    using (var reader = new StreamReader(iconsEntry.Open(), Encoding.UTF8))
                    {
                        iconsContent = reader.ReadToEnd();
                    }

                    var validation = _xamlValidator.ValidateIconPack(iconsContent);
                    if (!validation.IsValid)
                        return Result.Fail(validation.Error ?? "Icons.xaml failed security validation.");

                    if (!ContainsAnyIconKey(iconsContent))
                        return Result.Fail("Icons.xaml does not contain any 'Icon.*' resources.");
                }
                else if (ext.Equals(".xaml", StringComparison.OrdinalIgnoreCase))
                {
                    string xamlContent = File.ReadAllText(sourceArchiveOrXamlPath, Encoding.UTF8);
                    var validation = _xamlValidator.ValidateIconPack(xamlContent);
                    if (!validation.IsValid)
                        return Result.Fail(validation.Error ?? "XAML failed icon pack validation.");

                    if (!ContainsAnyIconKey(xamlContent))
                        return Result.Fail("XAML file does not contain any valid 'Icon.*' resources.");
                }
                else
                {
                    return Result.Fail("Icon pack must be a .zip archive or .xaml file.");
                }

                Directory.CreateDirectory(_iconPacksRoot);
                var destPath = Path.Combine(_iconPacksRoot, Path.GetFileName(sourceArchiveOrXamlPath));
                File.Copy(sourceArchiveOrXamlPath, destPath, overwrite: true);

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

    private async Task<IconPackPackage?> ProcessIconPackFileAsync(string filePath, CancellationToken ct)
    {
        string fileName = Path.GetFileName(filePath);
        string packId = Path.GetFileNameWithoutExtension(filePath);
        string ext = Path.GetExtension(filePath);

        string fileHash = await PackageArchiveStore.ComputeFileSha256Async(filePath, ct).ConfigureAwait(false);
        PackageMetadata metadata;
        string iconsXamlPath;

        if (ext.Equals(".zip", StringComparison.OrdinalIgnoreCase))
        {
            string cacheDir = Path.Combine(_cacheRoot, packId, fileHash);
            iconsXamlPath = Path.Combine(cacheDir, "Icons.xaml");

            if (!Directory.Exists(cacheDir) || !File.Exists(iconsXamlPath))
            {
                await PackageArchiveStore.ExtractZipSafelyAsync(filePath, cacheDir, LogPrefix, ct).ConfigureAwait(false);
            }

            PackageArchiveStore.CleanupStaleHashDirs(_cacheRoot, packId, fileHash, LogPrefix);

            if (!File.Exists(iconsXamlPath))
            {
                return new IconPackPackage(
                    new PackageMetadata(packId, packId, "Unknown", string.Empty, "1.0.0"),
                    fileName,
                    string.Empty,
                    fileHash,
                    XamlValidationResult.Fail("Icons.xaml not found at the root of the icon pack archive."),
                    []);
            }

            await XamlAssetPathRewriter.EnsurePackagePatchedAsync(
                cacheDir,
                IconPackPatchTargetFiles,
                LogPrefix,
                ct).ConfigureAwait(false);

            metadata = await PackageArchiveStore.ReadManifestAsync(cacheDir, packId, LogPrefix, ct).ConfigureAwait(false);
        }
        else if (ext.Equals(".xaml", StringComparison.OrdinalIgnoreCase))
        {
            iconsXamlPath = filePath;
            metadata = new PackageMetadata(packId, packId, "Unknown", string.Empty, "1.0.0");
        }
        else
        {
            return null;
        }

        var (validation, previews) = await ValidateAndExtractPreviewsAsync(iconsXamlPath, ct).ConfigureAwait(false);
        return new IconPackPackage(metadata, fileName, iconsXamlPath, fileHash, validation, previews);
    }

    private async Task<(XamlValidationResult Validation, IReadOnlyList<IconPreviewItem> Previews)> ValidateAndExtractPreviewsAsync(
        string iconsXamlPath,
        CancellationToken ct)
    {
        try
        {
            string xamlContent = await File.ReadAllTextAsync(iconsXamlPath, Encoding.UTF8, ct).ConfigureAwait(false);
            string contentHash = PackageArchiveStore.ComputeStringSha256(xamlContent);

            var validation = _validationCache.GetOrAdd(contentHash, _ => _xamlValidator.ValidateIconPack(xamlContent));
            if (!validation.IsValid)
                return (validation, []);

            var previews = ExtractPreviewItems(xamlContent);
            return (validation, previews);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return (XamlValidationResult.Fail(ex.Message), []);
        }
    }

    private static bool ContainsAnyIconKey(string xamlContent)
    {
        var settings = XamlSecurityValidator.CreateSecureXmlReaderSettings();
        using var stringReader = new StringReader(xamlContent);
        using var reader = XmlReader.Create(stringReader, settings);
        var doc = XDocument.Load(reader);
        if (doc.Root == null) return false;

        XNamespace xNs = "http://schemas.microsoft.com/winfx/2006/xaml";
        return doc.Root.Elements().Any(el =>
        {
            string? key = el.Attribute(xNs + "Key")?.Value;
            return !string.IsNullOrEmpty(key) && key.StartsWith("Icon.", StringComparison.OrdinalIgnoreCase);
        });
    }

    public static IReadOnlyList<IconPreviewItem> ExtractPreviewItems(string xamlContent)
    {
        var settings = XamlSecurityValidator.CreateSecureXmlReaderSettings();
        using var stringReader = new StringReader(xamlContent);
        using var reader = XmlReader.Create(stringReader, settings);
        var doc = XDocument.Load(reader);
        if (doc.Root == null)
            return [];

        XNamespace xNs = "http://schemas.microsoft.com/winfx/2006/xaml";
        var allItems = new Dictionary<string, IconPreviewItem>(StringComparer.OrdinalIgnoreCase);

        foreach (var el in doc.Root.Elements())
        {
            string? key = el.Attribute(xNs + "Key")?.Value;
            if (string.IsNullOrEmpty(key) || !key.StartsWith("Icon.", StringComparison.OrdinalIgnoreCase))
                continue;

            IconPreviewItem? item = null;
            if (el.Name.LocalName == "Geometry")
            {
                string data = el.Value.Trim();
                if (!string.IsNullOrEmpty(data))
                    item = new IconPreviewItem(key, IconPreviewKind.GeometryPath, data);
            }
            else if (el.Name.LocalName == "GeometryGroup" && el.Elements().All(c => c.Name.LocalName == "Geometry"))
            {
                var segments = el.Elements()
                    .Select(c => c.Value.Trim())
                    .Where(s => !string.IsNullOrEmpty(s));
                string joined = string.Join(" ", segments);
                if (!string.IsNullOrEmpty(joined))
                    item = new IconPreviewItem(key, IconPreviewKind.GeometryPath, joined);
            }
            else if (el.Name.LocalName == "PathGeometry" && !el.HasElements)
            {
                string? data = el.Attribute("Figures")?.Value?.Trim();
                if (!string.IsNullOrEmpty(data))
                    item = new IconPreviewItem(key, IconPreviewKind.GeometryPath, data);
            }
            else if (el.Name.LocalName is "DrawingGroup" or "DrawingImage" or "GeometryDrawing"
                     or "ImageDrawing" or "BitmapImage" or "CroppedBitmap" or "GlyphRunDrawing"
                     or "PathGeometry" or "GeometryGroup" or "EllipseGeometry" or "RectangleGeometry" or "LineGeometry" or "CombinedGeometry")
            {
                var clone = new XElement(el);
                clone.Attribute(xNs + "Key")?.Remove();
                item = new IconPreviewItem(key, IconPreviewKind.XamlFragment, clone.ToString(SaveOptions.DisableFormatting));
            }

            if (item != null)
                allItems[key] = item;
        }

        var previews = new List<IconPreviewItem>(6);
        var addedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var key in IconPackConstants.PreviewIconKeys)
        {
            if (allItems.TryGetValue(key, out var item))
            {
                previews.Add(item);
                addedKeys.Add(key);
            }
        }

        if (previews.Count < 6)
        {
            foreach (var kvp in allItems)
            {
                if (previews.Count >= 6) break;
                if (addedKeys.Add(kvp.Key))
                    previews.Add(kvp.Value);
            }
        }

        return previews;
    }
}
