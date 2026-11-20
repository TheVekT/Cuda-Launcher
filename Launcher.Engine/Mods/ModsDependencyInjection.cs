using Launcher.Engine.Mods.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Launcher.Engine.Mods;

public static class ModsDependencyInjection
{
    public static IServiceCollection AddModsServices(this IServiceCollection services)
    {
        services.AddSingleton<IModrinthService, ModrinthService>();

        return services;
    }
}