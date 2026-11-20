using Launcher.Engine.Instances.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Launcher.Engine.Instances;

public static class InstancesDependencyInjection
{
    public static IServiceCollection AddInstancesServices(this IServiceCollection services)
    {
        services.AddSingleton<IInstanceFileSystemService, InstanceFileSystemService>();
        services.AddSingleton<IInstanceService, InstanceService>();
        services.AddSingleton<IInstanceBackupService, InstanceBackupService>();
        
        return services;
    }
}