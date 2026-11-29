using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using Launcher.UI.WPF.Helpers.Localization;

namespace Launcher.UI.WPF.Helpers;

public class EdgeAdornerConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (parameter is not string side) return value;
        
        if (targetType == typeof(CornerRadius) && value is FrameworkElement element)
        {
            var cr = (CornerRadius)element.FindResource("DefaultCorner");
            
            switch (side)
            {
                case "Bottom": return new CornerRadius(cr.TopLeft, cr.TopRight, 0, 0);
                case "Top":    return new CornerRadius(0, 0, cr.BottomRight, cr.BottomLeft);
                default:       return cr;
            }
        }

        if (targetType == typeof(Thickness) && value is Thickness th)
        {
            switch (side)
            {
                case "Bottom": return new Thickness(th.Left, th.Top, th.Right, 0);
                case "Top":    return new Thickness(th.Left, 0, th.Right, th.Bottom);
                default:       return th;
            }
        }

        return value;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class PercentToScaleConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double scale)
        {
            return scale * 100.0;
        }
        return 100.0;
    }
    
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double percent)
        {
            return percent / 100.0;
        }
        return 1.0;
    }
}

public class SnappingWidthConverter : IMultiValueConverter
{
    private const double CardWidth = 160.0; 
    private const double CardMarginHorizontal = 5.0 + 5.0;
    
    private const double LibraryPadding = 10.0 + 10.0;
    
    private const double ScrollerMargin = 0.0; 
    
    private const double PreviewWidth = 280.0;

    private const double GapBetweenPanels = 10.0; 
    
    private const double TotalPageMargin = 130.0 + 130.0; 
    
    private const double StaticContentWidth = PreviewWidth + GapBetweenPanels + TotalPageMargin;
    
    private const int MinCards = 3;
    private const int MaxCards = 6;

    private static readonly double ItemTotalWidth = Math.Ceiling(CardWidth + CardMarginHorizontal);

    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        
        if (values.Length >= 2 && values[0] is double pageTotalWidth)
        {
            double borderOverhead = 0;
            if (values[1] is Thickness border)
                borderOverhead = border.Left + border.Right;
            
            double libraryInternalOverhead = borderOverhead + LibraryPadding + ScrollerMargin;
            
            double availableForLibrary = pageTotalWidth - StaticContentWidth;
            
            double usableWidth = availableForLibrary - libraryInternalOverhead;

            if (usableWidth <= 0) 
                return (MinCards * ItemTotalWidth) + libraryInternalOverhead;
            
            int cardsThatCanFit = (int)Math.Floor((usableWidth + 0.01) / ItemTotalWidth);
            
            if (cardsThatCanFit < MinCards) cardsThatCanFit = MinCards;
            if (cardsThatCanFit > MaxCards) cardsThatCanFit = MaxCards;
            
            double snappedContentWidth = cardsThatCanFit * ItemTotalWidth;
            
            return snappedContentWidth + libraryInternalOverhead;
        }

        return 0.0;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class StringFormatConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2 || !(values[0] is string formatString))
            return DependencyProperty.UnsetValue;
        
        string format = formatString;
        
        var value = values[1] != DependencyProperty.UnsetValue ? values[1] : null;

        if (value == null) return format;
        try
        {
            return string.Format(culture, format, value);
        }
        catch
        {
            return format;
        }
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class InverseBooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool boolValue)
        {
            return boolValue ? Visibility.Collapsed : Visibility.Visible;
        }
        return Visibility.Visible;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class NotNullToVisibilityConverter : IValueConverter
{

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool isNotNull = value != null;

        if (targetType == typeof(Visibility))
        {
            if (isNotNull)
                return Visibility.Visible;

            return Visibility.Collapsed;
        }

        return isNotNull;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class TypeMatchConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value == null || parameter == null) return false;
        return value.GetType().Name == parameter.ToString();
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) 
        => throw new NotImplementedException();
}

