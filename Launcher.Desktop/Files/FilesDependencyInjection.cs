using Launcher.Desktop.Files.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Launcher.Desktop.Files;

public static class FilesDependencyInjection
{
    public static IServiceCollection AddFilesServices(this IServiceCollection services)
    {
        services.AddSingleton<IFileTypeDetector, FileTypeDetector>();
        return services;
    }
}
