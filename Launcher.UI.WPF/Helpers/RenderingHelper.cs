using System.Windows;
using System.Windows.Media;

namespace Launcher.UI.WPF.Helpers;

/// <summary>
/// Theme-bindable attached properties for controlling WPF bitmap scaling (e.g. NearestNeighbor for Pixel-Art)
/// and edge rendering mode.
/// </summary>
public static class RenderingHelper
{
    public static readonly DependencyProperty BitmapScalingModeProperty =
        DependencyProperty.RegisterAttached(
            "BitmapScalingMode",
            typeof(BitmapScalingMode),
            typeof(RenderingHelper),
            new PropertyMetadata(BitmapScalingMode.HighQuality, OnBitmapScalingModeChanged));

    public static BitmapScalingMode GetBitmapScalingMode(DependencyObject obj) =>
        (BitmapScalingMode)obj.GetValue(BitmapScalingModeProperty);

    public static void SetBitmapScalingMode(DependencyObject obj, BitmapScalingMode value) =>
        obj.SetValue(BitmapScalingModeProperty, value);

    public static readonly DependencyProperty EdgeModeProperty =
        DependencyProperty.RegisterAttached(
            "EdgeMode",
            typeof(EdgeMode),
            typeof(RenderingHelper),
            new PropertyMetadata(EdgeMode.Unspecified, OnEdgeModeChanged));

    public static EdgeMode GetEdgeMode(DependencyObject obj) =>
        (EdgeMode)obj.GetValue(EdgeModeProperty);

    public static void SetEdgeMode(DependencyObject obj, EdgeMode value) =>
        obj.SetValue(EdgeModeProperty, value);

    private static void OnBitmapScalingModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is BitmapScalingMode mode)
            RenderOptions.SetBitmapScalingMode(d, mode);
    }

    private static void OnEdgeModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is EdgeMode mode)
            RenderOptions.SetEdgeMode(d, mode);
    }
}
