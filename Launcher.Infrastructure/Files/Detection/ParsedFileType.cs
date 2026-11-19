namespace Launcher.Infrastructure.Files.Detection;

/// <summary>
/// Represents the detected type of an imported file.
/// </summary>
public enum ParsedFileType
{
    Unknown,
    LauncherTheme,
    LauncherLocalization,
    MinecraftWorldSave,
    MinecraftMod,
    MinecraftShaderpack,
    MinecraftResourcepack,
    ModrinthPack
}
