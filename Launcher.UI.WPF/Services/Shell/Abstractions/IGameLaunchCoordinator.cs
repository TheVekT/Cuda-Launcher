namespace Launcher.UI.WPF.Services.Shell.Abstractions;

/// <summary>
/// Coordinates pre-launch backups, game startup, active session monitoring, and crash reporting.
/// </summary>
public interface IGameLaunchCoordinator : IDisposable
{
    Task HandlePlayActionAsync();
}
