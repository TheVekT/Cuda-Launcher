using System.Windows;
using System.Windows.Controls;

namespace Launcher.UI.WPF.Views.Settings;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
    }

    private void OnTabChecked(object sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton radio)
            return;

        if (ReferenceEquals(radio, TabGame))
            EnsureTabLoaded(GameTabHost, "GameTabTemplate");
        else if (ReferenceEquals(radio, TabLanguage))
            EnsureTabLoaded(LanguageTabHost, "LanguageTabTemplate");
        else if (ReferenceEquals(radio, TabTheme))
            EnsureTabLoaded(ThemeTabHost, "ThemeTabTemplate");
        else if (ReferenceEquals(radio, TabAbout))
            EnsureTabLoaded(AboutTabHost, "AboutTabTemplate");
    }

    private void EnsureTabLoaded(Border host, string templateKey)
    {
        if (host.Child == null && Resources[templateKey] is DataTemplate template)
        {
            host.Child = template.LoadContent() as UIElement;
        }
    }
}
