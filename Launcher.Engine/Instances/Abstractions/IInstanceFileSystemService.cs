using Launcher.Engine.Instances.Models;

namespace Launcher.Engine.Instances.Abstractions;

public interface IInstanceFileSystemService
{
    Task InitializeOnCreation(MinecraftInstance instance);
    
    string PrepareForLaunch(MinecraftInstance instance);
    
    string GetSharedGameDataPath();
    string GetExternalMinecraftPath();
    void DeleteInstance(MinecraftInstance instance);

    string GetRootMinecraftFolderPath();
    string GetInstanceFolderPath(MinecraftInstance instance);
    string GetInstanceModsFolderPath(MinecraftInstance instance);

    Task ImportModAsync(MinecraftInstance? instance, string sourceFilePath, CancellationToken cancellationToken = default);
    Task ImportResourcePackAsync(MinecraftInstance? instance, string sourceFilePath, CancellationToken cancellationToken = default);
    Task ImportShaderPackAsync(MinecraftInstance? instance, string sourceFilePath, CancellationToken cancellationToken = default);
    Task<string> ImportSaveAsync(MinecraftInstance? instance, string sourceZipPath, CancellationToken cancellationToken = default);
}