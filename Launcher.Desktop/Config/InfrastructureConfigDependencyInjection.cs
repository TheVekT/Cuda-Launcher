using Launcher.Desktop.Config.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Launcher.Desktop.Config;

public static class InfrastructureConfigDependencyInjection
{
    public static IServiceCollection AddInfrastructureConfigServices(this IServiceCollection services)
    {
        services.AddSingleton<ISettingsService, SettingsService>();
        return services;
    }
}
