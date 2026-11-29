// ReSharper disable UnusedAutoPropertyAccessor.Global
namespace Launcher.Desktop.Localization.Models;

public class LanguageModel(
    string id,
    string name,
    string code,
    string version,
    string minLauncherVersion,
    string author)
{
    public string Id { get; init; } = id;
    public string Name { get; init; } = name;
    public string Code { get; init; } = code;

    public string Author { get; set; } = author;
    public string Version { get; set; } = version;
    public string MinLauncherVersion { get; init; } = minLauncherVersion;

    public override string ToString()
    {
        return Name;
    }
}

public sealed class LanguageMeta
{
    public string? Id { get; init; }
    public string? Name { get; init; }
    public string? Code { get; init; }
    public string? Version { get; init; }
    public string? MinLauncherVersion { get; init; }
    public string? Author { get; init; }
}

public class LanguageFile
{
    public LanguageMeta? Meta { get; init; }
    public Dictionary<string, string>? Translations { get; init; }
}
