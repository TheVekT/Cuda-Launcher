using Launcher.UI.WPF.Services.Customization.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Launcher.UI.WPF.Services.Customization;

public static class CustomizationDependencyInjection
{
    public static IServiceCollection AddUiCustomizationServices(this IServiceCollection services)
    {
        services.AddSingleton<ThemeXamlLoader>();
        services.AddSingleton<ResourceDictionarySlotManager>();
        services.AddSingleton<IIconPreviewLoader, IconPreviewLoader>();
        services.AddSingleton<ILocalizationService, LocalizationService>();
        services.AddSingleton<IThemeService, ThemeService>();

        return services;
    }
}
