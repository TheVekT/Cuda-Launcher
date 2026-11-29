using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Launcher.UI.WPF.Helpers.Enums;

namespace Launcher.UI.WPF.Controls;

/// <summary>
/// Lightweight GPU-accelerated screen transition container supporting None, Fade, and directional
/// SlideHorizontal transitions without VisualBrush snapshots or view recreation.
/// Triggers transitions automatically when Content, TransitionKey, or ActiveIndex changes.
/// </summary>
public class TransitioningContentControl : ContentControl
{
    private ContentPresenter? _contentHost;
    private TranslateTransform? _translateTransform;
    private int _transitionVersion;

    public static readonly DependencyProperty TransitionModeProperty =
        DependencyProperty.Register(
            nameof(TransitionMode),
            typeof(TransitionMode),
            typeof(TransitioningContentControl),
            new PropertyMetadata(TransitionMode.Fade));

    public TransitionMode TransitionMode
    {
        get => (TransitionMode)GetValue(TransitionModeProperty);
        set => SetValue(TransitionModeProperty, value);
    }

    public static readonly DependencyProperty TransitionDurationProperty =
        DependencyProperty.Register(
            nameof(TransitionDuration),
            typeof(Duration),
            typeof(TransitioningContentControl),
            new PropertyMetadata(new Duration(TimeSpan.FromMilliseconds(180))));

    public Duration TransitionDuration
    {
        get => (Duration)GetValue(TransitionDurationProperty);
        set => SetValue(TransitionDurationProperty, value);
    }

    public static readonly DependencyProperty SlideOffsetProperty =
        DependencyProperty.Register(
            nameof(SlideOffset),
            typeof(double),
            typeof(TransitioningContentControl),
            new PropertyMetadata(24.0));

    public double SlideOffset
    {
        get => (double)GetValue(SlideOffsetProperty);
        set => SetValue(SlideOffsetProperty, value);
    }

    public static readonly DependencyProperty TransitionKeyProperty =
        DependencyProperty.Register(
            nameof(TransitionKey),
            typeof(object),
            typeof(TransitioningContentControl),
            new PropertyMetadata(null, OnTransitionKeyChanged));

    public object? TransitionKey
    {
        get => GetValue(TransitionKeyProperty);
        set => SetValue(TransitionKeyProperty, value);
    }

    public static readonly DependencyProperty ActiveIndexProperty =
        DependencyProperty.Register(
            nameof(ActiveIndex),
            typeof(int),
            typeof(TransitioningContentControl),
            new PropertyMetadata(0, OnActiveIndexChanged));

    public int ActiveIndex
    {
        get => (int)GetValue(ActiveIndexProperty);
        set => SetValue(ActiveIndexProperty, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _contentHost = GetTemplateChild("PART_ContentHost") as ContentPresenter;
        EnsureTransform();
    }

    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);
        if (IsLoaded && oldContent != null && !ReferenceEquals(oldContent, newContent))
        {
            PlayTransition(direction: 1);
        }
    }

    private static void OnTransitionKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TransitioningContentControl control && control.IsLoaded && e.OldValue != null && !Equals(e.OldValue, e.NewValue))
        {
            int direction = ComputeKeyDirection(e.OldValue, e.NewValue);
            control.PlayTransition(direction);
        }
    }

    private static void OnActiveIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TransitioningContentControl control)
        {
            int oldIdx = (int)e.OldValue;
            int newIdx = (int)e.NewValue;

            if (control.IsLoaded && oldIdx != newIdx)
            {
                control.PlayTransition(newIdx > oldIdx ? 1 : -1);
            }
        }
    }

    private void EnsureTransform()
    {
        FrameworkElement target = (FrameworkElement?)_contentHost ?? this;
        if (target.RenderTransform is TranslateTransform existing)
        {
            _translateTransform = existing;
        }
        else
        {
            _translateTransform = new TranslateTransform(0, 0);
            target.RenderTransform = _translateTransform;
        }
    }

    public void PlayTransition(int direction = 1)
    {
        FrameworkElement target = (FrameworkElement?)_contentHost ?? this;
        EnsureTransform();
        int version = ++_transitionVersion;

        target.BeginAnimation(OpacityProperty, null);
        _translateTransform?.BeginAnimation(TranslateTransform.XProperty, null);

        if (TransitionMode == TransitionMode.None ||
            !TransitionDuration.HasTimeSpan ||
            TransitionDuration.TimeSpan <= TimeSpan.Zero)
        {
            target.Opacity = 1.0;
            if (_translateTransform != null)
                _translateTransform.X = 0;
            return;
        }

        // Synchronously apply initial hidden state so the first heavy Measure/Arrange completes
        // without a 1-frame flash, then start the GPU animation once layout is ready.
        double startX = TransitionMode == TransitionMode.SlideHorizontal
            ? (direction >= 0 ? SlideOffset : -SlideOffset)
            : 0.0;

        target.Opacity = 0.0;
        if (_translateTransform != null)
            _translateTransform.X = startX;

        _ = Dispatcher.InvokeAsync(() =>
        {
            if (version != _transitionVersion)
                return;

            var duration = TransitionDuration;
            var easing = new CubicEase { EasingMode = EasingMode.EaseOut };

            var fadeAnim = new DoubleAnimation(0.0, 1.0, duration) { EasingFunction = easing };
            target.BeginAnimation(OpacityProperty, fadeAnim);

            if (TransitionMode == TransitionMode.SlideHorizontal && _translateTransform != null)
            {
                var slideAnim = new DoubleAnimation(startX, 0.0, duration) { EasingFunction = easing };
                _translateTransform.BeginAnimation(TranslateTransform.XProperty, slideAnim);
            }
            else if (_translateTransform != null)
            {
                _translateTransform.X = 0;
            }
        }, DispatcherPriority.Loaded);
    }

    private static int ComputeKeyDirection(object oldKey, object newKey)
    {
        int oldRank = GetViewRank(oldKey);
        int newRank = GetViewRank(newKey);
        if (oldRank >= 0 && newRank >= 0 && oldRank != newRank)
            return newRank > oldRank ? 1 : -1;

        return 1;
    }

    private static int GetViewRank(object key)
    {
        string typeName = key.GetType().Name;
        if (typeName.StartsWith("Play", StringComparison.OrdinalIgnoreCase)) return 0;
        if (typeName.StartsWith("Installations", StringComparison.OrdinalIgnoreCase)) return 1;
        if (typeName.StartsWith("Skins", StringComparison.OrdinalIgnoreCase)) return 2;
        return -1;
    }
}
