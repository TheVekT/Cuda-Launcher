using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.Messaging;
using Launcher.Desktop.Customization.Models;
using Launcher.UI.WPF.Messages;
using Launcher.UI.WPF.Services.Customization.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Launcher.UI.WPF.Views.Config.Components;

public partial class IconPackPreviewCard : IRecipient<ThemeChangedMessage>
{
    public ObservableCollection<Geometry> PreviewGeometries { get; } = [];

    public IconPackPreviewCard()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            WeakReferenceMessenger.Default.RegisterAll(this);
            RefreshAutoPreviewIfNeeded();
        };
        Unloaded += (_, _) => WeakReferenceMessenger.Default.UnregisterAll(this);
    }

    public static readonly DependencyProperty IconPackProperty =
        DependencyProperty.Register(nameof(IconPack), typeof(IconPackModel), typeof(IconPackPreviewCard),
            new PropertyMetadata(null, OnIconPackChanged));

    public IconPackModel? IconPack
    {
        get => (IconPackModel?)GetValue(IconPackProperty);
        set => SetValue(IconPackProperty, value);
    }

    public static readonly DependencyProperty CurrentIconPackPathVmProperty =
        DependencyProperty.Register(nameof(CurrentIconPackPathVm), typeof(string), typeof(IconPackPreviewCard),
            new PropertyMetadata(null, OnSelectionPropertyChanged));

    public string? CurrentIconPackPathVm
    {
        get => (string?)GetValue(CurrentIconPackPathVmProperty);
        set => SetValue(CurrentIconPackPathVmProperty, value);
    }

    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(IconPackPreviewCard), new PropertyMetadata(false));

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    public static readonly DependencyProperty IsAutoProperty =
        DependencyProperty.Register(nameof(IsAuto), typeof(bool), typeof(IconPackPreviewCard), new PropertyMetadata(false));

    public bool IsAuto
    {
        get => (bool)GetValue(IsAutoProperty);
        set => SetValue(IsAutoProperty, value);
    }

    public static readonly DependencyProperty PackNameProperty =
        DependencyProperty.Register(nameof(PackName), typeof(string), typeof(IconPackPreviewCard), new PropertyMetadata("Unknown"));

    public string PackName
    {
        get => (string)GetValue(PackNameProperty);
        set => SetValue(PackNameProperty, value);
    }

    public static readonly DependencyProperty PackAuthorProperty =
        DependencyProperty.Register(nameof(PackAuthor), typeof(string), typeof(IconPackPreviewCard), new PropertyMetadata("Unknown"));

    public string PackAuthor
    {
        get => (string)GetValue(PackAuthorProperty);
        set => SetValue(PackAuthorProperty, value);
    }

    public void Receive(ThemeChangedMessage message)
    {
        RefreshAutoPreviewIfNeeded();
    }

    private static void OnSelectionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is IconPackPreviewCard card)
            card.UpdateSelectionState();
    }

    private static void OnIconPackChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not IconPackPreviewCard card || e.NewValue is not IconPackModel pack)
            return;

        card.IsAuto = pack.IsAuto;
        card.PackName = pack.IsValid ? pack.Name : $"{pack.Name} (Invalid)";
        card.PackAuthor = pack.Author;
        card.Opacity = pack.IsValid ? 1.0 : 0.6;
        card.ToolTip = pack.IsValid ? null : pack.ValidationError;
        card.UpdateSelectionState();

        card.PreviewGeometries.Clear();

        if (pack.IsAuto)
        {
            card.RefreshAutoPreviewIfNeeded();
            return;
        }

        if (!pack.IsValid)
            return;

        foreach (var pathData in pack.PreviewIcons.Values.Take(6))
        {
            try
            {
                var geo = Geometry.Parse(pathData);
                if (geo.CanFreeze) geo.Freeze();
                card.PreviewGeometries.Add(geo);
            }
            catch
            {
                // Skip malformed geometry string
            }
        }
    }

    private void UpdateSelectionState()
    {
        if (IconPack == null)
        {
            IsSelected = false;
            return;
        }

        var current = CurrentIconPackPathVm;
        if (IconPack.IsAuto)
        {
            IsSelected = string.IsNullOrWhiteSpace(current) ||
                         current.Equals("auto", StringComparison.OrdinalIgnoreCase) ||
                         current.Equals("theme-default", StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            IsSelected = !string.IsNullOrEmpty(current) &&
                         (string.Equals(IconPack.FilePath, current, StringComparison.OrdinalIgnoreCase) ||
                          string.Equals(IconPack.Id, current, StringComparison.OrdinalIgnoreCase));
        }
    }

    private void RefreshAutoPreviewIfNeeded()
    {
        if (!IsAuto) return;

        PreviewGeometries.Clear();
        var themeService = App.Services?.GetService<IThemeService>();
        if (themeService == null) return;

        foreach (var geo in themeService.GetAutoPreviewGeometries())
        {
            PreviewGeometries.Add(geo);
        }
    }
}
