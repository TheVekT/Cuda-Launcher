using Launcher.Engine.Game.Abstractions;
using Launcher.Engine.Game.Validation;
using Microsoft.Extensions.DependencyInjection;

namespace Launcher.Engine.Game;

public static class GameDependencyInjection
{
    public static IServiceCollection AddGameServices(this IServiceCollection services)
    {
        services.AddSingleton<IJavaPathResolver, JavaPathResolver>();
        services.AddSingleton<JvmArgumentsValidator>();
        services.AddSingleton<IJvmValidationService, JvmValidationService>();
        services.AddSingleton<IGameVersionService, GameVersionService>();
        services.AddSingleton<IGameSessionManager, GameSessionManager>();
        services.AddSingleton<ILaunchService, LaunchService>();
        
        return services;
    }
}