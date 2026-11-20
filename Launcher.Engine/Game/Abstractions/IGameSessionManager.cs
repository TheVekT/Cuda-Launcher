using System.Diagnostics;

namespace Launcher.Engine.Game.Abstractions;

/// <summary>
/// Manages the active game process lifecycle and exposes high-level session state.
/// </summary>
public interface IGameSessionManager : IDisposable
{
    bool IsRunning { get; }

    event Action<bool>? RunningStateChanged;

    void TrackProcess(Process process);

    Task WaitForExitAsync(CancellationToken cancellationToken = default);

    Task StopGameAsync(CancellationToken cancellationToken = default);
}
