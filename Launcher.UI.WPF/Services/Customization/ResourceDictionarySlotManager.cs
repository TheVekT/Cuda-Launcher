using System.Windows;
using System.Windows.Media;

namespace Launcher.UI.WPF.Services.Customization;

/// <summary>
/// Manages dynamic MergedDictionaries slots on Application.Current.Resources with
/// detach-before-load isolation (preventing cross-theme BasedOn leaks), atomic rollback,
/// and preservation of theme-defined custom *Brush overrides.
/// </summary>
public sealed class ResourceDictionarySlotManager
{
    private static readonly Uri BrushesDictionaryUri = new(
        $"pack://application:,,,/{typeof(App).Assembly.GetName().Name};component/Resources/Styles/Brushes.xaml",
        UriKind.Absolute);

    private static readonly Uri EffectsDictionaryUri = new(
        $"pack://application:,,,/{typeof(App).Assembly.GetName().Name};component/Resources/Styles/Effects.xaml",
        UriKind.Absolute);

    private ResourceDictionary? _themeSlot;
    private ResourceDictionary? _typographyAliasSlot;
    private ResourceDictionary? _brushesSlot;
    private ResourceDictionary? _effectsSlot;
    private ResourceDictionary? _themeIconsSlot;
    private ResourceDictionary? _iconPackSlot;

    public ResourceDictionary? ThemeIconsSlot => _themeIconsSlot;
    public ResourceDictionary? IconPackSlot => _iconPackSlot;

    /// <summary>
    /// Detaches the active theme slot before executing <paramref name="loadAction"/> so that
    /// StaticResource / BasedOn lookups resolve exclusively against built-in base dictionaries.
    /// Atomically rolls back to the previous theme slots if loading or applying fails.
    /// </summary>
    public T ExecuteThemeSwap<T>(Func<T> loadAction, Func<T, (bool ShouldApply, ResourceDictionary? ThemeDict, ResourceDictionary? ThemeIconsDict)> extractDictionaries)
    {
        return RunOnUiThread(() =>
        {
            var dicts = Application.Current.Resources.MergedDictionaries;

            var prevTheme = _themeSlot;
            var prevTypographyAlias = _typographyAliasSlot;
            var prevBrushes = _brushesSlot ?? dicts.FirstOrDefault(d => d.Source != null && d.Source.OriginalString.Contains("Brushes.xaml", StringComparison.OrdinalIgnoreCase));
            var prevEffects = _effectsSlot ?? dicts.FirstOrDefault(d => d.Source != null && d.Source.OriginalString.Contains("Effects.xaml", StringComparison.OrdinalIgnoreCase));
            var prevThemeIcons = _themeIconsSlot;
            var prevIconPack = _iconPackSlot;

            // Temporarily detach active theme slots so incoming BasedOn="{StaticResource ...}" never chains onto the previous theme.
            RemoveIfPresent(dicts, prevIconPack);
            RemoveIfPresent(dicts, prevThemeIcons);
            RemoveIfPresent(dicts, prevEffects);
            RemoveIfPresent(dicts, prevBrushes);
            RemoveIfPresent(dicts, prevTypographyAlias);
            RemoveIfPresent(dicts, prevTheme);

            // Re-attach baseline brushes & effects while loading in case a StaticResource references them.
            var baselineBrushes = new ResourceDictionary { Source = BrushesDictionaryUri };
            var baselineEffects = new ResourceDictionary { Source = EffectsDictionaryUri };
            dicts.Add(baselineBrushes);
            dicts.Add(baselineEffects);

            try
            {
                var result = loadAction();
                var (shouldApply, newThemeDict, newThemeIconsDict) = extractDictionaries(result);

                dicts.Remove(baselineEffects);
                dicts.Remove(baselineBrushes);

                if (!shouldApply)
                {
                    RestorePreviousSlots(dicts, prevTheme, prevTypographyAlias, prevBrushes, prevEffects, prevThemeIcons, prevIconPack);
                    return result;
                }

                ApplyThemeSlots(dicts, newThemeDict, newThemeIconsDict, prevIconPack);
                return result;
            }
            catch
            {
                RemoveIfPresent(dicts, baselineEffects);
                RemoveIfPresent(dicts, baselineBrushes);
                RestorePreviousSlots(dicts, prevTheme, prevTypographyAlias, prevBrushes, prevEffects, prevThemeIcons, prevIconPack);
                throw;
            }
        });
    }

    public void SetIconPackSlot(ResourceDictionary? iconPackDict)
    {
        RunOnUiThread(() =>
        {
            var dicts = Application.Current.Resources.MergedDictionaries;
            RemoveIfPresent(dicts, _iconPackSlot);
            _iconPackSlot = null;

            if (iconPackDict != null)
            {
                dicts.Add(iconPackDict);
                _iconPackSlot = iconPackDict;
            }
        });
    }

    public object? FindEffectiveAutoIcon(string key)
    {
        if (_themeIconsSlot != null && _themeIconsSlot.Contains(key) && IsRenderableIcon(_themeIconsSlot[key]))
            return _themeIconsSlot[key];

        if (Application.Current?.Resources == null)
            return null;

        object? match = null;
        foreach (var dict in Application.Current.Resources.MergedDictionaries)
        {
            if (ReferenceEquals(dict, _iconPackSlot))
                continue;

            var found = FindIconInDictionary(dict, key);
            if (found != null)
                match = found;
        }

