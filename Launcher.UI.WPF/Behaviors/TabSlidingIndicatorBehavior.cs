using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Launcher.UI.WPF.Behaviors;

/// <summary>
/// Universal sliding selection indicator behavior for any Panel hosting RadioButtons
/// or Selector hosting ListBoxItems. Smoothly interpolates X, Y, Width, and Height
/// of a sibling indicator element and tracks child layout changes (localization,
/// font swaps, FlexPanel redistribution) without coupling to specific views or themes.
/// </summary>
public static class TabSlidingIndicatorBehavior
{
    private sealed class IndicatorState
    {
        public bool IsAttached;
        public bool IsLayoutSubscribed;
        public bool HasSnappedInitialPosition;
        public WeakReference<FrameworkElement>? LastActiveItem;
        public Rect LastTargetRect = Rect.Empty;
        public EventHandler? LayoutUpdatedHandler;
    }

    private static readonly DependencyProperty StateProperty =
        DependencyProperty.RegisterAttached(
            "State",
            typeof(IndicatorState),
            typeof(TabSlidingIndicatorBehavior),
            new PropertyMetadata(null));

    public static readonly DependencyProperty IndicatorElementProperty =
        DependencyProperty.RegisterAttached(
            "IndicatorElement",
            typeof(FrameworkElement),
            typeof(TabSlidingIndicatorBehavior),
            new PropertyMetadata(null, OnBehaviorPropertyChanged));

    public static FrameworkElement? GetIndicatorElement(DependencyObject obj) =>
        (FrameworkElement?)obj.GetValue(IndicatorElementProperty);

    public static void SetIndicatorElement(DependencyObject obj, FrameworkElement? value) =>
        obj.SetValue(IndicatorElementProperty, value);

    public static readonly DependencyProperty DurationProperty =
        DependencyProperty.RegisterAttached(
            "Duration",
            typeof(Duration),
            typeof(TabSlidingIndicatorBehavior),
            new PropertyMetadata(new Duration(TimeSpan.FromMilliseconds(220))));

    public static Duration GetDuration(DependencyObject obj) =>
        (Duration)obj.GetValue(DurationProperty);

