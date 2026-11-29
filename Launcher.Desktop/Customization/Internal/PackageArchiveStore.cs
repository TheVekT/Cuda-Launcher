using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentResults;
using Launcher.Desktop.Customization.Models;

namespace Launcher.Desktop.Customization.Internal;

internal static partial class PackageArchiveStore
{
    private static readonly JsonSerializerOptions ManifestJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [GeneratedRegex("^[a-z0-9][a-z0-9._-]{0,127}$", RegexOptions.Compiled)]
    private static partial Regex ValidPackageIdRegex();

    public static ZipArchiveEntry? FindRootEntry(ZipArchive archive, string exactFileName)
    {
        return archive.Entries.FirstOrDefault(e =>
        {
            var normalized = e.FullName.Replace('\\', '/');
            return !normalized.Contains('/') &&
                   normalized.Equals(exactFileName, StringComparison.OrdinalIgnoreCase);
        });
    }

    public static async Task<string> ComputeFileSha256Async(string filePath, CancellationToken ct = default)
    {
        await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 81920, useAsync: true);
        var hashBytes = await SHA256.HashDataAsync(stream, ct).ConfigureAwait(false);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    public static string ComputeStringSha256(string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var hashBytes = SHA256.HashData(bytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    public static Task ExtractZipSafelyAsync(string zipPath, string targetDir, string logPrefix, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();

            string fullTargetDir = Path.GetFullPath(targetDir);
            string targetWithSeparator = fullTargetDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                                         + Path.DirectorySeparatorChar;

            Directory.CreateDirectory(fullTargetDir);

            using var archive = ZipFile.OpenRead(zipPath);
            foreach (var entry in archive.Entries)
            {
                ct.ThrowIfCancellationRequested();

                string destinationPath = Path.GetFullPath(Path.Combine(fullTargetDir, entry.FullName));

                if (!destinationPath.StartsWith(targetWithSeparator, StringComparison.OrdinalIgnoreCase))
                {
                    Debug.WriteLine($"[{logPrefix}] Security alert: Skipping Zip Slip entry: '{entry.FullName}'");
                    continue;
                }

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
        }, ct);
    }

    public static bool TryReadManifest(ZipArchive archive, out PackageManifestDto? manifest, out string? error)
    {
        manifest = null;
        error = null;

        var manifestEntry = FindRootEntry(archive, "manifest.json");
        if (manifestEntry == null)
            return false;

        try
        {
            using var stream = manifestEntry.Open();
            manifest = JsonSerializer.Deserialize<PackageManifestDto>(stream, ManifestJsonOptions);
            if (manifest == null)
            {
                error = "manifest.json is empty or invalid.";
            }
        }
        catch (Exception ex)
        {
            error = $"Failed to parse manifest.json: {ex.Message}";
        }

        return true;
    }

    public static Result<PackageMetadata> ValidateManifestDto(PackageManifestDto? manifest, string expectedType)
    {
        if (manifest == null)
            return Result.Fail<PackageMetadata>("manifest.json is empty or invalid.");

        if (manifest.SchemaVersion != PackageManifestConstants.CurrentSchemaVersion)
            return Result.Fail<PackageMetadata>(
                $"manifest.json must declare schemaVersion {PackageManifestConstants.CurrentSchemaVersion}.");

        if (string.IsNullOrWhiteSpace(manifest.Id))
            return Result.Fail<PackageMetadata>("manifest.json is missing required field 'id'.");

        string normalizedId = manifest.Id.Trim().ToLowerInvariant();
        if (!ValidPackageIdRegex().IsMatch(normalizedId) ||
            normalizedId.Contains("..", StringComparison.Ordinal) ||
            normalizedId.EndsWith('.'))
        {
            return Result.Fail<PackageMetadata>(
                $"manifest.json contains an invalid 'id' ('{manifest.Id}'). Use lowercase letters, digits, '.', '_', or '-' without '..' or a trailing '.'.");
        }

        if (string.IsNullOrWhiteSpace(manifest.Type))
            return Result.Fail<PackageMetadata>("manifest.json is missing required field 'type'.");

        string declaredType = manifest.Type.Trim();
        if (!declaredType.Equals(PackageManifestConstants.TypeTheme, StringComparison.OrdinalIgnoreCase) &&
            !declaredType.Equals(PackageManifestConstants.TypeIconPack, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Fail<PackageMetadata>(
                $"Invalid manifest type '{declaredType}'. Expected '{PackageManifestConstants.TypeTheme}' or '{PackageManifestConstants.TypeIconPack}'.");
        }

        if (!declaredType.Equals(expectedType, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Fail<PackageMetadata>(
                $"Manifest declares type '{declaredType}', which does not match expected type '{expectedType}'.");
        }

        if (string.IsNullOrWhiteSpace(manifest.Name))
            return Result.Fail<PackageMetadata>("manifest.json is missing required field 'name'.");

        if (string.IsNullOrWhiteSpace(manifest.Version))
            return Result.Fail<PackageMetadata>("manifest.json is missing required field 'version'.");

        bool isTheme = expectedType.Equals(PackageManifestConstants.TypeTheme, StringComparison.OrdinalIgnoreCase);

        if (isTheme)
        {
            if (!manifest.ThemeApi.HasValue)
                return Result.Fail<PackageMetadata>("manifest.json is missing required field 'themeApi' for a theme package.");

            if (manifest.ThemeApi.Value != PackageManifestConstants.CurrentThemeApi)
                return Result.Fail<PackageMetadata>(
                    $"Unsupported themeApi version '{manifest.ThemeApi.Value}'. Supported version is {PackageManifestConstants.CurrentThemeApi}.");
        }

        var metadata = new PackageMetadata(
            SchemaVersion: manifest.SchemaVersion.Value,
            Id: normalizedId,
            Type: declaredType.ToLowerInvariant(),
            Name: manifest.Name.Trim(),
            Version: manifest.Version.Trim(),
            Author: string.IsNullOrWhiteSpace(manifest.Author) ? "Unknown" : manifest.Author.Trim(),
            Description: string.IsNullOrWhiteSpace(manifest.Description) ? string.Empty : manifest.Description.Trim(),
            MinLauncherVersion: string.IsNullOrWhiteSpace(manifest.MinLauncherVersion) ? null : manifest.MinLauncherVersion.Trim(),
            ThemeApi: isTheme ? manifest.ThemeApi!.Value : null,
            License: string.IsNullOrWhiteSpace(manifest.License) ? null : manifest.License.Trim());

        return Result.Ok(metadata);
    }

    public static Result ValidateArchiveManifestContract(ZipArchive archive, string expectedType)
    {
        if (!TryReadManifest(archive, out var manifest, out var parseError))
            return Result.Fail("manifest.json was not found at the root of the archive.");

        if (parseError != null)
            return Result.Fail(parseError);

        var metadataResult = ValidateManifestDto(manifest, expectedType);
        if (metadataResult.IsFailed)
            return metadataResult.ToResult();

        if (expectedType.Equals(PackageManifestConstants.TypeTheme, StringComparison.OrdinalIgnoreCase))
        {
            if (FindRootEntry(archive, "Theme.xaml") == null)
                return Result.Fail("Theme.xaml was not found at the root of the archive.");
        }
        else if (expectedType.Equals(PackageManifestConstants.TypeIconPack, StringComparison.OrdinalIgnoreCase))
        {
            if (FindRootEntry(archive, "Icons.xaml") == null)
                return Result.Fail("Icons.xaml was not found at the root of the archive.");
        }

        return Result.Ok();
    }

    public static Task<Result<PackageMetadata>> ReadManifestFromZipAsync(
        string zipPath,
        string expectedType,
        string logPrefix,
        CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                using var archive = ZipFile.OpenRead(zipPath);
                if (!TryReadManifest(archive, out var manifest, out var parseError))
                    return Result.Fail<PackageMetadata>("manifest.json was not found at the root of the archive.");

                if (parseError != null)
                    return Result.Fail<PackageMetadata>(parseError);

                return ValidateManifestDto(manifest, expectedType);
            }
            catch (InvalidDataException)
            {
                return Result.Fail<PackageMetadata>("File is not a valid ZIP archive.");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Debug.WriteLine($"[{logPrefix}] Error reading manifest from archive '{zipPath}': {ex.Message}");
                return Result.Fail<PackageMetadata>($"Failed to read manifest.json: {ex.Message}");
            }
        }, ct);
    }

