using Claudestrap.Models.Entities;
using Claudestrap.Utility;

namespace Claudestrap.Core;

public static class Accounts
{
    public static List<RobloxAccount> All { get; private set; } = new();

    public static void Load() => All = Store.Load<List<RobloxAccount>>(Paths.Accounts);
    private static void Save() => Store.Save(Paths.Accounts, All);

    public static async Task<RobloxAccount> Add(string cookie)
    {
        var user = await RobloxAuthApi.FetchUserInfoAsync(cookie);
        if (!user.Ok || user.UserId is null)
            throw new RobloxException("Roblox did not accept the login.");

        var acc = All.FirstOrDefault(a => a.UserId == user.UserId);
        string secret = Keychain.Protect(cookie);
        if (acc is null)
            All.Add(acc = new RobloxAccount { UserId = user.UserId });

        acc.Username = user.Username ?? user.UserId;
        acc.EncryptedCookie = secret;
        Save();
        return acc;
    }

    public static void Remove(RobloxAccount acc)
    {
        All.Remove(acc);
        Save();
    }

    public static Task<AccountStatus> Status(RobloxAccount acc) => RobloxAuthApi.FetchStatusAsync(Keychain.Unprotect(acc.EncryptedCookie), acc.UserId);

    public static async Task<string> LaunchUri(RobloxAccount acc)
    {
        string cookie = Keychain.Unprotect(acc.EncryptedCookie) ?? throw new RobloxException("The saved login can't be read. Sign in again.");
        string? csrf = await RobloxAuthApi.GetCsrfTokenAsync(cookie);
        var ticket = await RobloxAuthApi.GetAuthTicketAsync(cookie, csrf);
        if (!ticket.Ok || ticket.Ticket is null)
        {
            var status = await RobloxAuthApi.FetchStatusAsync(cookie, acc.UserId);
            throw new RobloxException(status.Label.Length > 0 ? $"{acc.Username}: {status.Label}" : ticket.Error ?? "Roblox gave no login ticket.");
        }
        acc.LastUsedUtc = DateTime.UtcNow;
        Save();
        return RobloxAuthApi.BuildLaunchUri(ticket.Ticket);
    }
}
