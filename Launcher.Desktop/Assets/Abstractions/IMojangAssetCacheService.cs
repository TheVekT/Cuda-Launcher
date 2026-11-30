namespace Launcher.Desktop.Assets.Abstractions;

public interface IMojangAssetCacheService
{
    Task<string?> GetOrDownloadAssetAsync(string url, string assetId);
}