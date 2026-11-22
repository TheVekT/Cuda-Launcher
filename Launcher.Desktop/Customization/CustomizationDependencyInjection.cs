using Launcher.Desktop.Customization.Abstractions;
using Launcher.Desktop.Customization.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Launcher.Desktop.Customization;

public static class CustomizationDependencyInjection
{
    public static IServiceCollection AddCustomizationServices(this IServiceCollection services)
    {
        services.AddSingleton<IXamlSecurityValidator, XamlSecurityValidator>();
        services.AddSingleton<IThemeProvider, ThemeProvider>();
        services.AddSingleton<IIconPackProvider, IconPackProvider>();
        return services;
    }
}