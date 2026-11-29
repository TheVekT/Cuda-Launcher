using System.Windows.Markup;

namespace Launcher.UI.WPF.Helpers;

/// <summary>
/// Safe XAML markup extension for declaring numeric <see cref="double"/> resource tokens
/// in external Theme.xaml files without requiring forbidden mscorlib/System namespaces.
/// Supports both &lt;helpers:DoubleValue x:Key="..." Value="1.0" /&gt; and {helpers:DoubleValue 1.0}.
/// </summary>
[MarkupExtensionReturnType(typeof(double))]
public sealed class DoubleValue : MarkupExtension
{
    public DoubleValue()
    {
    }

    public DoubleValue(double value)
    {
        Value = value;
    }

    [ConstructorArgument("value")]
    public double Value { get; set; }

    public override object ProvideValue(IServiceProvider serviceProvider) => Value;
}
