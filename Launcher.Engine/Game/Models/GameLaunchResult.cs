namespace Launcher.Engine.Game.Models;

public record GameLaunchResult(
    bool? IsPerformanceModsInstalled,
    bool? IsEssentialApisInstalled,
    string? SkippedGlobalJvmArguments = null);
