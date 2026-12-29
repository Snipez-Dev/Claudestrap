using System.IO.Compression;

namespace Claudestrap.Ui.Pages;

public class HelpPage : Page
{
    public HelpPage()
    {
        Card("Roblox does not start or looks broken", "Click Diagnose in the launch menu. That starts Roblox without mods and FastFlags. If it helps, one of them is the cause.");
        Card("Wrong account or login error", "Click Clean in the launch menu and sign in again.");
        Card("FastFlag has no effect", "Roblox only accepts flags from its own allowlist and ignores the rest.", Btn("Open list", () => Open("https://devforum.roblox.com/t/allowlist-for-local-client-configuration-via-fast-flags/3966569")));
        Card("Back up settings", "Saves settings, FastFlags, shortcuts and mods as a ZIP on your desktop. Accounts are not included.", Row(Btn("Restore", Restore), Btn("Back up", SaveBackup)));
        Card("Export diagnostic file", "Saves a ZIP with the log and version details to your desktop. Look at it before you share it, nothing is sent automatically.", Btn("Export", Export));
        Card("Report a problem", "Opens the issues page on GitHub.", Btn("Open", () => Open("https://github.com/Snipez-Dev/Claudestrap/issues")));
    }

    private void SaveBackup()
    {
        try
        {
            string file = Path.Combine(Paths.Home, "Desktop", $"claudestrap-backup-{DateTime.Now:yyyyMMdd-HHmmss}.zip");
            Backup.Write(file);
            Open("-R", file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            App.Logger.WriteException("HelpPage::Save", ex);
            Host?.Say("The backup could not be saved: " + ex.Message, true);
        }
    }

    private async void Restore()
    {
        if (Host is not { } host || await Pick("Pick a backup", "Backups", "*.zip") is not { } file)
            return;
        if (!await Ask.Show(host, "Replace your current settings, FastFlags, shortcuts and mods with the backup?", "Replace"))
            return;
        try
        {
            App.Use(Backup.Read(file));
            host.Close(null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or RobloxException)
        {
            App.Logger.WriteException("HelpPage::Restore", ex);
            host.Say(ex.Message, true);
        }
    }

    private void Export()
    {
        try
        {
            string file = Path.Combine(Paths.Home, "Desktop", $"claudestrap-{DateTime.Now:yyyyMMdd-HHmmss}.zip");
            Write(file);
            Open("-R", file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            App.Logger.WriteException("HelpPage::Export", ex);
            Host?.Say("The file could not be saved: " + ex.Message, true);
        }
    }

    public static void Write(string file)
    {
        using var zip = ZipFile.Open(file, ZipArchiveMode.Create);
        using (var w = new StreamWriter(zip.CreateEntry("info.txt").Open()))
        {
            w.WriteLine($"Claudestrap for Mac {App.Version}");
            w.WriteLine($"macOS {Environment.OSVersion.Version}, {System.Runtime.InteropServices.RuntimeInformation.OSArchitecture}");
            w.WriteLine($"Roblox: {Client.Player.Installed() ?? "not installed"}, Studio: {Client.Studio.Installed() ?? "not installed"}");
            w.WriteLine($"Sync: {(App.Settings.SyncEnabled ? App.Settings.Executor : "off")}, flags: {App.Settings.Flags.Count}, accounts: {Accounts.All.Count}");
        }
        if (File.Exists(Paths.Log))
            using (var w = new StreamWriter(zip.CreateEntry("claudestrap.log").Open()))
                foreach (string line in File.ReadLines(Paths.Log))
                    if (!line.Contains("ROBLOSECURITY", StringComparison.OrdinalIgnoreCase) && !line.Contains("ticket", StringComparison.OrdinalIgnoreCase))
                        w.WriteLine(line);
    }
}
