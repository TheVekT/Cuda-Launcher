namespace Launcher.Core.Game.Models;

public record GameLaunchResult(
    bool? IsPerformanceModsInstalled,
    bool? IsEssentialApisInstalled,
    string? SkippedGlobalJvmArguments = null);
