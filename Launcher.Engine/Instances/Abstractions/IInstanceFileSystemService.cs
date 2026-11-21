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

    Task ImportModAsync(MinecraftInstance? instance, string sourceFilePath);
    Task ImportResourcePackAsync(MinecraftInstance? instance, string sourceFilePath);
    Task ImportShaderPackAsync(MinecraftInstance? instance, string sourceFilePath);
    Task<string> ImportSaveAsync(MinecraftInstance? instance, string sourceZipPath);
}