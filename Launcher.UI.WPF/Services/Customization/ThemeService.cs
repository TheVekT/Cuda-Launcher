using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Markup;
using CommunityToolkit.Mvvm.Messaging;
using Launcher.Desktop.Customization.Abstractions;
using Launcher.Desktop.Customization.Models;
using Launcher.Desktop.Customization.Security;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Services.Customization.Abstractions;

namespace Launcher.UI.WPF.Services.Customization;

public class ThemeService(IThemeProvider themeProvider, IXamlSecurityValidator xamlValidator) : IThemeService
{
    private List<ThemeModel> _availableThemes = [];
    private ThemeModel? _currentTheme;

    private ResourceDictionary? _themeSlot;
    private ResourceDictionary? _brushesSlot;
    private ResourceDictionary? _themeIconsSlot;
    private ResourceDictionary? _iconPackSlot;

    public ThemeModel? CurrentTheme => _currentTheme;

    public ThemeModel? GetThemeByFileName(string fileName)
    {
        return themeProvider.GetThemeByFileName(fileName)
               ?? _availableThemes.FirstOrDefault(t => t.ZipPath.Equals(fileName, StringComparison.OrdinalIgnoreCase));
    }

    public async Task ImportTheme(string themeFilePath)
    {
        if (string.IsNullOrEmpty(themeFilePath) || !File.Exists(themeFilePath)) return;

        await themeProvider.ImportThemeAsync(themeFilePath);
        WeakReferenceMessenger.Default.Send(new ThemeImportedMessage());
    }

    public List<ThemeModel> ReloadThemes()
    {
        _availableThemes = themeProvider.GetAllThemes();
        return _availableThemes;
    }

    public void ChangeTheme(string themeFileName)
    {
        if (string.IsNullOrEmpty(themeFileName)) return;

        var theme = GetThemeByFileName(themeFileName);
        if (theme == null || !File.Exists(theme.XamlPath))
        {
            theme = themeProvider.ExtractAndProcessTheme(themeFileName);
        }

        if (theme == null || !File.Exists(theme.XamlPath)) return;

        if (!theme.IsValid)
        {
            MessageBox.Show($"Theme '{theme.Name}' failed security validation: {theme.ValidationError}");
            return;
        }

        try
        {
            var newThemeDict = LoadValidatedDictionary(theme.XamlPath);
            if (newThemeDict == null)
            {
                theme.IsValid = false;
                theme.ValidationError ??= "Theme XAML failed security validation.";
                MessageBox.Show($"Theme '{theme.Name}' failed security validation: {theme.ValidationError}");
                return;
            }

            ResourceDictionary? newThemeIconsDict = null;
            string? themeDir = Path.GetDirectoryName(theme.XamlPath);
            if (!string.IsNullOrEmpty(themeDir))
            {
                string themeIconsPath = Path.Combine(themeDir, "Icons.xaml");
                if (File.Exists(themeIconsPath))
                {
                    newThemeIconsDict = LoadValidatedDictionary(themeIconsPath);
                }
            }

            ApplySlotsOnUiThread(newThemeDict, newThemeIconsDict);

            _currentTheme = theme;
            WeakReferenceMessenger.Default.Send(new ThemeChangedMessage(themeFileName));
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to apply theme: {ex.Message}");
        }
    }

    /// <summary>
    /// Applies or clears the external icon pack slot (Step 2C).
    /// </summary>
    public void SetIconPackSlot(ResourceDictionary? iconPackDict)
    {
        var dispatcher = Application.Current.Dispatcher;
        if (dispatcher.CheckAccess())
        {
            ReplaceIconPackSlot(iconPackDict);
        }
        else
        {
            dispatcher.Invoke(() => ReplaceIconPackSlot(iconPackDict));
        }
    }

    private void ReplaceIconPackSlot(ResourceDictionary? iconPackDict)
    {
        var dicts = Application.Current.Resources.MergedDictionaries;
        if (_iconPackSlot != null)
        {
            dicts.Remove(_iconPackSlot);
            _iconPackSlot = null;
        }

        if (iconPackDict != null)
        {
            dicts.Add(iconPackDict);
            _iconPackSlot = iconPackDict;
        }
    }

    private ResourceDictionary? LoadValidatedDictionary(string xamlPath)
    {
        string xamlContent = File.ReadAllText(xamlPath, Encoding.UTF8);
        var validation = xamlValidator.Validate(xamlContent);
        if (!validation.IsValid)
            return null;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xamlContent));
        var parserContext = new ParserContext();
        parserContext.XmlnsDictionary.Add("", "http://schemas.microsoft.com/winfx/2006/xaml/presentation");
        parserContext.XmlnsDictionary.Add("x", "http://schemas.microsoft.com/winfx/2006/xaml");

        return (ResourceDictionary)XamlReader.Load(stream, parserContext);
    }

    private void ApplySlotsOnUiThread(ResourceDictionary? newThemeDict, ResourceDictionary? newThemeIconsDict)
    {
        var dispatcher = Application.Current.Dispatcher;
        if (dispatcher.CheckAccess())
        {
            ReplaceApplicationSlots(newThemeDict, newThemeIconsDict);
        }
        else
        {
            dispatcher.Invoke(() => ReplaceApplicationSlots(newThemeDict, newThemeIconsDict));
        }
    }

    private void ReplaceApplicationSlots(ResourceDictionary? newThemeDict, ResourceDictionary? newThemeIconsDict)
    {
        var dicts = Application.Current.Resources.MergedDictionaries;

        // Remove initial Brushes.xaml (from App.xaml) or previous BrushesSlot
        if (_brushesSlot != null)
        {
            dicts.Remove(_brushesSlot);
            _brushesSlot = null;
        }
        else
        {
            var initialBrushes = dicts.FirstOrDefault(d => d.Source != null && d.Source.OriginalString.Contains("Brushes.xaml"));
            if (initialBrushes != null)
                dicts.Remove(initialBrushes);
        }

        // Remove previous theme and icon slots
        if (_themeSlot != null)
        {
            dicts.Remove(_themeSlot);
            _themeSlot = null;
        }

        if (_themeIconsSlot != null)
        {
            dicts.Remove(_themeIconsSlot);
            _themeIconsSlot = null;
        }

        if (_iconPackSlot != null)
            dicts.Remove(_iconPackSlot);

        // Merge in deterministic slot order:
        // [Base dictionaries] -> [ThemeSlot] -> [BrushesSlot] -> [ThemeIconsSlot] -> [IconPackSlot]
        if (newThemeDict != null)
        {
            dicts.Add(newThemeDict);
            _themeSlot = newThemeDict;
        }

        var brushes = new ResourceDictionary { Source = new Uri("Resources/Styles/Brushes.xaml", UriKind.Relative) };
        dicts.Add(brushes);
        _brushesSlot = brushes;

        if (newThemeIconsDict != null)
        {
            dicts.Add(newThemeIconsDict);
            _themeIconsSlot = newThemeIconsDict;
        }

        if (_iconPackSlot != null)
            dicts.Add(_iconPackSlot);
    }
}
