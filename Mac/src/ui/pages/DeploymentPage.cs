using Avalonia.Controls;

namespace Claudestrap.Ui.Pages;

public class DeploymentPage : Page
{
    private readonly ToggleSwitch _sync, _fresh, _updates, _links;
    private readonly ComboBox _executor;
    private bool _loaded;

    public DeploymentPage()
    {
        var s = App.Settings;
        _executor = Combo(Array.Empty<string>(), s.Executor.Length > 0 ? s.Executor : null);
        _sync = Toggle(s.SyncEnabled, on => _executor.IsEnabled = on);
        _executor.IsEnabled = s.SyncEnabled;
        Card("Executor Sync", "Keeps Roblox on the version your executor supports. Only executors for the Mac are listed. Claudestrap contains no executor.", _sync);
        Card("Executor", "An older Roblox version is installed if the executor is not updated yet.", _executor);
        Card("Play button on roblox.com", "Games you start in the browser open through Claudestrap, with your mods, FastFlags and Executor Sync.", _links = Toggle(Links.Mine()));
        Card("Force Roblox reinstallation", "Roblox will be installed fresh on the next launch.", _fresh = Toggle(s.Reinstall));
        Card("Check for Claudestrap updates", "Shows a button in the launch menu when there is a new version.", _updates = Toggle(s.CheckUpdates));
        Card("Installed Roblox version", Client.Player.Installed() ?? "Not installed yet, this happens on the first launch.");
        Card("Installed Roblox Studio version", Client.Studio.Installed() ?? "Not installed. Click Studio in the launch menu to install it.");
    }

    public override async void Shown()
    {
        if (_loaded)
            return;
        _loaded = true;
        var names = (await Executors.Load()).Select(e => e.Title).ToList();
        string? now = _executor.SelectedItem as string;
        if (now is not null && !names.Contains(now))
            names.Add(now);
        _executor.ItemsSource = names;
        _executor.SelectedItem = now ?? names[0];
    }

    public override string? Save()
    {
        var s = App.Settings;
        s.SyncEnabled = _sync.IsChecked == true && _executor.SelectedItem is string;
        s.Executor = s.SyncEnabled ? (string)_executor.SelectedItem! : "";
        s.CheckUpdates = _updates.IsChecked == true;
        s.Reinstall = _fresh.IsChecked == true;
        try
        {
            if (_links.IsChecked == true != Links.Mine())
                Links.Take(_links.IsChecked == true);
        }
        catch (RobloxException ex) { return ex.Message; }
        return null;
    }
}
