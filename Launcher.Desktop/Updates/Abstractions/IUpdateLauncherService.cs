using FluentResults;
using Launcher.Desktop.Updates.Models;

namespace Launcher.Desktop.Updates.Abstractions;

public interface IUpdateLauncherService
{
    Result LaunchUpdater(UpdateCheckResult updateResult);
    Result CleanupTempDirectory();
}