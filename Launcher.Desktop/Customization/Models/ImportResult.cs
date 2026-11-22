namespace Launcher.Desktop.Customization.Models;

public sealed record ImportResult(bool IsSuccess, string? Error = null)
{
    public static ImportResult Success { get; } = new(true);
    public static ImportResult Fail(string error) => new(false, error);
}
