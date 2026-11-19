using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;

namespace Launcher.Infrastructure.Files.Detection;

/// <summary>
/// Classifies dropped or selected files into Minecraft content types or launcher shell assets.
/// </summary>
public class FileTypeDetector : IFileTypeDetector
{
    /// <inheritdoc />
    public async Task<ParsedFileType> ParseFileAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return ParsedFileType.Unknown;

        var extension = Path.GetExtension(filePath).ToLowerInvariant();

        return extension switch
        {
            ".jar" => ParsedFileType.MinecraftMod,
            ".mrpack" => ParsedFileType.ModrinthPack,
            ".xaml" => ParsedFileType.LauncherTheme,
            ".json" => await ParseJsonSignatureAsync(filePath),
            ".zip" => ParseZipSignature(filePath),
            _ => ParsedFileType.Unknown
        };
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

            var isResourcepack = false;
            var isShaderpack = false;

            foreach (var entry in archive.Entries)
            {
                var entryName = entry.FullName.ToLowerInvariant();

                if (entryName.EndsWith("theme.xaml", StringComparison.Ordinal))
                    return ParsedFileType.LauncherTheme;

                if (entryName.EndsWith("level.dat", StringComparison.Ordinal))
                    return ParsedFileType.MinecraftWorldSave;

                if (entryName.EndsWith("pack.mcmeta", StringComparison.Ordinal))
                    isResourcepack = true;

                if (entryName.StartsWith("shaders/", StringComparison.Ordinal) ||
                    entryName.Contains("/shaders/", StringComparison.Ordinal))
                    isShaderpack = true;
            }

            if (isResourcepack) return ParsedFileType.MinecraftResourcepack;
            if (isShaderpack) return ParsedFileType.MinecraftShaderpack;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[FileTypeDetector] Error parsing ZIP '{filePath}': {ex.Message}");
        }

        return ParsedFileType.Unknown;
    }
}
