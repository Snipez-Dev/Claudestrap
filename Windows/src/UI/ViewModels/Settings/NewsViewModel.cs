using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.Windows.Threading;

namespace Claudestrap.UI.ViewModels.Settings
{
    public sealed partial class NewsViewModel : ObservableObject
    {
        private static readonly string FeedUrl = $"https://api.github.com/repos/{App.ProjectRepository}/releases?per_page=20";

        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMinutes(30) };
        private bool _busy;

        private static string CachePath => Path.Combine(Paths.Base, "news_releases.json");

        [ObservableProperty] private ObservableCollection<NewsItem> newsItems = new();
        [ObservableProperty] private string lastUpdatedText = "Loading...";
        [ObservableProperty] private bool isLoading = true;

        public NewsViewModel()
        {
            _timer.Tick += async (_, _) => await RefreshAsync();
            _ = RefreshAsync();
        }

        public void SetActive(bool active) => _timer.IsEnabled = active;

        private async Task RefreshAsync()
        {
            if (_busy) return;
            _busy = true;

            try
            {
                List<ReleaseNews.Entry> entries;
                bool offline = false;

                try
                {
                    string json = await App.HttpClient.GetStringAsync(FeedUrl);
                    entries = ReleaseNews.Parse(json);
                    await File.WriteAllTextAsync(CachePath, json);
                }
                catch (Exception ex) when (File.Exists(CachePath))
                {
                    App.Logger.WriteException("NewsViewModel::Refresh", ex);
                    entries = ReleaseNews.Parse(await File.ReadAllTextAsync(CachePath));
                    offline = true;
                }

                NewsItems = new(entries.Select(x => new NewsItem { Title = x.Title, Date = x.Date, Content = x.Content, Url = x.Url }));
                LastUpdatedText = offline ? "Could not reach GitHub, showing saved news" : $"Last updated: {DateTime.Now:g}";
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("NewsViewModel::Refresh", ex);
                LastUpdatedText = $"Could not load news: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
                _busy = false;
            }
        }
    }
}
