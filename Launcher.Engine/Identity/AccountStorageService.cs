using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Launcher.Engine.Common.Helpers;
using Launcher.Engine.Config.Abstractions;
using Launcher.Engine.Identity.Abstractions;
using Launcher.Engine.Identity.Models;

namespace Launcher.Engine.Identity;

public class AccountStorageService : IAccountStorageService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _userDataPath;
    private readonly string _filePath;
    private readonly object _fileLock = new();

    public AccountStorageService(ILauncherPathsService pathsService)
    {
        ArgumentNullException.ThrowIfNull(pathsService);

        _userDataPath = pathsService.UserDataDirectory;
        _filePath = Path.Combine(_userDataPath, "accounts.json");
    }

    public void SaveAccounts(IEnumerable<UserAccount> accounts)
    {
        ArgumentNullException.ThrowIfNull(accounts);

        lock (_fileLock)
        {
            if (!Directory.Exists(_userDataPath))
                Directory.CreateDirectory(_userDataPath);

            var accountsToSave = accounts.Select(acc => new UserAccount
            {
                Username = acc.Username,
                UUID = acc.UUID,
                IsOffline = acc.IsOffline,
                AccessToken = !acc.IsOffline
                    ? SecurityHelper.Protect(acc.AccessToken)
                    : acc.AccessToken,
                RefreshToken = !acc.IsOffline
                    ? SecurityHelper.Protect(acc.RefreshToken)
                    : null
            }).ToList();

            var json = JsonSerializer.Serialize(accountsToSave, SerializerOptions);
            var tempFilePath = $"{_filePath}.tmp";

            try
            {
                using (var fs = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
                using (var writer = new StreamWriter(fs, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
                {
                    writer.Write(json);
                    writer.Flush();
                    fs.Flush(flushToDisk: true);
                }

                File.Move(tempFilePath, _filePath, overwrite: true);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AccountStorage] Failed to save accounts to '{_filePath}': {ex.Message}");
                if (File.Exists(tempFilePath))
                {
                    try { File.Delete(tempFilePath); }
                    catch { /* Best-effort temp file cleanup. */ }
                }
                throw;
            }
        }
    }

    public List<UserAccount> LoadAccounts()
    {
        lock (_fileLock)
        {
            if (!File.Exists(_filePath))
                return [];

            try
            {
                using var fs = new FileStream(_filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                var loadedAccounts = JsonSerializer.Deserialize<List<UserAccount>>(fs);

                if (loadedAccounts == null)
                    return [];

                foreach (var acc in loadedAccounts)
                {
                    if (!acc.IsOffline)
                    {
                        acc.AccessToken = SecurityHelper.Unprotect(acc.AccessToken);
                        acc.RefreshToken = SecurityHelper.Unprotect(acc.RefreshToken);
                    }
                    else if (string.IsNullOrEmpty(acc.AccessToken))
                    {
                        acc.AccessToken = "access_token";
                    }
                }

                return loadedAccounts;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AccountStorage] Failed to load accounts from '{_filePath}': {ex.Message}");
                throw;
            }
        }
    }
}
