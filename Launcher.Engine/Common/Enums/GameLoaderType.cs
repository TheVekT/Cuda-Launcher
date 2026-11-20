using System.Text.Json.Serialization;

namespace Launcher.Engine.Common.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum GameLoaderType
{
    Vanilla,
    Forge,
    NeoForge,
    Fabric,
    Quilt
}
