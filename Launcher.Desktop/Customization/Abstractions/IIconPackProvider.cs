using FluentResults;
using Launcher.Desktop.Customization.Models;

namespace Launcher.Desktop.Customization.Abstractions;

public interface IIconPackProvider
{
    Task<IReadOnlyList<IconPackPackage>> GetAllIconPacksAsync(CancellationToken ct = default);

    Task<IconPackPackage?> ResolveIconPackAsync(string fileNameOrId, CancellationToken ct = default);

    Task<Result> ImportIconPackAsync(string sourceArchiveOrXamlPath, CancellationToken ct = default);
}
