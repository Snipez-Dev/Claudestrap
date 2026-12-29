using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Claudestrap.Models.APIs.Roblox;
using Claudestrap.Utility;

namespace Claudestrap.Ui.Pages;

public class BrowserPage : Page
{
    private static readonly JsonSerializerOptions Opts = new() { PropertyNameCaseInsensitive = true };
    private readonly TextBox _place = new() { PlaceholderText = "Place ID or link of the game", Text = App.Settings.BrowserPlace };
    private readonly TextBlock _state = new() { Classes = { "soft" }, Text = "Enter a game and click Search.", Margin = new Thickness(0, 10) };
    private readonly ComboBox _sort;
    private readonly Button _closest;
    private readonly StackPanel _list = new();
    private List<Server> _servers = new();
    private long _loaded;
    private bool _busy;
    private readonly Dictionary<string, ServerDetails> _details = new();

    public BrowserPage()
    {
        _sort = Combo(new[] { "Lowest ping", "Fewest players", "Most players" }, "Lowest ping", _ => Fill());
        _closest = Btn("Join closest", () => { if (ServerPicker.Closest(_servers, Watcher.Current?.JobId) is { } s) Join(s); });
        _closest.IsEnabled = false;
        var search = Btn("Search", Load);
        search.Classes.Add("primary");
        _place.KeyDown += (_, e) => { if (e.Key == Key.Enter) Load(); };

        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { _place, search } };
        search.Margin = new Thickness(8, 0, 0, 0);
        search.VerticalAlignment = VerticalAlignment.Stretch;
        search.VerticalContentAlignment = VerticalAlignment.Center;
        Grid.SetColumn(search, 1);
        var bar = new DockPanel { Children = { Right(Row(_sort, _closest)), _state } };
        bar.Margin = new Thickness(0, 8, 0, 4);
        Body.Children.Add(top);
        Body.Children.Add(bar);
        Body.Children.Add(_list);
    }

    private static Control Right(Control c)
    {
        DockPanel.SetDock(c, Dock.Right);
        return c;
    }

    private async void Load()
    {
        if (_busy)
            return;
        if (Launch.PlaceFrom(_place.Text ?? "") is not { } place)
        {
            _state.Text = "That is not a place ID or game link.";
            return;
        }

        _busy = true;
        _state.Text = "Loading servers...";
        try
        {
            using var res = await Api.Http.GetAsync($"https://games.roblox.com/v1/games/{place}/servers/Public?limit=100&excludeFullGames=false");
            if (res.StatusCode == HttpStatusCode.TooManyRequests)
            {
                _state.Text = "Roblox limits the requests. Wait a minute and try again.";
                return;
            }
            if (res.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound)
            {
                _state.Text = "Roblox does not know this game.";
                return;
            }
            res.EnsureSuccessStatusCode();
            _servers = JsonSerializer.Deserialize<ServerResponse>(await res.Content.ReadAsStringAsync(), Opts)?.Data ?? new();
            _loaded = place;
            App.Settings.BrowserPlace = place.ToString();
            App.SaveSettings();
            _state.Text = _servers.Count == 0 ? "No public servers found." : $"{_servers.Count} servers";
            Fill();
            await LoadDetails(place);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            App.Logger.WriteException("BrowserPage", ex);
            _state.Text = "The servers could not be loaded.";
        }
        finally { _busy = false; }
    }

    private async Task LoadDetails(long place)
    {
        try
        {
            foreach (var (id, info) in await ServerDetails.Load(Api.Http, place, _servers.Select(s => s.Id).Where(id => !_details.ContainsKey(id)).ToList()))
                _details[id] = info;
            Fill();
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException) { App.Logger.WriteLine("BrowserPage::LoadDetails", ex.Message); }
    }

    internal void Fill(List<Server>? servers = null)
    {
        _servers = servers ?? _servers;
        var closest = ServerPicker.Closest(_servers, Watcher.Current?.JobId);
        _closest.IsEnabled = closest is not null;
        _list.Children.Clear();

        var sorted = (_sort.SelectedItem as string) switch
        {
            "Fewest players" => _servers.OrderBy(s => s.Playing),
            "Most players" => _servers.OrderByDescending(s => s.Playing),
            _ => _servers.OrderBy(s => s.Ping <= 0).ThenBy(s => s.Ping)
        };
        foreach (var s in sorted)
        {
            var join = Btn("Join", () => Join(s));
            join.IsEnabled = s.Playing < s.MaxPlayers && s.Id != Watcher.Current?.JobId;
            _details.TryGetValue(s.Id, out var info);
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("62,62,*,84,64,Auto") };
            var cells = new Control[]
            {
                new TextBlock { Text = $"{s.Playing} / {s.MaxPlayers}" },
                new TextBlock { Text = s.Ping > 0 ? $"{s.Ping} ms" : "no ping" },
                new TextBlock { Text = info?.Region ?? "", TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 8, 0) },
                new TextBlock { Text = info?.Age(DateTime.UtcNow) ?? "" },
                new Border { Classes = { "tag" }, IsVisible = s == closest, HorizontalAlignment = HorizontalAlignment.Left, Child = new TextBlock { Text = "Closest" } },
                join
            };
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i].VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(cells[i], i);
                row.Children.Add(cells[i]);
            }
            _list.Children.Add(new Border { Classes = { "box" }, Padding = new Thickness(16, 7), Child = row });
        }
    }

    private void Join(Server s) => Host?.Play(new Target(_loaded, s.Id));
}
