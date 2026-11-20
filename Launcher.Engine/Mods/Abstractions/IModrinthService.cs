using Launcher.Engine.Common.Models;
using Launcher.Engine.Instances.Models;

namespace Launcher.Engine.Mods.Abstractions;

public interface IModrinthService
{
    Task<bool> InstallEssentialApisAsync(
        MinecraftInstance instance,
        string modsFolder,
        IProgress<LaunchState> progress,
        CancellationToken cancellationToken = default);

    Task<bool> InstallPerformanceModsAsync(
        MinecraftInstance instance,
        string modsFolder,
        IProgress<LaunchState> progress,
        CancellationToken cancellationToken = default);
}
