using FluentResults;

namespace Launcher.Desktop.Assets.Abstractions;

public interface IIconsService
{
    List<string> GetAvailableIcons();
    Result<string> ImportIcon(string sourceFilePath);
    string GetIconName(string fullPath);
}
