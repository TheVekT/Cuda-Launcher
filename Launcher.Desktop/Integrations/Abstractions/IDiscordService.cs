using Launcher.Engine.Instances.Models;

namespace Launcher.Desktop.Integrations.Abstractions;

public interface IDiscordService
{
    void Initialize(string clientId);
    void SetMenuPresence();
    void SetPlayingPresence(MinecraftInstance? instance);
    void ClearPresence();
}