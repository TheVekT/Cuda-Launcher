using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Launcher.UI.WPF.Behaviors;

/// <summary>
/// Pure UI attached behavior that visualizes JVM argument validation state bound from a ViewModel.
/// </summary>
public static class JvmArgumentsValidationBehavior
{
    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsEnabled",
            typeof(bool),
            typeof(JvmArgumentsValidationBehavior),
            new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject obj) => (bool)obj.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(DependencyObject obj, bool value) => obj.SetValue(IsEnabledProperty, value);

    public static readonly DependencyProperty IsValidProperty =
        DependencyProperty.RegisterAttached(
            "IsValid",
            typeof(bool?),
            typeof(JvmArgumentsValidationBehavior),
            new FrameworkPropertyMetadata(null, OnValidationStateChanged));

    public static bool? GetIsValid(DependencyObject obj) => (bool?)obj.GetValue(IsValidProperty);
    public static void SetIsValid(DependencyObject obj, bool? value) => obj.SetValue(IsValidProperty, value);

    public static readonly DependencyProperty ErrorMessageProperty =
        DependencyProperty.RegisterAttached(
            "ErrorMessage",
            typeof(string),
            typeof(JvmArgumentsValidationBehavior),
            new FrameworkPropertyMetadata(null, OnValidationStateChanged));

    public static string? GetErrorMessage(DependencyObject obj) => (string?)obj.GetValue(ErrorMessageProperty);
    public static void SetErrorMessage(DependencyObject obj, string? value) => obj.SetValue(ErrorMessageProperty, value);

    public static readonly DependencyProperty ValidateCommandProperty =
        DependencyProperty.RegisterAttached(
            "ValidateCommand",
            typeof(ICommand),
            typeof(JvmArgumentsValidationBehavior),
            new PropertyMetadata(null));

    public static ICommand? GetValidateCommand(DependencyObject obj) => (ICommand?)obj.GetValue(ValidateCommandProperty);
    public static void SetValidateCommand(DependencyObject obj, ICommand? value) => obj.SetValue(ValidateCommandProperty, value);

    public static readonly DependencyProperty DangerBrushKeyProperty =
        DependencyProperty.RegisterAttached(
            "DangerBrushKey",
            typeof(string),
            typeof(JvmArgumentsValidationBehavior),
            new PropertyMetadata("DangerForegroundBrush"));

    public static string GetDangerBrushKey(DependencyObject obj) => (string)obj.GetValue(DangerBrushKeyProperty);
    public static void SetDangerBrushKey(DependencyObject obj, string value) => obj.SetValue(DangerBrushKeyProperty, value);

    public static readonly DependencyProperty SuccessBrushKeyProperty =
        DependencyProperty.RegisterAttached(
            "SuccessBrushKey",
            typeof(string),
            typeof(JvmArgumentsValidationBehavior),
            new PropertyMetadata("SuccessForegroundBrush"));

    public static string GetSuccessBrushKey(DependencyObject obj) => (string)obj.GetValue(SuccessBrushKeyProperty);
    public static void SetSuccessBrushKey(DependencyObject obj, string value) => obj.SetValue(SuccessBrushKeyProperty, value);

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox textBox)
            return;

        if ((bool)e.NewValue)
        {
            textBox.TextChanged += OnTextChanged;
            textBox.GotFocus += OnGotFocus;
            textBox.LostFocus += OnLostFocus;
            UpdateVisualState(textBox);
        }
        else
        {
            textBox.TextChanged -= OnTextChanged;
            textBox.GotFocus -= OnGotFocus;
            textBox.LostFocus -= OnLostFocus;
            ClearVisualState(textBox);
        }
    }

    private static void OnValidationStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBox textBox && GetIsEnabled(textBox))
        {
            UpdateVisualState(textBox);
        }
    }

    private static void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is not TextBox textBox)
            return;

        if (string.IsNullOrWhiteSpace(textBox.Text))
        {
            ClearVisualState(textBox);
        }
        else if (GetIsValid(textBox) != true)
        {
            ClearVisualState(textBox);
        }
    }

    private static void OnGotFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox textBox && GetIsEnabled(textBox))
        {
            UpdateVisualState(textBox);
        }
    }

    private static void OnLostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBox textBox || !GetIsEnabled(textBox))
            return;

        var command = GetValidateCommand(textBox);
        if (command != null && command.CanExecute(textBox.Text))
        {
            command.Execute(textBox.Text);
        }

        UpdateVisualState(textBox);
    }

    private static void UpdateVisualState(TextBox textBox)
    {
        if (string.IsNullOrWhiteSpace(textBox.Text))
        {
            ClearVisualState(textBox);
            return;
        }

        switch (GetIsValid(textBox))
        {
            case true:
                textBox.ClearValue(FrameworkElement.ToolTipProperty);
                if (textBox.IsKeyboardFocused || textBox.IsFocused)
                {
                    textBox.SetResourceReference(Control.BorderBrushProperty, GetSuccessBrushKey(textBox));
                }
                else
                {
                    textBox.ClearValue(Control.BorderBrushProperty);
                }
                break;

            case false:
                var errorMessage = GetErrorMessage(textBox) ?? "Invalid JVM arguments";
                textBox.SetResourceReference(Control.BorderBrushProperty, GetDangerBrushKey(textBox));
                textBox.ToolTip = errorMessage;
                break;

            default:
                ClearVisualState(textBox);
                break;
        }
    }

    private static void ClearVisualState(TextBox textBox)
    {
        textBox.ClearValue(Control.BorderBrushProperty);
        textBox.ClearValue(FrameworkElement.ToolTipProperty);
    }
}
