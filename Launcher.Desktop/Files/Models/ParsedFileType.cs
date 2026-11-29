namespace Launcher.Desktop.Files.Models;

/// <summary>
/// Represents the detected type of an imported file.
/// </summary>
public enum ParsedFileType
{
    Unknown,
    LauncherTheme,
    LauncherIconPack,
    LauncherLocalization,
    MinecraftWorldSave,
    MinecraftMod,
    MinecraftShaderpack,
    MinecraftResourcepack,
    ModrinthPack
}
