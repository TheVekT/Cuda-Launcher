using Launcher.Desktop.Updates.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Launcher.Desktop.Updates;

public static class UpdatesDependencyInjection
{
    public static IServiceCollection AddUpdatesServices(
        this IServiceCollection services,
        string repositoryOwner,
        string repositoryName)
    {
        services.AddSingleton<IUpdateCheckerService>(sp => 
            new GitHubUpdateCheckerService(
                sp.GetRequiredService<HttpClient>(),
                repositoryOwner,
                repositoryName));
        services.AddSingleton<IUpdateLauncherService, UpdateLauncherService>();
        services.AddSingleton<IAppVersionProvider, AppVersionProvider>();

        return services;
    }
}