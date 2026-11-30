using Launcher.Engine.System.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Launcher.Engine.System;

public static class SystemDependencyInjection
{
    public static IServiceCollection AddSystemServices(this IServiceCollection services)
    {
        services.AddSingleton<ISymlinkService, SymlinkService>();
        services.AddSingleton<ISysInfoService, SysInfoService>();
        services.AddSingleton<IConnectivityService, ConnectivityService>();

        return services;
    }
}