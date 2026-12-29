using Avalonia.Controls;
using Avalonia.Interactivity;
using Claudestrap.Ui.Pages;

namespace Claudestrap.Ui;

public partial class SettingsWindow : Window
{
    private const string Editor = "FastFlag Editor";
    private readonly Dictionary<string, (string Info, Func<Page> Make)> _known;
    private readonly Dictionary<string, Page> _pages = new();
    private string _page = "";
    private int _said;

    public SettingsWindow() : this("Deployment") { }

    public SettingsWindow(string page)
    {
        InitializeComponent();
        Drag.Enable(this, 100);
        Logo.Source = MainWindow.LoadLogo(this);
        ActualThemeVariantChanged += (_, _) => Logo.Source = MainWindow.LoadLogo(this);
        AppVersion.Text = "v" + App.Version;

        var flags = new FlagSet();
        _known = new()
        {
            ["Continue Playing"] = ("Continue where you left off.", () => new HistoryPage()),
            ["Integrations"] = ("Connect Claudestrap with Discord and your own programs.", () => new IntegrationsPage()),
            ["Deployment"] = ("Configure what Claudestrap should do when launching Roblox.", () => new DeploymentPage()),
            ["Appearance"] = ("Configure how Claudestrap should look.", () => new AppearancePage()),
            ["Browser"] = ("Find a server by ping or player count. Region and age come from rovalra.com.", () => new BrowserPage()),
            ["FastFlag Settings"] = ("Options that Roblox still accepts. They apply on the next launch.", () => new FlagsPage(flags)),
            [Editor] = ("Edit your FastFlags as JSON. Roblox ignores flags that are not on its allowlist.", () => new EditorPage(flags)),
            ["Global"] = ("Change Roblox's own settings without starting a game.", () => new GlobalPage()),
            ["Mods"] = ("Replace cursors, sounds, fonts and textures of Roblox.", () => new ModsPage()),
            ["Shortcuts"] = ("Start your games directly or put them on your desktop.", () => new ShortcutsPage()),
            ["News"] = ("Latest updates and announcements.", () => new NewsPage()),
            ["Help"] = ("Answers to common problems.", () => new HelpPage()),
            ["About"] = ("Version and links.", () => new AboutPage())
        };

        foreach (var nav in NavItems())
            nav.IsCheckedChanged += (_, _) => { if (nav.IsChecked == true) Open((string)nav.Tag!); };
        Check(page);
    }

    private IEnumerable<RadioButton> NavItems() => Nav.Children.Concat(Foot.Children).OfType<RadioButton>();

    private void Check(string page) => NavItems().First(n => (string)n.Tag! == page).IsChecked = true;

    private void Open(string name)
    {
        if (_page == name)
            return;
        if (_page == Editor && ((EditorPage)_pages[Editor]).Read() is { } error)
        {
            Say(error, true);
            Check(Editor);
            return;
        }

        _page = name;
        if (!_pages.TryGetValue(name, out var page))
            _pages[name] = page = _known[name].Make();
        PageTitle.Text = name;
        PageInfo.Text = _known[name].Info;
        Holder.Content = page;
        page.Shown();
    }

    public async void Say(string text, bool error = false)
    {
        int id = ++_said;
        Status.Text = text;
        Status.Classes.Set("bad", error);
        await Task.Delay(error ? 6000 : 2500);
        if (id == _said)
            Status.Text = "";
    }

    public void Play(Target target) => Close(target);

    private void CloseClick(object? sender, RoutedEventArgs e) => Close(null);

    private void SaveClick(object? sender, RoutedEventArgs e)
    {
        string? error = _page == Editor ? ((EditorPage)_pages[Editor]).Read() : null;
        if (error is null)
        {
            foreach (var page in _pages.Values)
                error = page.Save() ?? error;
            App.SaveSettings();
        }
        Say(error ?? "Settings saved", error is not null);
    }
}
