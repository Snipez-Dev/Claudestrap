using System.Windows.Forms;

namespace Claudestrap.Models.Persistable
{
    public class State
    {
        public bool TestModeWarningShown { get; set; } = false;

        public bool ShowBloxshadeWarning { get; set; } = false;

        public bool IgnoreOutdatedChannel { get; set; } = false;

        public bool WatcherRunning { get; set; } = false;

        public bool PromptWebView2Install { get; set; } = true;

        public int LastPage { get; set; } = 0;

        public AppState Player { get; set; } = new();

        public AppState Studio { get; set; } = new();

        public WindowState SettingsWindow { get; set; } = new();

        public List<string> ModManifest { get; set; } = new();

        public List<string>? StudioModManifest { get; set; }

        public bool ForceReinstall { get; set; } = false;

        public bool? SkyboxApplied { get; set; }
    }
}