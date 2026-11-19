using Launcher.Infrastructure.Files.Detection;
using Microsoft.Extensions.DependencyInjection;

namespace Launcher.Infrastructure.Files;

public static class FilesDependencyInjection
{
    public static IServiceCollection AddFilesServices(this IServiceCollection services)
    {
        services.AddSingleton<IFileTypeDetector, FileTypeDetector>();
        return services;
    }
}
