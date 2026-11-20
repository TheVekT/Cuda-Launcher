using Launcher.Engine.System.Abstractions;

// ReSharper disable InconsistentNaming

namespace Launcher.Engine.System;

/// <summary>
/// Provides platform-neutral system information for game configuration defaults.
/// </summary>
public class SysInfoService : ISysInfoService
{
    private static readonly string[] DefaultResolutions =
    [
        "2560x1440",
        "1920x1080",
        "1600x900",
        "1366x768",
        "1280x720",
        "854x480"
    ];

    /// <summary>
    /// Returns the total available physical RAM in megabytes using .NET BCL memory info.
    /// </summary>
    public long GetTotalRAMInMB()
    {
        return GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / (1024 * 1024);
    }

    /// <summary>
    /// Returns a platform-neutral set of standard game resolutions.
    /// </summary>
    public IEnumerable<string> GetPrimaryMonitorResolutions()
    {
        return DefaultResolutions;
    }
}
