using Launcher.Engine.Instances.Models;

namespace Launcher.Engine.Instances.Abstractions;

public interface IInstanceService
{
    void SaveInstances(IEnumerable<MinecraftInstance> instances);
    List<MinecraftInstance> LoadInstances();
    void DeleteInstance(string instanceId);
}