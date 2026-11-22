using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using CommunityToolkit.Mvvm.Messaging;
using Launcher.Desktop.Customization.Abstractions;
using Launcher.Desktop.Customization.Models;
using Launcher.Desktop.Customization.Security;
using Launcher.UI.WPF.Helpers.Localization;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Models.Shell;
using Launcher.UI.WPF.Services.Customization.Abstractions;
using Launcher.UI.WPF.Services.Shell.Abstractions;

namespace Launcher.UI.WPF.Services.Customization;

public class ThemeService(
    IThemeProvider themeProvider,
    IIconPackProvider iconPackProvider,
    IXamlSecurityValidator xamlValidator,
    INotificationService notificationService) : IThemeService
{
    private static readonly string[] PreviewIconKeys =
    [
        "Icon.Play",
        "Icon.Settings",
        "Icon.Skin",
        "Icon.Folder",
        "Icon.Search",
        "Icon.Add"
    ];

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

    public async Task<bool> ImportTheme(string themeFilePath)
    {
        if (string.IsNullOrEmpty(themeFilePath) || !File.Exists(themeFilePath)) return false;

        var result = await themeProvider.ImportThemeAsync(themeFilePath);
        if (!result.IsSuccess)
        {
            notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_ImportTheme_Title),
                LocalizableText.Key(LocKey.Errors_ImportTheme_Desc, result.Error ?? "Unknown error"));
            return false;
        }

        WeakReferenceMessenger.Default.Send(new ThemeImportedMessage());
        return true;
    }

    public async Task<bool> ImportIconPackAsync(string iconPackFilePath)
    {
        if (string.IsNullOrEmpty(iconPackFilePath) || !File.Exists(iconPackFilePath)) return false;

        var result = await iconPackProvider.ImportIconPackAsync(iconPackFilePath);
        if (!result.IsSuccess)
        {
            notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_ImportIconPack_Title),
                LocalizableText.Key(LocKey.Errors_ImportIconPack_Desc, result.Error ?? "Unknown error"));
            return false;
        }

        WeakReferenceMessenger.Default.Send(new IconPackImportedMessage());
        return true;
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
            notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_ThemeValidation_Title),
                LocalizableText.Key(LocKey.Errors_ThemeValidation_Desc, theme.Name, theme.ValidationError ?? "Invalid XAML"));
            return;
        }

        try
        {
            var newThemeDict = LoadValidatedDictionary(theme.XamlPath);
            if (newThemeDict == null)
            {
                theme.IsValid = false;
                theme.ValidationError ??= "Theme XAML failed security validation.";
                notificationService.ShowError(
                    LocalizableText.Key(LocKey.Errors_ThemeValidation_Title),
                    LocalizableText.Key(LocKey.Errors_ThemeValidation_Desc, theme.Name, theme.ValidationError));
                return;
            }

            ResourceDictionary? newThemeIconsDict = null;
            string? themeDir = Path.GetDirectoryName(theme.XamlPath);
            if (!string.IsNullOrEmpty(themeDir))
            {
                string themeIconsPath = Path.Combine(themeDir, "Icons.xaml");
                if (File.Exists(themeIconsPath))
                {
                    newThemeIconsDict = LoadValidatedDictionary(themeIconsPath, isIconPack: true);
                }
            }

            ApplySlotsOnUiThread(newThemeDict, newThemeIconsDict);

            _currentTheme = theme;
            WeakReferenceMessenger.Default.Send(new ThemeChangedMessage(themeFileName));
        }
        catch (Exception ex)
        {
            notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_ThemeApply_Title),
                LocalizableText.Key(LocKey.Errors_ThemeApply_Desc, ex.Message));
        }
    }

    public Task ApplyIconPackAsync(IconPackModel iconPack)
    {
        if (iconPack == null ||
            iconPack.IsAuto ||
            iconPack.Id.Equals("auto", StringComparison.OrdinalIgnoreCase) ||
            iconPack.FilePath.Equals("auto", StringComparison.OrdinalIgnoreCase) ||
            iconPack.FilePath.Equals("theme-default", StringComparison.OrdinalIgnoreCase))
        {
            ResetIconPack();
            return Task.CompletedTask;
        }

        if (!iconPack.IsValid || string.IsNullOrEmpty(iconPack.ExtractedPath) || !File.Exists(iconPack.ExtractedPath))
        {
            notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_IconPackValidation_Title),
                LocalizableText.Key(LocKey.Errors_IconPackValidation_Desc, iconPack.Name, iconPack.ValidationError ?? "Invalid XAML"));
            return Task.CompletedTask;
        }

        try
        {
            var dict = LoadValidatedDictionary(iconPack.ExtractedPath, isIconPack: true);
            if (dict == null)
            {
                iconPack.IsValid = false;
                iconPack.ValidationError ??= "Icon pack XAML failed security validation.";
                notificationService.ShowError(
                    LocalizableText.Key(LocKey.Errors_IconPackValidation_Title),
                    LocalizableText.Key(LocKey.Errors_IconPackValidation_Desc, iconPack.Name, iconPack.ValidationError));
                return Task.CompletedTask;
            }

            SetIconPackSlot(dict);
            WeakReferenceMessenger.Default.Send(new IconPackChangedMessage(iconPack.FilePath));
        }
        catch (Exception ex)
        {
            notificationService.ShowError(
                LocalizableText.Key(LocKey.Errors_IconPackApply_Title),
                LocalizableText.Key(LocKey.Errors_IconPackApply_Desc, ex.Message));
        }

        return Task.CompletedTask;
    }

    public void ResetIconPack()
    {
        SetIconPackSlot(null);
        WeakReferenceMessenger.Default.Send(new IconPackChangedMessage("auto"));
    }

    public IReadOnlyList<Geometry> GetAutoPreviewGeometries()
    {
        var result = new List<Geometry>(PreviewIconKeys.Length);

        foreach (var key in PreviewIconKeys)
        {
            Geometry? geo = null;

            if (_themeIconsSlot != null && _themeIconsSlot.Contains(key) && _themeIconsSlot[key] is Geometry themeGeo)
            {
                geo = themeGeo;
            }
            else if (Application.Current?.Resources != null)
            {
                foreach (var dict in Application.Current.Resources.MergedDictionaries)
                {
                    if (ReferenceEquals(dict, _iconPackSlot))
                        continue;

                    var found = FindGeometryInDictionary(dict, key);
                    if (found != null)
                        geo = found;
                }
            }

            if (geo != null)
                result.Add(geo);
        }

        return result;
    }

    private static Geometry? FindGeometryInDictionary(ResourceDictionary dict, string key)
    {
        if (dict.Contains(key) && dict[key] is Geometry g)
            return g;

        Geometry? match = null;
        foreach (var merged in dict.MergedDictionaries)
        {
            var found = FindGeometryInDictionary(merged, key);
            if (found != null)
                match = found;
        }

        return match;
    }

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

    private ResourceDictionary? LoadValidatedDictionary(string xamlPath, bool isIconPack = false)
    {
        string xamlContent = File.ReadAllText(xamlPath, Encoding.UTF8);
        var validation = isIconPack
            ? xamlValidator.ValidateIconPack(xamlContent)
            : xamlValidator.Validate(xamlContent);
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
