using System.Windows;

namespace Launcher.UI.WPF.Views.Instances.Components;

public partial class InstanceIconPickerControl
{
    public static readonly DependencyProperty LabelTextProperty =
        DependencyProperty.Register(
            nameof(LabelText),
            typeof(string),
            typeof(InstanceIconPickerControl),
            new PropertyMetadata(string.Empty));

    public string LabelText
    {
        get => (string)GetValue(LabelTextProperty);
        set => SetValue(LabelTextProperty, value);
    }

    public static readonly DependencyProperty UploadTextProperty =
        DependencyProperty.Register(
            nameof(UploadText),
            typeof(string),
            typeof(InstanceIconPickerControl),
            new PropertyMetadata(string.Empty));

    public string UploadText
    {
        get => (string)GetValue(UploadTextProperty);
        set => SetValue(UploadTextProperty, value);
    }

    public InstanceIconPickerControl()
    {
        InitializeComponent();
    }
}
