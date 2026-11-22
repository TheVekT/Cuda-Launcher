using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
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
            ".xaml" => ParseXamlSignature(filePath),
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
                metaElement.TryGetProperty("Code", out _))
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

            var hasThemeXaml = false;
            var hasIconsXaml = false;
            var isWorldSave = false;
            var isResourcepack = false;
            var isShaderpack = false;

            foreach (var entry in archive.Entries)
            {
                var entryName = entry.FullName.Replace('\\', '/').ToLowerInvariant();

                if (entryName.Equals("theme.xaml", StringComparison.Ordinal) ||
                    entryName.EndsWith("/theme.xaml", StringComparison.Ordinal))
                    hasThemeXaml = true;

                if (entryName.Equals("icons.xaml", StringComparison.Ordinal) ||
                    entryName.EndsWith("/icons.xaml", StringComparison.Ordinal))
                    hasIconsXaml = true;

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

            if (hasThemeXaml) return ParsedFileType.LauncherTheme;
            if (hasIconsXaml) return ParsedFileType.LauncherIconPack;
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

    private static ParsedFileType ParseXamlSignature(string filePath)
    {
        try
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreWhitespace = true
            };

            using var stream = File.OpenRead(filePath);
            using var reader = XmlReader.Create(stream, settings);
            var doc = XDocument.Load(reader);

            if (doc.Root == null || !doc.Root.Name.LocalName.Equals("ResourceDictionary", StringComparison.Ordinal))
                return ParsedFileType.Unknown;

            XNamespace xNs = "http://schemas.microsoft.com/winfx/2006/xaml";
            bool hasIconKey = false;
            bool hasThemeColor = false;

            foreach (var el in doc.Root.Elements())
            {
                if (el.Name.LocalName == "Color")
                {
                    hasThemeColor = true;
                    break;
                }

                var key = el.Attribute(xNs + "Key")?.Value;
                if (!string.IsNullOrEmpty(key) && key.StartsWith("Icon.", StringComparison.OrdinalIgnoreCase))
                {
                    hasIconKey = true;
                }
            }

            return hasIconKey && !hasThemeColor
                ? ParsedFileType.LauncherIconPack
                : ParsedFileType.Unknown;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[FileTypeDetector] Error parsing XAML '{filePath}': {ex.Message}");
            return ParsedFileType.Unknown;
        }
    }
}
