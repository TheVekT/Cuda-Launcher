using FluentResults;
using Launcher.Engine.Common.Messages;
using Launcher.Engine.Game.Models;
using Launcher.Engine.Identity.Models;
using Launcher.Engine.Instances.Models;

namespace Launcher.Engine.Game.Abstractions;

public interface ILaunchService
{
    event Action<MinecraftInstance, GameCrashReport>? GameCrashed;
    
    Task<Result<GameLaunchResult>> LaunchGameAsync(
        MinecraftInstance instance, 
        UserAccount account, 
        GlobalLaunchSettings globalSettings, 
        IProgress<GameLaunchProgressMessage> progress);
}