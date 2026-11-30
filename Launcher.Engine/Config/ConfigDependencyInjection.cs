using Launcher.Engine.Config.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Launcher.Engine.Config;

public static class ConfigDependencyInjection
{
    public static IServiceCollection AddConfigServices(this IServiceCollection services)
    {
        services.AddSingleton<ILauncherPathsService, LauncherPathsService>();
        
        return services;
    }
}