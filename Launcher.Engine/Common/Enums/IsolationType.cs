using System.Text.Json.Serialization;

namespace Launcher.Engine.Common.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum IsolationType
{
    Global,
    Full,
    Partial
}
