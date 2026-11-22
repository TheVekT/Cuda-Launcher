using Launcher.Desktop.Customization.Security;

namespace Launcher.Desktop.Customization.Models;

public static class IconPackConstants
{
    public const string AutoPackId = "auto";
    public const string LegacyAutoPackId = "theme-default";
    public const string DefaultDarkThemeFile = "default-dark.zip";

    public static readonly string[] PreviewIconKeys =
    [
        "Icon.Play",
        "Icon.Settings",
        "Icon.Skin",
        "Icon.Folder",
        "Icon.Search",
        "Icon.Add"
    ];
}

internal sealed record PackageManifestDto(
    string? Name,
    string? Author,
    string? Description,
    string? Version);

public sealed record PackageMetadata(
    string Id,
    string Name,
    string Author,
    string Description,
    string Version);

public sealed record ThemePreviewData(
    string? FontFamily,
    IReadOnlyDictionary<string, string> Colors)
{
    public static ThemePreviewData Empty { get; } = new(null, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
}

public enum IconPreviewKind
{
    GeometryPath,
    XamlFragment
}

public sealed record IconPreviewItem(
    string Key,
    IconPreviewKind Kind,
    string Payload);

public sealed record ThemePackage(
    PackageMetadata Metadata,
    string FileName,
    string XamlPath,
    string? BannerPath,
    string ContentHash,
    XamlValidationResult Validation,
    ThemePreviewData Preview)
{
    public bool IsValid => Validation.IsValid;
    public string? ValidationError => Validation.Error;
}

public sealed record IconPackPackage(
    PackageMetadata Metadata,
    string FileName,
    string XamlPath,
    string ContentHash,
    XamlValidationResult Validation,
    IReadOnlyList<IconPreviewItem> Previews)
{
    public bool IsValid => Validation.IsValid;
    public string? ValidationError => Validation.Error;
}