        return match;
    }

    private void ApplyThemeSlots(
        ICollection<ResourceDictionary> dicts,
        ResourceDictionary? newThemeDict,
        ResourceDictionary? newThemeIconsDict,
        ResourceDictionary? activeIconPack)
    {
        if (newThemeDict != null)
        {
            dicts.Add(newThemeDict);
        }
        _themeSlot = newThemeDict;

        // Backwards compatibility aliases for legacy themes:
        // 1. GlobalFont -> BodyFontFamily / HeadingFontFamily
        // 2. OverlayBackgroundPrimary -> SurfacePopup (for ContextMenu when theme omits SurfacePopup)
        ResourceDictionary? compatAlias = null;
        if (newThemeDict != null)
        {
            if (newThemeDict.Contains("GlobalFont"))
            {
                var globalFont = newThemeDict["GlobalFont"];
                if (!newThemeDict.Contains("BodyFontFamily"))
                {
                    compatAlias ??= new ResourceDictionary();
                    compatAlias["BodyFontFamily"] = globalFont;
                }
                if (!newThemeDict.Contains("HeadingFontFamily"))
                {
                    compatAlias ??= new ResourceDictionary();
                    compatAlias["HeadingFontFamily"] = globalFont;
                }
            }

            if (newThemeDict.Contains("OverlayBackgroundPrimary") &&
                !newThemeDict.Contains("SurfacePopup") &&
                !newThemeDict.Contains("SurfacePopupBrush"))
            {
                compatAlias ??= new ResourceDictionary();
                compatAlias["SurfacePopup"] = newThemeDict["OverlayBackgroundPrimary"];
            }

            if (compatAlias != null)
            {
                dicts.Add(compatAlias);
            }
        }
        _typographyAliasSlot = compatAlias;

        // Instantiate Brushes.xaml so overridden <Color> tokens update their SolidColorBrush,
        // while preserving any explicit *Brush (e.g. LinearGradientBrush) defined in Theme.xaml.
        var brushes = new ResourceDictionary { Source = BrushesDictionaryUri };
        if (newThemeDict != null)
        {
            foreach (var key in newThemeDict.Keys)
            {
                if (brushes.Contains(key))
                    brushes.Remove(key);
            }
        }

        dicts.Add(brushes);
        _brushesSlot = brushes;

        // Instantiate Effects.xaml so overridden DefaultShadow* tokens update drop shadows,
        // while preserving any explicit *Effect defined in Theme.xaml.
        var effects = new ResourceDictionary { Source = EffectsDictionaryUri };
        if (newThemeDict != null)
        {
            foreach (var key in newThemeDict.Keys)
            {
                if (effects.Contains(key))
                    effects.Remove(key);
            }
        }

        dicts.Add(effects);
        _effectsSlot = effects;

        if (newThemeIconsDict != null)
        {
            dicts.Add(newThemeIconsDict);
        }
        _themeIconsSlot = newThemeIconsDict;

        if (activeIconPack != null)
        {
            dicts.Add(activeIconPack);
        }
        _iconPackSlot = activeIconPack;
    }

    private void RestorePreviousSlots(
        ICollection<ResourceDictionary> dicts,
        ResourceDictionary? prevTheme,
        ResourceDictionary? prevTypographyAlias,
        ResourceDictionary? prevBrushes,
        ResourceDictionary? prevEffects,
        ResourceDictionary? prevThemeIcons,
        ResourceDictionary? prevIconPack)
    {
        if (prevTheme != null) dicts.Add(prevTheme);
        if (prevTypographyAlias != null) dicts.Add(prevTypographyAlias);
        if (prevBrushes != null) dicts.Add(prevBrushes);
        if (prevEffects != null) dicts.Add(prevEffects);
        if (prevThemeIcons != null) dicts.Add(prevThemeIcons);
        if (prevIconPack != null) dicts.Add(prevIconPack);

        _themeSlot = prevTheme;
        _typographyAliasSlot = prevTypographyAlias;
        _brushesSlot = prevBrushes;
        _effectsSlot = prevEffects;
        _themeIconsSlot = prevThemeIcons;
        _iconPackSlot = prevIconPack;
    }

    private static void RemoveIfPresent(ICollection<ResourceDictionary> dicts, ResourceDictionary? dict)
    {
        if (dict != null && dicts.Contains(dict))
            dicts.Remove(dict);
    }

    private static bool IsRenderableIcon(object? value) =>
        value is Geometry or Drawing or ImageSource;

    private static object? FindIconInDictionary(ResourceDictionary dict, string key)
    {
        if (dict.Contains(key) && IsRenderableIcon(dict[key]))
            return dict[key];

        object? match = null;
        foreach (var merged in dict.MergedDictionaries)
        {
            var found = FindIconInDictionary(merged, key);
            if (found != null)
                match = found;
        }

        return match;
    }

    private static T RunOnUiThread<T>(Func<T> func)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null || dispatcher.CheckAccess())
            return func();

        return dispatcher.Invoke(func);
    }

    private static void RunOnUiThread(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null || dispatcher.CheckAccess())
        {
            action();
            return;
        }

        dispatcher.Invoke(action);
    }
}
