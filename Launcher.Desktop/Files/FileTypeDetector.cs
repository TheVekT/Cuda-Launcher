using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using Launcher.Desktop.Customization.Internal;
using Launcher.Desktop.Customization.Models;
using Launcher.Desktop.Files.Abstractions;
using Launcher.Desktop.Files.Models;

namespace Launcher.Desktop.Files;

/// <summary>
/// Classifies dropped or selected files into Minecraft content types or launcher shell assets.
/// </summary>
public class FileTypeDetector : IFileTypeDetector
{
    private static readonly HashSet<string> ModManifestPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "fabric.mod.json",
        "quilt.mod.json",
        "META-INF/neoforge.mods.toml",
        "META-INF/mods.toml",
        "mcmod.info",
        "litemod.json"
    };

    /// <inheritdoc />
    public async Task<ParsedFileType> ParseFileAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return ParsedFileType.Unknown;

        var extension = Path.GetExtension(filePath).ToLowerInvariant();

        return extension switch
        {
            ".jar" => ParseJarSignature(filePath),
            ".mrpack" => ParsedFileType.ModrinthPack,
            ".json" => await ParseJsonSignatureAsync(filePath),
            ".zip" => ParseZipSignature(filePath),
            _ => ParsedFileType.Unknown
        };
    }

    private static ParsedFileType ParseJarSignature(string filePath)
    {
        try
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);

            foreach (var entry in archive.Entries)
            {
                var normalizedEntry = entry.FullName.Replace('\\', '/').TrimStart('/');
                if (ModManifestPaths.Contains(normalizedEntry))
                {
                    return ParsedFileType.MinecraftMod;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[FileTypeDetector] Error parsing JAR '{filePath}': {ex.Message}");
        }

        return ParsedFileType.Unknown;
    }

    private static async Task<ParsedFileType> ParseJsonSignatureAsync(string filePath)
    {
        try
        {
            await using var stream = File.OpenRead(filePath);
            using var doc = await JsonDocument.ParseAsync(stream);

            var root = doc.RootElement;

            if (root.TryGetProperty("Meta", out var metaElement) &&
                metaElement.ValueKind == JsonValueKind.Object &&
                (metaElement.TryGetProperty("Code", out _) || root.TryGetProperty("Translations", out _)))
            {
                return ParsedFileType.LauncherLocalization;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[FileTypeDetector] Error parsing JSON '{filePath}': {ex.Message}");
        }

        return ParsedFileType.Unknown;
    }

    private static ParsedFileType ParseZipSignature(string filePath)
    {
        try
        {
            using var archive = ZipFile.OpenRead(filePath);

            // Detect launcher customization packages strictly from root manifest.json.
            if (PackageArchiveStore.TryReadManifest(archive, out var manifest, out var manifestError))
            {
                if (manifestError != null)
                {
                    Debug.WriteLine($"[FileTypeDetector] Invalid manifest.json in '{filePath}': {manifestError}");
                }
                else if (!string.IsNullOrWhiteSpace(manifest?.Type))
                {
                    var declaredType = manifest.Type.Trim();
                    if (declaredType.Equals(PackageManifestConstants.TypeTheme, StringComparison.OrdinalIgnoreCase))
                        return ParsedFileType.LauncherTheme;

                    if (declaredType.Equals(PackageManifestConstants.TypeIconPack, StringComparison.OrdinalIgnoreCase))
                        return ParsedFileType.LauncherIconPack;
                }
            }

            var isWorldSave = false;
            var isResourcepack = false;
            var isShaderpack = false;

            foreach (var entry in archive.Entries)
            {
                var entryName = entry.FullName.Replace('\\', '/').ToLowerInvariant();

                if (entryName.EndsWith("level.dat", StringComparison.Ordinal))
                    isWorldSave = true;

                if (entryName.EndsWith("pack.mcmeta", StringComparison.Ordinal))
                    isResourcepack = true;

                if (entryName.StartsWith("shaders/", StringComparison.Ordinal) ||
                    entryName.Contains("/shaders/", StringComparison.Ordinal) ||
                    entryName.EndsWith(".fsh", StringComparison.Ordinal) ||
                    entryName.EndsWith(".vsh", StringComparison.Ordinal))
                    isShaderpack = true;
            }

            if (isWorldSave) return ParsedFileType.MinecraftWorldSave;
            if (isShaderpack) return ParsedFileType.MinecraftShaderpack;
            if (isResourcepack) return ParsedFileType.MinecraftResourcepack;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[FileTypeDetector] Error parsing ZIP '{filePath}': {ex.Message}");
        }

        return ParsedFileType.Unknown;
    }
}
