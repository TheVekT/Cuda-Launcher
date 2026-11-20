namespace Launcher.Desktop.Updates.Models;

public record UpdateCheckResult(
    bool IsUpdateAvailable,
    string CurrentVersion,
    AppReleaseInfo? TargetRelease);