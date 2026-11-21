using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text.Json;
using CmlLib.Core.Auth;
using CmlLib.Core.Auth.Microsoft;
using CmlLib.Core.Auth.Microsoft.Sessions;
using Launcher.Engine.Config.Abstractions;
using Launcher.Engine.Identity.Abstractions;
using Launcher.Engine.Identity.Exceptions;
using Launcher.Engine.Identity.Models;
using XboxAuthNet.Game.Accounts;
using XboxAuthNet.Game.SessionStorages;
using XboxAuthNet.OAuth;

namespace Launcher.Engine.Identity;

public class AuthService : IAuthService
{
    private readonly JELoginHandler _loginHandler;
    private readonly HttpClient _httpClient;

    public AuthService(HttpClient httpClient, ILauncherPathsService pathsService)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));

        string legacyCmlAccountsPath = Path.Combine(pathsService.UserDataDirectory, "cml_accounts.json");
        TryDeleteLegacyCmlAccounts(legacyCmlAccountsPath);

        _loginHandler = new JELoginHandlerBuilder()
            .WithHttpClient(_httpClient)
            .WithAccountManager(new InMemoryXboxGameAccountManager(JEGameAccount.FromSessionStorage))
            .Build();
    }

    public async Task<UserAccount> LoginWithMicrosoftAsync()
    {
        try
        {
            var sessionStorage = new InMemorySessionStorage();
            var authenticator = _loginHandler.CreateAuthenticator(sessionStorage, CancellationToken.None);

            ISessionSource<MicrosoftOAuthResponse>? oauthSessionSource = null;
            authenticator.AddMicrosoftOAuthForJE(oauth =>
            {
                oauthSessionSource = oauth.SessionSource;
                return oauth.Interactive();
            });
            authenticator.AddXboxAuthForJE(xbox => xbox.Basic());
            authenticator.AddJEAuthenticator();

            var session = await authenticator.ExecuteForLauncherAsync();

            var oauthResponse = oauthSessionSource?.Get(sessionStorage);
            // Preserve the raw Microsoft refresh token so the server prefix remains intact across refreshes
            string? rawRefreshToken = oauthResponse?.RawRefreshToken;

            Debug.WriteLine($"[Auth] Interactive login completed for {session.Username} (has refresh token: {!string.IsNullOrEmpty(rawRefreshToken)}).");

            return new UserAccount(
                session.Username ?? string.Empty,
                session.UUID ?? string.Empty,
                session.AccessToken,
                isOffline: false,
                rawRefreshToken);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Auth Error] Microsoft Login failed: {ex}");

            if (IsMinecraftNotPurchased(ex))
            {
                throw new MinecraftNotPurchasedException("This Microsoft account does not own Minecraft: Java Edition.", ex);
            }

            throw new Exception($"Microsoft Login failed: {ex.Message}", ex);
        }
    }

    public UserAccount LoginOffline(string nickname)
    {
        string safeNickname = string.IsNullOrWhiteSpace(nickname) ? "Player" : nickname.Trim();
        var offlineSession = MSession.CreateOfflineSession(safeNickname);

        return new UserAccount(
            offlineSession.Username ?? safeNickname,
            offlineSession.UUID ?? Guid.NewGuid().ToString(),
            offlineSession.AccessToken,
            isOffline: true);
    }

    public async Task<UserAccount> ValidateAndRefreshAccountAsync(UserAccount account)
    {
        if (account.IsOffline) return account;

        if (!string.IsNullOrEmpty(account.AccessToken))
        {
            HttpResponseMessage response;
            try
            {
                Debug.WriteLine($"[Auth] Validating token for {account.Username}...");
                using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.minecraftservices.com/minecraft/profile");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", account.AccessToken);

                response = await _httpClient.SendAsync(request);
            }
            catch (Exception ex) when (ex is HttpRequestException or SocketException or TaskCanceledException)
            {
                Debug.WriteLine($"[Auth Warn] Network unreachable. Proceeding with cached credentials for {account.Username}.");
                return account;
            }

            using (response)
            {
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(content);
                    if (doc.RootElement.TryGetProperty("name", out var nameElement))
                    {
                        account.Username = nameElement.GetString() ?? account.Username;
                    }
                    Debug.WriteLine($"[Auth] Token is valid. User: {account.Username}");
                    return account;
                }

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    Debug.WriteLine($"[Auth Error] Account {account.Username} has no Minecraft profile (404 Not Found).");
                    throw new MinecraftNotPurchasedException("This Microsoft account does not own Minecraft: Java Edition.");
                }

                if (response.StatusCode != HttpStatusCode.Unauthorized && response.StatusCode != HttpStatusCode.Forbidden)
                {
                    return account;
                }
            }
        }

        if (string.IsNullOrWhiteSpace(account.RefreshToken))
        {
            throw new UnauthorizedAccessException("Refresh token is missing. Manual Microsoft login required.");
        }

        Debug.WriteLine($"[Auth] Token expired or missing for {account.Username}. Starting isolated Silent Refresh...");
        try
        {
            var sessionStorage = new InMemorySessionStorage();
            var authenticator = _loginHandler.CreateAuthenticator(sessionStorage, CancellationToken.None);

            ISessionSource<MicrosoftOAuthResponse>? oauthSessionSource = null;
            authenticator.AddForceMicrosoftOAuthForJE(oauth =>
            {
                oauthSessionSource = oauth.SessionSource;
                oauthSessionSource.Set(sessionStorage, new MicrosoftOAuthResponse
                {
                    RawRefreshToken = account.RefreshToken
                });
                return oauth.Silent();
            });
            authenticator.AddXboxAuthForJE(xbox => xbox.Basic());
            authenticator.AddJEAuthenticator();

            var newSession = await authenticator.ExecuteForLauncherAsync();

            if (!string.IsNullOrEmpty(newSession.UUID) &&
                !string.IsNullOrEmpty(account.UUID) &&
                !string.Equals(newSession.UUID, account.UUID, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Session UUID mismatch during refresh.");
            }

            account.AccessToken = newSession.AccessToken;
            account.Username = newSession.Username ?? account.Username;
            if (string.IsNullOrEmpty(account.UUID) && !string.IsNullOrEmpty(newSession.UUID))
            {
                account.UUID = newSession.UUID;
            }

            var refreshedOAuth = oauthSessionSource?.Get(sessionStorage);
            if (!string.IsNullOrEmpty(refreshedOAuth?.RawRefreshToken))
            {
                account.RefreshToken = refreshedOAuth.RawRefreshToken;
            }

            Debug.WriteLine($"[Auth] Silent Refresh completed for {account.Username}.");
            return account;
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or SocketException or TaskCanceledException)
        {
            Debug.WriteLine($"[Auth Warn] Network unreachable during Silent Refresh. Keeping cached credentials for {account.Username}.");
            return account;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Auth Error] Refresh failed: {ex}");
            if (IsMinecraftNotPurchased(ex))
            {
                throw new MinecraftNotPurchasedException("This Microsoft account does not own Minecraft: Java Edition.", ex);
            }
            throw new UnauthorizedAccessException("Session expired or cache is empty. Manual Microsoft login required.", ex);
        }
    }

    private static void TryDeleteLegacyCmlAccounts(string legacyPath)
    {
        if (!File.Exists(legacyPath))
            return;

        try
        {
            File.Delete(legacyPath);
            Debug.WriteLine($"[Auth] Deleted legacy account cache: {legacyPath}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Auth Warn] Failed to delete legacy cml_accounts.json: {ex.Message}");
        }
    }

    private static bool IsMinecraftNotPurchased(Exception ex)
    {
        Exception? current = ex;
        while (current != null)
        {
            if (current.Message.Contains("NOT_FOUND", StringComparison.OrdinalIgnoreCase) ||
                current.Message.Contains("Not Found", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (current is HttpRequestException httpEx && httpEx.StatusCode == HttpStatusCode.NotFound)
            {
                return true;
            }

            if (current is WebException webEx && webEx.Response is HttpWebResponse webResp && webResp.StatusCode == HttpStatusCode.NotFound)
            {
                return true;
            }

            current = current.InnerException;
        }

        return false;
    }
}
