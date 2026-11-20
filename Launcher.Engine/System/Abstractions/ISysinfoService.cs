// ReSharper disable InconsistentNaming
namespace Launcher.Engine.System.Abstractions;

public interface ISysInfoService
{
    long GetTotalRAMInMB();
    IEnumerable<string> GetPrimaryMonitorResolutions();
}