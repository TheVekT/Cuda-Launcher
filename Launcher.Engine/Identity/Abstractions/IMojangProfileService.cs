using Launcher.Engine.Common.Enums;
using Launcher.Engine.Identity.Models;

namespace Launcher.Engine.Identity.Abstractions;

public interface IMojangProfileService
{
    Task<MojangProfile?> GetProfileAsync(string accessToken);

    Task<NetworkRequestStatus> UploadSkinAsync(string accessToken, string filePath, string variant = "classic");
    
    Task<NetworkRequestStatus> ApplyCapeAsync(string accessToken, string capeId);
    
    Task<NetworkRequestStatus> HideCapeAsync(string accessToken);
}