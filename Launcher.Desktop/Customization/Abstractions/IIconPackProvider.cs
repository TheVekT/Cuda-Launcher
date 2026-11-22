using Launcher.Desktop.Customization.Models;

namespace Launcher.Desktop.Customization.Abstractions;

public interface IIconPackProvider
{
    Task<List<IconPackModel>> GetAllIconPacksAsync();

    Task<ImportResult> ImportIconPackAsync(string sourceArchiveOrXamlPath);

    Task<IconPackModel?> ResolveIconPackAsync(string fileNameOrId);
}
