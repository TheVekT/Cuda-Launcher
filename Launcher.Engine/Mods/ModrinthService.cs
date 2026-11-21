using System.Diagnostics;
using System.Text.Json;
using Launcher.Engine.Common.Enums;
using Launcher.Engine.Common.Models;
using Launcher.Engine.Instances.Models;
using Launcher.Engine.Mods.Abstractions;

namespace Launcher.Engine.Mods;

public class ModrinthService : IModrinthService
{
    private readonly HttpClient _httpClient;

    public ModrinthService(HttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        if (_httpClient.DefaultRequestHeaders.UserAgent.Count == 0)
        {
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("CudaLauncher/dev (vviktor2007@gmail.com)");
        }
    }

    public async Task<bool> InstallEssentialApisAsync(
        MinecraftInstance instance,
        string modsFolder,
        IProgress<LaunchState> progress,
        CancellationToken cancellationToken = default)
    {
        if (instance.IsolationType == IsolationType.Global) return false;

        string? slug = instance.LoaderType switch
        {
            GameLoaderType.Fabric => "fabric-api",
            GameLoaderType.Quilt => "qsl",
            _ => null
        };
        if (slug == null) return false;

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report(new LaunchState { Progress = 5, StatusText = $"Downloading {slug}..." });

            var downloadUrl = await GetLatestModDownloadUrlAsync(
                slug,
                instance.GameVersion,
                instance.LoaderType.ToString().ToLowerInvariant(),
                cancellationToken);

            if (downloadUrl != null)
            {
                await DownloadModAsync(downloadUrl, modsFolder, $"{slug}-{instance.GameVersion}.jar", cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Modrinth] Failed to install {slug}: {ex.Message}");
            return false;
        }

        return true;
    }

    public async Task<bool> InstallPerformanceModsAsync(
        MinecraftInstance instance,
        string modsFolder,
        IProgress<LaunchState> progress,
        CancellationToken cancellationToken = default)
    {
        if (instance.IsolationType == IsolationType.Global) return false;
        if (!instance.RequestPerformanceMods) return false;

        string[] targets = ["sodium", "iris"];
        var loaderStr = instance.LoaderType.ToString().ToLowerInvariant();

        progress?.Report(new LaunchState { Progress = 10, StatusText = "Downloading performance mods..." });

        try
        {
            foreach (var slug in targets)
            {
                cancellationToken.ThrowIfCancellationRequested();
                progress?.Report(new LaunchState { Progress = 10, StatusText = $"Downloading {slug}..." });

                var downloadUrl = await GetLatestModDownloadUrlAsync(slug, instance.GameVersion, loaderStr, cancellationToken);
                if (downloadUrl == null)
                {
                    throw new InvalidOperationException(
                        $"Mod '{slug}' is unavailable for Minecraft {instance.GameVersion} on loader {instance.LoaderType}.");
                }

                await DownloadModAsync(downloadUrl, modsFolder, $"{slug}-{instance.GameVersion}.jar", cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Modrinth] Failed to install performance mods: {ex.Message}");
            return false;
        }

        return true;
    }

    private async Task<string?> GetLatestModDownloadUrlAsync(
        string slug,
        string gameVersion,
        string loader,
        CancellationToken cancellationToken)
    {
        string url = $"https://api.modrinth.com/v2/project/{slug}/version" +
                     $"?game_versions=[\"{gameVersion}\"]" +
                     $"&loaders=[\"{loader}\"]";

        using var response = await _httpClient.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode) return null;

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        using var document = JsonDocument.Parse(json);

        var rootArray = document.RootElement;
        if (rootArray.GetArrayLength() == 0) return null;

        JsonElement? selectedVersion = FindVersionByType(rootArray, "release")
                                       ?? FindVersionByType(rootArray, "beta")
                                       ?? rootArray[0];

        if (!selectedVersion.Value.TryGetProperty("files", out var filesArray) ||
            filesArray.GetArrayLength() == 0)
        {
            return null;
        }

        var selectedFile = FindPrimaryFile(filesArray) ?? filesArray[0];
        return selectedFile.TryGetProperty("url", out var urlElement) ? urlElement.GetString() : null;
    }

    private static JsonElement? FindVersionByType(JsonElement versionsArray, string versionType)
    {
        foreach (var version in versionsArray.EnumerateArray())
        {
            if (version.TryGetProperty("version_type", out var typeElement) &&
                string.Equals(typeElement.GetString(), versionType, StringComparison.OrdinalIgnoreCase))
            {
                return version;
            }
        }

        return null;
    }

    private static JsonElement? FindPrimaryFile(JsonElement filesArray)
    {
        foreach (var file in filesArray.EnumerateArray())
        {
            if (file.TryGetProperty("primary", out var primaryElement) &&
                primaryElement.ValueKind == JsonValueKind.True)
            {
                return file;
            }
        }

        return null;
    }

    private async Task DownloadModAsync(
        string url,
        string folder,
        string fileName,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(folder);
        var filePath = Path.Combine(folder, fileName);

        if (File.Exists(filePath)) return;

        using var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await response.Content.CopyToAsync(fs, cancellationToken);
        Debug.WriteLine($"[Modrinth] Downloaded {fileName} to {folder}");
    }
}
