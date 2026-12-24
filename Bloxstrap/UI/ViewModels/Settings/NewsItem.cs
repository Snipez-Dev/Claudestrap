namespace Claudestrap.UI.ViewModels.Settings
{
    public class NewsItem
    {
        public string Title { get; init; } = "";
        public DateTime Date { get; init; }
        public string Content { get; init; } = "";
        public string Url { get; init; } = "";
        public bool IsNew => (DateTime.Now - Date).TotalDays <= 3;
    }
}