    public static void CleanupStaleHashDirs(string cacheRoot, string packageId, IReadOnlySet<string> activeHashes, string logPrefix)
    {
        try
        {
            var packageFolder = Path.Combine(cacheRoot, packageId);
            if (!Directory.Exists(packageFolder))
                return;

            foreach (var subDir in Directory.GetDirectories(packageFolder))
            {
                var subDirName = Path.GetFileName(subDir);
                if (!activeHashes.Contains(subDirName))
                {
                    try
                    {
                        Directory.Delete(subDir, recursive: true);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        Debug.WriteLine($"[{logPrefix}] Could not delete locked stale cache '{subDir}': {ex.Message}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[{logPrefix}] Stale cache cleanup failed for '{packageId}': {ex.Message}");
        }
    }

    public static void CleanupOrphanedCacheDirs(string cacheRoot, IReadOnlySet<string> activeIds, string logPrefix)
    {
        try
        {
            if (!Directory.Exists(cacheRoot))
                return;

            foreach (var dir in Directory.GetDirectories(cacheRoot))
            {
                var id = Path.GetFileName(dir);
                if (!activeIds.Contains(id))
                {
                    try
                    {
                        Directory.Delete(dir, recursive: true);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        Debug.WriteLine($"[{logPrefix}] Could not delete locked orphaned cache '{dir}': {ex.Message}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[{logPrefix}] Orphaned cache cleanup failed: {ex.Message}");
        }
    }
}
