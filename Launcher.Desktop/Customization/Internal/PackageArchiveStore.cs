using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Launcher.Desktop.Customization.Models;

namespace Launcher.Desktop.Customization.Internal;

internal static class PackageArchiveStore
{
    private static readonly JsonSerializerOptions ManifestJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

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

    public static async Task<PackageMetadata> ReadManifestAsync(string directoryPath, string fallbackId, string logPrefix, CancellationToken ct = default)
    {
        string name = fallbackId;
        string author = "Unknown";
        string description = string.Empty;
        string version = "1.0.0";

        string manifestPath = Path.Combine(directoryPath, "manifest.json");
        if (File.Exists(manifestPath))
        {
            try
            {
                string json = await File.ReadAllTextAsync(manifestPath, Encoding.UTF8, ct).ConfigureAwait(false);
                var manifest = JsonSerializer.Deserialize<PackageManifestDto>(json, ManifestJsonOptions);
                if (manifest != null)
                {
                    if (!string.IsNullOrWhiteSpace(manifest.Name)) name = manifest.Name.Trim();
                    if (!string.IsNullOrWhiteSpace(manifest.Author)) author = manifest.Author.Trim();
                    if (!string.IsNullOrWhiteSpace(manifest.Description)) description = manifest.Description.Trim();
                    if (!string.IsNullOrWhiteSpace(manifest.Version)) version = manifest.Version.Trim();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{logPrefix}] Error deserializing manifest for '{fallbackId}': {ex.Message}");
            }
        }

        return new PackageMetadata(fallbackId, name, author, description, version);
    }

    public static void CleanupStaleHashDirs(string cacheRoot, string packageId, string currentHash, string logPrefix)
    {
        try
        {
            var packageFolder = Path.Combine(cacheRoot, packageId);
            if (!Directory.Exists(packageFolder))
                return;

            foreach (var subDir in Directory.GetDirectories(packageFolder))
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