public class EnumToBooleanConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value == null || parameter == null) return false;
        
        var checkValue = value.ToString();
        var targetValue = parameter.ToString();
        
        return checkValue != null && checkValue.Equals(targetValue, StringComparison.InvariantCultureIgnoreCase);
    }
    
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value == null || parameter == null) return Binding.DoNothing;
        
        var useValue = (bool)value;
        var targetValue = parameter.ToString()!;
        
        if (useValue)
            return Enum.Parse(targetType, targetValue); 
        
        return Binding.DoNothing;
    }
}

public class TimeAgoConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        var loc = values.OfType<LocalizationProxy>().FirstOrDefault()
                  ?? LocalizationProxy.DesignTimeFallback;

        if (values.Length == 0 || values[0] is not DateTime date || date == DateTime.MinValue)
            return loc[LocKey.VersionElement_LastPlayed_Never];

        var timeSpan = DateTime.Now - date;
        
        // less than a minute
        if (timeSpan.TotalSeconds < 60)
            return loc[LocKey.VersionElement_LastPlayed_JustNow];

        // less than an hour (minutes)
        if (timeSpan.TotalMinutes < 60)
            return string.Format(loc[LocKey.VersionElement_LastPlayed_XMinsAgo], timeSpan.Minutes);

        // less than a day (hours)
        if (timeSpan.TotalHours < 24)
            return string.Format(loc[LocKey.VersionElement_LastPlayed_XHoursAgo], timeSpan.Hours);

        switch (timeSpan.TotalDays)
        {
            case < 2:
                return loc[LocKey.VersionElement_LastPlayed_1DayAgo];
            case < 30:
                return string.Format(loc[LocKey.VersionElement_LastPlayed_XDaysAgo], timeSpan.Days);
            case < 365:
            {
                var months = (int)(timeSpan.TotalDays / 30);
                return months <= 1
                    ? loc[LocKey.VersionElement_LastPlayed_1MonthAgo]
                    : string.Format(loc[LocKey.VersionElement_LastPlayed_XMonthsAgo], months);
            }
            // More than a year
            // If just over a year
            // less than 2 years
            case < 730:
                return loc[LocKey.VersionElement_LastPlayed_OverYearAgo];
            default:
            {
                // if more than 2 years, show the number of years
                var years = (int)(timeSpan.TotalDays / 365);
                return string.Format(loc[LocKey.VersionElement_LastPlayed_XYearsAgo], years);
            }
        }
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class EnumFlagToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is Enum currentMask && parameter is Enum targetFlag)
        {
            return currentMask.HasFlag(targetFlag) 
                ? Visibility.Visible 
                : Visibility.Collapsed;
        }

        return Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class EqualConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value == null || parameter == null) return Invert;
        bool equals = value.ToString()!.Equals(parameter.ToString(), StringComparison.OrdinalIgnoreCase);
        return Invert ? !equals : equals;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) 
        => throw new NotImplementedException();
}

public class ImagePathConverter : IValueConverter
{
    private static readonly string DefaultIconsDirectory =
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Icons");

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var iconsDir = parameter is string customBaseDir && !string.IsNullOrWhiteSpace(customBaseDir)
            ? customBaseDir
            : DefaultIconsDirectory;

        string? resolvedPath = null;
        if (value is string fileName && !string.IsNullOrWhiteSpace(fileName))
        {
            try
            {
                string candidatePath = Path.IsPathRooted(fileName)
                    ? fileName
                    : Path.Combine(iconsDir, fileName);

                if (File.Exists(candidatePath) && new FileInfo(candidatePath).Length > 0)
                {
                    resolvedPath = candidatePath;
                }
            }
            catch
            {
                resolvedPath = null;
            }
        }

        // Direct Image.Source bindings expect an ImageSource; decode safely with fallback to logo.png.
        if (targetType == typeof(ImageSource))
        {
            return CachedImageHelper.DecodeFrozenThumbnail(resolvedPath);
        }

        if (resolvedPath != null)
        {
            return resolvedPath;
        }

        // Guarantee a valid fallback ImageSource (logo.png) instead of null.
        var fallbackImage = CachedImageHelper.GetFallbackIcon();
        if (fallbackImage != null && targetType != typeof(string))
        {
            return fallbackImage;
        }

        var defaultIconPath = Path.Combine(iconsDir, "logo.png");
        return File.Exists(defaultIconPath) ? defaultIconPath : fallbackImage;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotImplementedException();
}

