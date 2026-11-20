using FluentResults;
using Launcher.Desktop.Updates.Models;

namespace Launcher.Desktop.Updates.Abstractions;

public interface IUpdateCheckerService
{
    Task<Result<UpdateCheckResult>> CheckForUpdatesAsync(
        string currentVersion, 
        bool includePrereleases = false, 
        CancellationToken cancellationToken = default);
}