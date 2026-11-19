using System.Diagnostics;
using System.IO;
using Launcher.UI.WPF.Services.Windows.Abstractions;

namespace Launcher.UI.WPF.Services.Windows;

public class SystemBrowserService : IBrowserService
{
    public bool OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return false;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SystemBrowserService] Failed to open URL '{url}': {ex.Message}");
            return false;
        }
    }

    public bool OpenFolder(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
            return false;

        try
        {
            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            Process.Start(new ProcessStartInfo
            {
                FileName = folderPath,
                UseShellExecute = true,
                Verb = "open"
            });
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SystemBrowserService] Failed to open folder '{folderPath}': {ex.Message}");
            return false;
        }
    }
}
