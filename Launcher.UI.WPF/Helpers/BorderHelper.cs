using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Launcher.UI.WPF.Helpers;

/// <summary>
/// Dynamically clips a <see cref="Border"/>'s children to its <see cref="Border.CornerRadius"/>
/// using a frozen Geometry (RectangleGeometry for uniform corners, StreamGeometry for non-uniform corners).
/// Automatically reacts to layout resizing and runtime CornerRadius theme swaps.
/// </summary>
public static class BorderHelper
{
    private static readonly DependencyPropertyDescriptor? CornerRadiusDescriptor =
        DependencyPropertyDescriptor.FromProperty(Border.CornerRadiusProperty, typeof(Border));

    private static readonly DependencyProperty IsSubscribedToCornerRadiusProperty =
        DependencyProperty.RegisterAttached(
            "IsSubscribedToCornerRadius",
            typeof(bool),
            typeof(BorderHelper),
            new PropertyMetadata(false));

    public static readonly DependencyProperty ClipToCornerRadiusProperty =
        DependencyProperty.RegisterAttached(
            "ClipToCornerRadius",
            typeof(bool),
            typeof(BorderHelper),
            new PropertyMetadata(false, OnClipToCornerRadiusChanged));

    public static bool GetClipToCornerRadius(DependencyObject obj) =>
        (bool)obj.GetValue(ClipToCornerRadiusProperty);

    public static void SetClipToCornerRadius(DependencyObject obj, bool value) =>
        obj.SetValue(ClipToCornerRadiusProperty, value);

    private static void OnClipToCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Border border)
            return;

        border.Loaded -= OnBorderLoaded;
        border.Unloaded -= OnBorderUnloaded;
        border.SizeChanged -= OnBorderSizeChanged;
        UnsubscribeCornerRadius(border);

        if ((bool)e.NewValue)
        {
            border.Loaded += OnBorderLoaded;
            border.Unloaded += OnBorderUnloaded;
            border.SizeChanged += OnBorderSizeChanged;
            if (border.IsLoaded)
            {
                SubscribeCornerRadius(border);
            }
            UpdateClip(border);
        }
        else
        {
            border.ClearValue(UIElement.ClipProperty);
        }
    }

    private static void OnBorderLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is Border border)
        {
            SubscribeCornerRadius(border);
            UpdateClip(border);
        }
    }

    private static void OnBorderUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is Border border)
        {
            UnsubscribeCornerRadius(border);
        }
    }

    private static void OnBorderSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (sender is Border border)
            UpdateClip(border);
    }

    private static void OnCornerRadiusChanged(object? sender, EventArgs e)
    {
        if (sender is Border border)
            UpdateClip(border);
    }

    private static void SubscribeCornerRadius(Border border)
    {
        if ((bool)border.GetValue(IsSubscribedToCornerRadiusProperty) || CornerRadiusDescriptor == null)
            return;

        CornerRadiusDescriptor.AddValueChanged(border, OnCornerRadiusChanged);
        border.SetValue(IsSubscribedToCornerRadiusProperty, true);
    }

    private static void UnsubscribeCornerRadius(Border border)
    {
        if (!(bool)border.GetValue(IsSubscribedToCornerRadiusProperty) || CornerRadiusDescriptor == null)
            return;

        CornerRadiusDescriptor.RemoveValueChanged(border, OnCornerRadiusChanged);
        border.SetValue(IsSubscribedToCornerRadiusProperty, false);
    }

    private static void UpdateClip(Border border)
    {
        double width = border.ActualWidth;
        double height = border.ActualHeight;
        if (width <= 0 || height <= 0 || double.IsNaN(width) || double.IsNaN(height))
            return;

        var cr = border.CornerRadius;
        double maxRadius = Math.Min(width, height) / 2.0;

        double tl = Math.Clamp(cr.TopLeft, 0, maxRadius);
        double tr = Math.Clamp(cr.TopRight, 0, maxRadius);
        double br = Math.Clamp(cr.BottomRight, 0, maxRadius);
        double bl = Math.Clamp(cr.BottomLeft, 0, maxRadius);

        Geometry clipGeometry;

        if (AreNearlyEqual(tl, tr) && AreNearlyEqual(tr, br) && AreNearlyEqual(br, bl))
        {
            var rectGeometry = new RectangleGeometry(new Rect(0, 0, width, height), tl, tl);
            if (rectGeometry.CanFreeze)
                rectGeometry.Freeze();
            clipGeometry = rectGeometry;
        }
        else
        {
            var streamGeometry = new StreamGeometry();
            using (var ctx = streamGeometry.Open())
            {
                ctx.BeginFigure(new Point(tl, 0), isFilled: true, isClosed: true);

                ctx.LineTo(new Point(width - tr, 0), isStroked: true, isSmoothJoin: false);
                if (tr > 0)
                    ctx.ArcTo(new Point(width, tr), new Size(tr, tr), 0, false, SweepDirection.Clockwise, true, false);

                ctx.LineTo(new Point(width, height - br), isStroked: true, isSmoothJoin: false);
                if (br > 0)
                    ctx.ArcTo(new Point(width - br, height), new Size(br, br), 0, false, SweepDirection.Clockwise, true, false);

                ctx.LineTo(new Point(bl, height), isStroked: true, isSmoothJoin: false);
                if (bl > 0)
                    ctx.ArcTo(new Point(0, height - bl), new Size(bl, bl), 0, false, SweepDirection.Clockwise, true, false);

                ctx.LineTo(new Point(0, tl), isStroked: true, isSmoothJoin: false);
                if (tl > 0)
                    ctx.ArcTo(new Point(tl, 0), new Size(tl, tl), 0, false, SweepDirection.Clockwise, true, false);
            }

            if (streamGeometry.CanFreeze)
                streamGeometry.Freeze();
            clipGeometry = streamGeometry;
        }

        border.Clip = clipGeometry;
    }

    private static bool AreNearlyEqual(double a, double b) => Math.Abs(a - b) < 0.001;
}
