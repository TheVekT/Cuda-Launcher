using FluentResults;
using Launcher.Engine.Instances.Models;

namespace Launcher.Engine.Instances.Abstractions;

public interface IInstanceBackupService
{
    bool IsBackupDue(MinecraftInstance instance, GlobalBackupSettings globalSettings);

    bool HasSavesToBackup(MinecraftInstance targetInstance);
    
    Task<Result<bool>> CreateBackupAsync(
        MinecraftInstance targetInstance, 
        IReadOnlyList<MinecraftInstance> allInstances, 
        GlobalBackupSettings globalSettings, 
        IProgress<InstanceBackupProgress>? progress = null,
        bool force = false);
}