    public static void SetDuration(DependencyObject obj, Duration value) =>
        obj.SetValue(DurationProperty, value);

    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsEnabled",
            typeof(bool),
            typeof(TabSlidingIndicatorBehavior),
            new PropertyMetadata(true, OnBehaviorPropertyChanged));

    public static bool GetIsEnabled(DependencyObject obj) =>
        (bool)obj.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(DependencyObject obj, bool value) =>
        obj.SetValue(IsEnabledProperty, value);

    private static IndicatorState GetOrCreateState(FrameworkElement container)
    {
        if (container.GetValue(StateProperty) is IndicatorState existing)
            return existing;

        var created = new IndicatorState();
        container.SetValue(StateProperty, created);
        return created;
    }

    private static void OnBehaviorPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement container)
            return;

        Detach(container);

        var indicator = GetIndicatorElement(container);
        if (indicator != null && GetIsEnabled(container))
        {
            Attach(container);
            if (container.IsLoaded)
            {
                SubscribeLayoutUpdated(container, GetOrCreateState(container));
                ScheduleUpdate(container, animate: false);
            }
        }
    }

    private static void Attach(FrameworkElement container)
    {
        var state = GetOrCreateState(container);
        if (state.IsAttached)
            return;

        state.IsAttached = true;
        state.HasSnappedInitialPosition = false;
        state.LastActiveItem = null;
        state.LastTargetRect = Rect.Empty;
        state.LayoutUpdatedHandler = (_, _) => OnContainerLayoutUpdated(container, state);

        container.Loaded += OnContainerLoaded;
        container.Unloaded += OnContainerUnloaded;
        container.SizeChanged += OnContainerSizeChanged;
        container.AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(OnChildChecked));
        container.AddHandler(Selector.SelectionChangedEvent, new SelectionChangedEventHandler(OnSelectorSelectionChanged));

        var indicator = GetIndicatorElement(container);
        if (indicator != null)
        {
            EnforceIndicatorAlignment(indicator);
        }
    }

    private static void EnforceIndicatorAlignment(FrameworkElement indicator)
    {
        indicator.HorizontalAlignment = HorizontalAlignment.Left;
        indicator.VerticalAlignment = VerticalAlignment.Top;
    }

    private static void Detach(FrameworkElement container)
    {
        if (container.GetValue(StateProperty) is not IndicatorState state || !state.IsAttached)
            return;

        state.IsAttached = false;
        UnsubscribeLayoutUpdated(container, state);

        container.Loaded -= OnContainerLoaded;
        container.Unloaded -= OnContainerUnloaded;
        container.SizeChanged -= OnContainerSizeChanged;
        container.RemoveHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(OnChildChecked));
        container.RemoveHandler(Selector.SelectionChangedEvent, new SelectionChangedEventHandler(OnSelectorSelectionChanged));
    }

    private static void SubscribeLayoutUpdated(FrameworkElement container, IndicatorState state)
    {
        if (state.IsLayoutSubscribed || state.LayoutUpdatedHandler == null)
            return;

        container.LayoutUpdated += state.LayoutUpdatedHandler;
        state.IsLayoutSubscribed = true;
    }

    private static void UnsubscribeLayoutUpdated(FrameworkElement container, IndicatorState state)
    {
        if (!state.IsLayoutSubscribed || state.LayoutUpdatedHandler == null)
            return;

        container.LayoutUpdated -= state.LayoutUpdatedHandler;
        state.IsLayoutSubscribed = false;
    }

    private static void OnContainerLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement container)
        {
            var state = GetOrCreateState(container);
            state.HasSnappedInitialPosition = false;
            state.LastActiveItem = null;
            state.LastTargetRect = Rect.Empty;
            SubscribeLayoutUpdated(container, state);
            ScheduleUpdate(container, animate: false);
        }
    }

    private static void OnContainerUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement container && container.GetValue(StateProperty) is IndicatorState state)
        {
            state.HasSnappedInitialPosition = false;
            state.LastActiveItem = null;
            state.LastTargetRect = Rect.Empty;
            UnsubscribeLayoutUpdated(container, state);
        }
    }

    private static void OnContainerSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (sender is FrameworkElement container)
        {
            ScheduleUpdate(container, animate: false);
        }
    }

    private static void OnContainerLayoutUpdated(FrameworkElement container, IndicatorState state)
    {
        if (!state.HasSnappedInitialPosition || !container.IsLoaded || !GetIsEnabled(container))
            return;

        var indicator = GetIndicatorElement(container);
        if (indicator == null)
            return;

        var selected = FindActiveItem(container);
        if (selected == null || selected.ActualWidth <= 0 || selected.ActualHeight <= 0)
            return;

        var currentRect = ComputeTargetRect(selected, indicator, container);
        if (currentRect.IsEmpty)
            return;

        bool sameItem = state.LastActiveItem != null &&
                        state.LastActiveItem.TryGetTarget(out var prev) &&
                        ReferenceEquals(prev, selected);

        // If the active item itself changed, let OnChildChecked / OnSelectorSelectionChanged animate the transition.
        if (!sameItem || AreRectsNearlyEqual(currentRect, state.LastTargetRect))
            return;

        ApplyIndicatorRect(container, indicator, state, selected, currentRect, animate: false);
    }

    private static void OnChildChecked(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement container)
        {
            var state = GetOrCreateState(container);
            ScheduleUpdate(container, animate: state.HasSnappedInitialPosition);
        }
    }

    private static void OnSelectorSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is FrameworkElement container)
        {
            var state = GetOrCreateState(container);
            ScheduleUpdate(container, animate: state.HasSnappedInitialPosition);
        }
    }

    private static void ScheduleUpdate(FrameworkElement container, bool animate)
    {
        container.Dispatcher.BeginInvoke(
            DispatcherPriority.Loaded,
            new Action(() => UpdateIndicator(container, animate)));
    }

    private static void UpdateIndicator(FrameworkElement container, bool animate)
    {
        var indicator = GetIndicatorElement(container);
        if (indicator == null || !GetIsEnabled(container) || !container.IsLoaded)
            return;

        var state = GetOrCreateState(container);
        var selected = FindActiveItem(container);
        if (selected == null || selected.ActualWidth <= 0 || selected.ActualHeight <= 0)
        {
            indicator.Opacity = 0;
            state.LastActiveItem = null;
            state.LastTargetRect = Rect.Empty;
            return;
        }

        var targetRect = ComputeTargetRect(selected, indicator, container);
        if (targetRect.IsEmpty)
            return;

        ApplyIndicatorRect(container, indicator, state, selected, targetRect, animate);
    }

    private static Rect ComputeTargetRect(FrameworkElement selected, FrameworkElement indicator, FrameworkElement container)
    {
        var referenceVisual = VisualTreeHelper.GetParent(indicator) as Visual ?? container;
        if (!selected.IsDescendantOf(referenceVisual))
            return Rect.Empty;

        try
        {
            Point offset = selected.TransformToVisual(referenceVisual).Transform(new Point(0, 0));
            return new Rect(offset.X, offset.Y, selected.ActualWidth, selected.ActualHeight);
        }
        catch (InvalidOperationException)
        {
            return Rect.Empty;
        }
    }

    private static void ApplyIndicatorRect(
        FrameworkElement container,
        FrameworkElement indicator,
        IndicatorState state,
        FrameworkElement selected,
        Rect targetRect,
        bool animate)
    {
        EnforceIndicatorAlignment(indicator);

        if (indicator.RenderTransform is not TranslateTransform translate)
        {
            translate = new TranslateTransform(targetRect.X, targetRect.Y);
            indicator.RenderTransform = translate;
        }

        var duration = GetDuration(container);
        bool shouldAnimate = animate &&
                             state.HasSnappedInitialPosition &&
                             duration.HasTimeSpan &&
                             duration.TimeSpan > TimeSpan.Zero;

        state.LastActiveItem = new WeakReference<FrameworkElement>(selected);
        state.LastTargetRect = targetRect;
        indicator.Opacity = 1;

        if (!shouldAnimate)
        {
            translate.BeginAnimation(TranslateTransform.XProperty, null);
            translate.BeginAnimation(TranslateTransform.YProperty, null);
            indicator.BeginAnimation(FrameworkElement.WidthProperty, null);
            indicator.BeginAnimation(FrameworkElement.HeightProperty, null);

            translate.X = targetRect.X;
            translate.Y = targetRect.Y;
            indicator.Width = targetRect.Width;
            indicator.Height = targetRect.Height;
            state.HasSnappedInitialPosition = true;
            return;
        }

        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };

        translate.BeginAnimation(
            TranslateTransform.XProperty,
            new DoubleAnimation(targetRect.X, duration) { EasingFunction = easing });

        translate.BeginAnimation(
            TranslateTransform.YProperty,
            new DoubleAnimation(targetRect.Y, duration) { EasingFunction = easing });

        indicator.BeginAnimation(
            FrameworkElement.WidthProperty,
            new DoubleAnimation(targetRect.Width, duration) { EasingFunction = easing });

        indicator.BeginAnimation(
            FrameworkElement.HeightProperty,
            new DoubleAnimation(targetRect.Height, duration) { EasingFunction = easing });
    }

    private static bool AreRectsNearlyEqual(Rect a, Rect b)
    {
        if (a.IsEmpty || b.IsEmpty)
            return false;

        return Math.Abs(a.X - b.X) < 0.5 &&
               Math.Abs(a.Y - b.Y) < 0.5 &&
               Math.Abs(a.Width - b.Width) < 0.5 &&
               Math.Abs(a.Height - b.Height) < 0.5;
    }

    private static FrameworkElement? FindActiveItem(DependencyObject root)
    {
        if (root is Selector selector && selector.SelectedItem != null)
        {
            if (selector.ItemContainerGenerator.ContainerFromItem(selector.SelectedItem) is FrameworkElement itemContainer)
                return itemContainer;
        }

        int childCount = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < childCount; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is RadioButton { IsChecked: true } radio)
                return radio;

            if (child is ListBoxItem { IsSelected: true } listBoxItem)
                return listBoxItem;

            var nested = FindActiveItem(child);
            if (nested != null)
                return nested;
        }

        return null;
    }
}
