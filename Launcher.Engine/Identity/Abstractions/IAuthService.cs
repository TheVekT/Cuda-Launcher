using Launcher.Engine.Identity.Models;

namespace Launcher.Engine.Identity.Abstractions;

public interface IAuthService
{
    Task<UserAccount> LoginWithMicrosoftAsync();
    UserAccount LoginOffline(string nickname);
    Task<UserAccount> ValidateAndRefreshAccountAsync(UserAccount account);
}