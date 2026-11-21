using CmlLib.Core;
using Launcher.Engine.Instances.Models;

namespace Launcher.Engine.Game.Abstractions;

public interface IJavaPathResolver
{
    string? ResolveJavaPath(MinecraftPath globalMcPath, MinecraftInstance instance);
    string? ResolveJavaPath(MinecraftPath globalMcPath, string gameVersion);
    string? ResolveDefaultJavaPath(MinecraftPath globalMcPath);
}
