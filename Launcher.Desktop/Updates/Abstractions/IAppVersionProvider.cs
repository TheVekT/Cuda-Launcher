namespace Launcher.Desktop.Updates.Abstractions;

public interface IAppVersionProvider
{
    string CurrentVersion { get; }
}
