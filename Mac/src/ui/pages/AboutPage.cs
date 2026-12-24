namespace Claudestrap.Ui.Pages;

public class AboutPage : Page
{
    public AboutPage()
    {
        Card("Claudestrap for Mac", $"Version {App.Version}", Btn("GitHub", () => Open("https://github.com/Snipez-Dev/Claudestrap")));
        Card("Log file", "Attach it when you report a problem.", Btn("Show", () => Open("-R", Paths.Log)));
        Card("Fan project", "Not affiliated with Roblox or Anthropic. Fork of Bloxstrap, MIT license.");
    }
}
