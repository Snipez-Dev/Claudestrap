using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace Claudestrap.Ui.Pages;

public class IntegrationsPage : Page
{
    private readonly ToggleSwitch _tracking, _notice, _discord, _join, _creator;
    private readonly StackPanel _programs = new();
    private readonly List<Helper> _list;

    public IntegrationsPage()
    {
        var s = App.Settings;
        _list = s.Programs.Select(p => new Helper { Name = p.Name, Path = p.Path, Args = p.Args, AutoClose = p.AutoClose }).ToList();

        Head("Activity tracking");
        Card("Enable activity tracking", "Detects the game you play. Needed for Continue Playing, the notification and Discord.", _tracking = Toggle(s.Tracking));
        Card("Join-game notification", "Shows the game and its server location when you join. The location comes from ipinfo.io.", _notice = Toggle(s.JoinNotice));

        Head("Discord");
        Card("Show game activity", "Shows the game you play on your Discord profile. The Discord app has to be running.", _discord = Toggle(s.Discord));
        Card("Allow activity joining", "Adds a button that lets others join your public server.", _join = Toggle(s.DiscordJoin));
        Card("Game creator", "Shows who made the game.", _creator = Toggle(s.DiscordCreator));

        Head("Your own programs");
        Card("Start programs with Roblox", "They start when you launch Roblox through Claudestrap.", Btn("Add", Add));
        Body.Children.Add(_programs);
        ShowPrograms();

        _tracking.IsCheckedChanged += (_, _) => Lock();
        _discord.IsCheckedChanged += (_, _) => Lock();
        Lock();
    }

    private void Lock()
    {
        bool on = _tracking.IsChecked == true;
        _notice.IsEnabled = _discord.IsEnabled = on;
        _join.IsEnabled = _creator.IsEnabled = on && _discord.IsChecked == true;
    }

    private async void Add()
    {
        if (TopLevel.GetTopLevel(this) is not { } top)
            return;
        var start = await top.StorageProvider.TryGetFolderFromPathAsync("/Applications");
        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Pick a program", SuggestedStartLocation = start,
            FileTypeFilter = new[] { new FilePickerFileType("Programs") { AppleUniformTypeIdentifiers = new[] { "com.apple.application-bundle" }, Patterns = new[] { "*.app" } } }
        });
        if (files.FirstOrDefault()?.TryGetLocalPath() is not { } path || _list.Any(p => p.Path == path))
            return;
        _list.Add(new Helper { Name = Path.GetFileNameWithoutExtension(path.TrimEnd('/')), Path = path });
        ShowPrograms();
    }

    private void ShowPrograms()
    {
        _programs.Children.Clear();
        foreach (var p in _list)
        {
            var args = new TextBox { Text = p.Args, PlaceholderText = "Launch arguments (optional)" };
            args.TextChanged += (_, _) => p.Args = args.Text ?? "";
            _programs.Children.Add(new Border
            {
                Classes = { "box" },
                Child = new StackPanel
                {
                    Spacing = 8,
                    Children =
                    {
                        new DockPanel
                        {
                            Children =
                            {
                                Dock(Btn("Remove", () => { _list.Remove(p); ShowPrograms(); })),
                                new StackPanel { Children = { new TextBlock { Text = p.Name, FontWeight = FontWeight.SemiBold }, new TextBlock { Text = p.Path, Classes = { "soft" } } } }
                            }
                        },
                        args,
                        Row(Toggle(p.AutoClose, on => p.AutoClose = on), new TextBlock { Text = "Close it together with Roblox", VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center })
                    }
                }
            });
        }
    }

    private static Button Dock(Button b)
    {
        DockPanel.SetDock(b, Avalonia.Controls.Dock.Right);
        return b;
    }

    public override string? Save()
    {
        var s = App.Settings;
        s.Tracking = _tracking.IsChecked == true;
        s.JoinNotice = _notice.IsChecked == true;
        s.Discord = _discord.IsChecked == true;
        s.DiscordJoin = _join.IsChecked == true;
        s.DiscordCreator = _creator.IsChecked == true;
        s.Programs = _list.ToList();

        if (!s.Discord || !s.Tracking)
            Discord.Close();
        else if (Watcher.Current is { } now)
            Discord.Show(now);
        return null;
    }
}
