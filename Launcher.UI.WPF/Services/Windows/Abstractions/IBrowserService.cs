namespace Launcher.UI.WPF.Services.Windows.Abstractions;

public interface IBrowserService
{
    bool OpenUrl(string url);
    bool OpenFolder(string folderPath);
}