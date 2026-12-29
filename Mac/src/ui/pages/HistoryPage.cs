using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace Claudestrap.Ui.Pages;

public class HistoryPage : Page
{
    private static readonly Dictionary<string, Bitmap> Icons = new();

    public HistoryPage()
    {
        AttachedToVisualTree += (_, _) => Watcher.Changed += Refresh;
        DetachedFromVisualTree += (_, _) => Watcher.Changed -= Refresh;
    }

    private void Refresh() => Dispatcher.UIThread.Post(Shown);

    public override void Shown()
    {
        Body.Children.Clear();
        var games = History.All.GroupBy(History.Key).Select(g => g.First()).ToList();
        if (games.Count == 0)
        {
            Body.Children.Add(new StackPanel
            {
                Margin = new Thickness(0, 90, 0, 0), Spacing = 4,
                Children =
                {
                    new TextBlock { Text = "No history yet", FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center },
                    new TextBlock { Text = App.Settings.Tracking ? "Games you play while Claudestrap is running will appear here." : "Turn on activity tracking under Integrations.", Classes = { "soft" }, HorizontalAlignment = HorizontalAlignment.Center }
                }
            });
            return;
        }

        foreach (var v in games)
            Body.Children.Add(Entry(v));
        var clear = Btn("Clear history", async () =>
        {
            if (Host is { } host && await Ask.Show(host, "Delete the list of games you played?", "Delete"))
            {
                History.Clear();
                Shown();
            }
        });
        clear.Margin = new Thickness(0, 6, 0, 0);
        Body.Children.Add(clear);
    }

    private Border Entry(Visit v)
    {
        var icon = IconBox(v.Icon);

        var buttons = Row();
        if (v == Watcher.Current)
        {
            if (v.Kind == ServerKind.Public)
                buttons.Children.Add(Btn("Copy invite", () => CopyInvite(v)));
            buttons.Children.Add(new Border { Classes = { "tag" }, Child = new TextBlock { Text = "Playing now" } });
        }
        else
        {
            if (v.Kind == ServerKind.Public || v.AccessCode.Length > 0)
                buttons.Children.Add(Btn("Same server", () => Host?.Play(new Target(v.PlaceId, v.JobId, v.AccessCode))));
            var play = Btn("Play", () => Host?.Play(new Target(v.PlaceId)));
            play.Classes.Add("primary");
            buttons.Children.Add(play);
        }
        buttons.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(buttons, 2);

        var text = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0),
            Children =
            {
                new TextBlock { Text = v.Name.Length > 0 ? v.Name : $"Place {v.PlaceId}", FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
                new TextBlock { Text = Details(v) + Total(v), Classes = { "soft" }, TextTrimming = TextTrimming.CharacterEllipsis }
            }
        };
        Grid.SetColumn(text, 1);
        return new Border { Classes = { "box" }, Child = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Children = { icon, text, buttons } } };
    }

    public static Border IconBox(string url)
    {
        var icon = new Border { Width = 48, Height = 48, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 14, 0), Background = new SolidColorBrush(Colors.Gray, .15) };
        _ = LoadIcon(url, icon);
        return icon;
    }

    private async void CopyInvite(Visit v)
    {
        if (TopLevel.GetTopLevel(this)?.Clipboard is not { } clip)
            return;
        await clip.SetTextAsync(Launch.WebLink(v.PlaceId, v.JobId));
        Host?.Say("Invite link copied");
    }

    private static string Total(Visit v)
    {
        var t = TimeSpan.FromMinutes(History.Time.GetValueOrDefault(History.Key(v)));
        return t.TotalMinutes < 1 ? "" : t.TotalHours >= 1 ? $", total {(int)t.TotalHours} h {t.Minutes} min" : $", total {(int)t.TotalMinutes} min";
    }

    private static string Details(Visit v)
    {
        string when = v.Joined.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
        if (v.Left is { } left)
        {
            var t = left - v.Joined;
            when += t.TotalHours >= 1 ? $", {(int)t.TotalHours} h {t.Minutes} min" : $", {Math.Max(1, (int)t.TotalMinutes)} min";
        }
        return v.Kind == ServerKind.Public ? when : $"{when}, {v.Kind.ToString().ToLower()} server";
    }

    private static async Task LoadIcon(string url, Border target)
    {
        if (url.Length == 0)
            return;
        try
        {
            if (!Icons.TryGetValue(url, out var bmp))
                Icons[url] = bmp = new Bitmap(new MemoryStream(await Api.Http.GetByteArrayAsync(url)));
            target.Background = new ImageBrush(bmp) { Stretch = Stretch.UniformToFill };
        }
        catch (Exception ex) { App.Logger.WriteLine("HistoryPage::LoadIcon", ex.Message); }
    }
}
