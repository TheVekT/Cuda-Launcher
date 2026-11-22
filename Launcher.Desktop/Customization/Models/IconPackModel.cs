namespace Launcher.Desktop.Customization.Models;

public class IconPackModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = "Unknown";
    public string Author { get; set; } = "Unknown";
    public string Description { get; set; } = string.Empty;
    public string Version { get; set; } = "1.0.0";

    public string FilePath { get; set; } = string.Empty;
    public string ExtractedPath { get; set; } = string.Empty;

    public bool IsAuto { get; set; }
    public bool IsValid { get; set; } = true;
    public string? ValidationError { get; set; }

    public Dictionary<string, string> PreviewIcons { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
