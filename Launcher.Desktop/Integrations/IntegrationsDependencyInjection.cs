using Launcher.Desktop.Integrations.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Launcher.Desktop.Integrations;

public static class IntegrationsDependencyInjection
{
    public static IServiceCollection AddIntegrationsServices(this IServiceCollection services)
    {
        services.AddSingleton<IDiscordService, DiscordService>();

        return services;
    }
}