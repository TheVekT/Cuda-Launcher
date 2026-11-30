using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Launcher.UI.WPF.Controls;

/// <summary>
/// Universal container for modal overlay cards with optional header slots, footer slot,
/// close button, and skeleton loading state.
/// </summary>
public class OverlayCard : ContentControl
{
    static OverlayCard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(OverlayCard),
            new FrameworkPropertyMetadata(typeof(OverlayCard)));
    }

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(string),
            typeof(OverlayCard),
            new PropertyMetadata(null));

    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public static readonly DependencyProperty SubtitleProperty =
        DependencyProperty.Register(
            nameof(Subtitle),
            typeof(string),
            typeof(OverlayCard),
            new PropertyMetadata(null));

    public string? Subtitle
    {
        get => (string?)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public static readonly DependencyProperty HeaderContentProperty =
        DependencyProperty.Register(
            nameof(HeaderContent),
            typeof(object),
            typeof(OverlayCard),
            new PropertyMetadata(null));

    public object? HeaderContent
    {
        get => GetValue(HeaderContentProperty);
        set => SetValue(HeaderContentProperty, value);
    }

    public static readonly DependencyProperty FooterContentProperty =
        DependencyProperty.Register(
            nameof(FooterContent),
            typeof(object),
            typeof(OverlayCard),
            new PropertyMetadata(null));

    public object? FooterContent
    {
        get => GetValue(FooterContentProperty);
        set => SetValue(FooterContentProperty, value);
    }

    public static readonly DependencyProperty CloseCommandProperty =
        DependencyProperty.Register(
            nameof(CloseCommand),
            typeof(ICommand),
            typeof(OverlayCard),
            new PropertyMetadata(null));

    public ICommand? CloseCommand
    {
        get => (ICommand?)GetValue(CloseCommandProperty);
        set => SetValue(CloseCommandProperty, value);
    }

    public static readonly DependencyProperty MaxCardWidthProperty =
        DependencyProperty.Register(
            nameof(MaxCardWidth),
            typeof(double),
            typeof(OverlayCard),
            new PropertyMetadata(512d));

    public double MaxCardWidth
    {
        get => (double)GetValue(MaxCardWidthProperty);
        set => SetValue(MaxCardWidthProperty, value);
    }

    public static readonly DependencyProperty IsSkeletonVisibleProperty =
        DependencyProperty.Register(
            nameof(IsSkeletonVisible),
            typeof(bool),
            typeof(OverlayCard),
            new PropertyMetadata(false));

    public bool IsSkeletonVisible
    {
        get => (bool)GetValue(IsSkeletonVisibleProperty);
        set => SetValue(IsSkeletonVisibleProperty, value);
    }

    public static readonly DependencyProperty SkeletonContentProperty =
        DependencyProperty.Register(
            nameof(SkeletonContent),
            typeof(object),
            typeof(OverlayCard),
            new PropertyMetadata(null));

    public object? SkeletonContent
    {
        get => GetValue(SkeletonContentProperty);
        set => SetValue(SkeletonContentProperty, value);
    }
}
