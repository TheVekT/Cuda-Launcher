using Launcher.Desktop.Customization.Security;

namespace Launcher.Desktop.Customization.Models;

public static class IconPackConstants
{
    public const string AutoPackId = "auto";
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

public static class PackageManifestConstants
{
    public const int CurrentSchemaVersion = 1;
    public const int CurrentThemeApi = 1;
    public const string DefaultVersion = "1.0.0";
    public const string TypeTheme = "theme";
    public const string TypeIconPack = "icon-pack";
}

internal sealed record PackageManifestDto(
    int? SchemaVersion,
    string? Id,
    string? Type,
    string? Name,
    string? Version,
    string? Author,
    string? Description,
    string? MinLauncherVersion,
    int? ThemeApi,
    string? License);

public sealed record PackageMetadata(
    int SchemaVersion,
    string Id,
    string Type,
    string Name,
    string Version,
    string Author,
    string Description,
    string? MinLauncherVersion,
    int? ThemeApi,
    string? License);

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
