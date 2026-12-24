using Avalonia.Controls;
using Avalonia.Media;
using Claudestrap.Utility;

namespace Claudestrap.Ui.Pages;

public class NewsPage : Page
{
    private const string Feed = "https://api.github.com/repos/Snipez-Dev/Claudestrap/releases?per_page=20";
    private readonly TextBlock _state = new() { Classes = { "soft" }, Text = "Loading...", Margin = new(0, 0, 0, 12) };
    private readonly StackPanel _list = new();
    private bool _loaded;

    public NewsPage()
    {
        Body.Children.Add(_state);
        Body.Children.Add(_list);
    }

    public override async void Shown()
    {
        if (_loaded)
            return;
        _loaded = true;
        try
        {
            string json;
            try
            {
                json = await Api.Http.GetStringAsync(Feed);
                File.WriteAllText(Paths.News, json);
                _state.Text = $"Last updated: {DateTime.Now:HH:mm}";
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException && File.Exists(Paths.News))
            {
                json = File.ReadAllText(Paths.News);
                _state.Text = "Could not reach GitHub, showing saved news";
            }
            Fill(ReleaseNews.Parse(json));
        }
        catch (Exception ex)
        {
            App.Logger.WriteException("NewsPage", ex);
            _state.Text = "Could not load news. Check your connection.";
            _loaded = false;
        }
    }

    internal void Fill(List<ReleaseNews.Entry> entries)
    {
        _list.Children.Clear();
        foreach (var e in entries)
        {
            _list.Children.Add(new Border
            {
                Classes = { "box" },
                Child = new StackPanel
                {
                    Spacing = 6,
                    Children =
                    {
                        new TextBlock { Text = e.Title, FontSize = 16, FontWeight = FontWeight.Bold },
                        new TextBlock { Text = e.Date.ToString("MMMM dd, yyyy"), Classes = { "soft" } },
                        new TextBlock { Text = e.Content, FontSize = 13, TextWrapping = TextWrapping.Wrap },
                        Btn("Open on GitHub", () => Open(e.Url))
                    }
                }
            });
        }
    }
}
