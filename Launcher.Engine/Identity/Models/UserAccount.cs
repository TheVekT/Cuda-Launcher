using System.Text.Json.Serialization;

namespace Launcher.Engine.Identity.Models;

public class UserAccount
{
    public string Username { get; set; } = string.Empty;
    public string UUID { get; set; } = string.Empty;
    public string? AccessToken { get; set; }
    public bool IsOffline { get; set; }
    
    [JsonIgnore]
    public string AccountTypeString => IsOffline ? "Offline" : "Microsoft";
    
    public UserAccount() { }
    
    public UserAccount(string name, string uuid, string? token, bool isOffline)
    {
        Username = name;
        UUID = uuid;
        AccessToken = token;
        IsOffline = isOffline;
    }
}
