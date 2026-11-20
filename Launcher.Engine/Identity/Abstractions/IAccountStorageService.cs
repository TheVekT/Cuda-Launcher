using Launcher.Engine.Identity.Models;

namespace Launcher.Engine.Identity.Abstractions;

public interface IAccountStorageService
{
    void SaveAccounts(IEnumerable<UserAccount> accounts);
    List<UserAccount> LoadAccounts();
}