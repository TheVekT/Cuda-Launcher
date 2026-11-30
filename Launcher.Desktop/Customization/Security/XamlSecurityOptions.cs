namespace Launcher.Desktop.Customization.Security;

public sealed class XamlSecurityOptions
{
    public HashSet<string> AllowedClrNamespaces { get; } = new(StringComparer.Ordinal);
    public HashSet<string> AllowedClrAssemblies { get; } = new(StringComparer.OrdinalIgnoreCase);
}
