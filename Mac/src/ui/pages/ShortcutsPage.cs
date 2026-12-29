using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Claudestrap.Ui.Pages;

public class ShortcutsPage : Page
{
    private readonly TextBox _place = new() { PlaceholderText = "Place ID or link of the game" };
    private readonly StackPanel _list = new();
    private bool _busy;

    public ShortcutsPage()
    {
        var add = Btn("Add", Add);
        add.Classes.Add("primary");
        add.Margin = new(8, 0, 0, 0);
        add.VerticalAlignment = VerticalAlignment.Stretch;
        add.VerticalContentAlignment = VerticalAlignment.Center;
        Grid.SetColumn(add, 1);
        _place.KeyDown += (_, e) => { if (e.Key == Key.Enter) Add(); };
        Body.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new(0, 0, 0, 12), Children = { _place, add } });
        Body.Children.Add(_list);
    }

    public override void Shown()
    {
        _list.Children.Clear();
        if (App.Settings.Games.Count == 0)
            _list.Children.Add(new TextBlock { Text = "No games saved yet. Add one to start it directly or to put it on your desktop.", Classes = { "soft" }, TextWrapping = TextWrapping.Wrap });

        foreach (var g in App.Settings.Games.ToList())
        {
            var icon = HistoryPage.IconBox(g.Icon);
            var name = new TextBlock { Text = g.Name, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            var play = Btn("Play", () => Host?.Play(new Target(g.PlaceId)));
            play.Classes.Add("primary");
            var buttons = Row(Btn("Remove", () => Remove(g)), Btn("To desktop", () => Create(g)), play);
            buttons.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(name, 1);
            Grid.SetColumn(buttons, 2);
            _list.Children.Add(new Border { Classes = { "box" }, Child = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Children = { icon, name, buttons } } });
        }
    }

    private void Remove(SavedGame g)
    {
        App.Settings.Games.Remove(g);
        App.SaveSettings();
        Shown();
    }

    private async void Add()
    {
        if (_busy)
            return;
        if (Launch.PlaceFrom(_place.Text ?? "") is not { } place)
        {
            Host?.Say("That is not a place ID or game link.", true);
            return;
        }
        if (App.Settings.Games.Any(g => g.PlaceId == place))
        {
            Host?.Say("This game is already on the list.", true);
            return;
        }

        _busy = true;
        try
        {
            App.Settings.Games.Add(await Shortcuts.Find(place));
            App.SaveSettings();
            _place.Text = "";
            Shown();
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or RobloxException or JsonException)
        {
            App.Logger.WriteException("ShortcutsPage::Add", ex);
            Host?.Say(ex is RobloxException ? ex.Message : "The game could not be loaded.", true);
        }
        finally { _busy = false; }
    }

    private async void Create(SavedGame g)
    {
        try
        {
            string app = await Shortcuts.Create(g, Path.Combine(Paths.Home, "Desktop"));
            Host?.Say($"{Path.GetFileNameWithoutExtension(app)} is on your desktop");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or RobloxException)
        {
            App.Logger.WriteException("ShortcutsPage::Create", ex);
            Host?.Say(ex.Message, true);
        }
    }
}
