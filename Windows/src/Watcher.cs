using Claudestrap.AppData;
using Claudestrap.Integrations;
using Claudestrap.Models;
using Claudestrap.UI.Elements.ContextMenu;

namespace Claudestrap
{
    public class Watcher : IDisposable
    {
        private readonly InterProcessLock _lock = new("Watcher");

        private readonly WatcherData? _watcherData;

        private readonly NotifyIconWrapper? _notifyIcon;

        public readonly ActivityWatcher? ActivityWatcher;

        public readonly DiscordRichPresence? RichPresence;

        public readonly IntegrationWatcher? IntegrationWatcher;

        public static bool NeedsActivity
        {
            get
            {
                var s = App.Settings.Prop;
                return s.EnableActivityTracking || s.Crosshair || s.OverlaysEnabled || s.MotionBlurOverlay
                    || s.IngameChatDiscord || (s.UsePlaceId && s.InGameResolution is not null);
            }
        }

        public Watcher()
        {
            const string LOG_IDENT = "Watcher";

            if (!_lock.IsAcquired)
            {
                App.Logger.WriteLine(LOG_IDENT, "Watcher instance already exists");
                return;
            }

            string? watcherDataArg = App.LaunchSettings.WatcherFlag.Data;

#if DEBUG
            if (String.IsNullOrEmpty(watcherDataArg))
            {
                string path = new RobloxPlayerData().ExecutablePath;
                using var gameClientProcess = Process.Start(path);

                _watcherData = new() { ProcessId = gameClientProcess.Id };
            }
#else
            if (String.IsNullOrEmpty(watcherDataArg))
                throw new Exception("Watcher data not specified");
#endif

            if (!String.IsNullOrEmpty(watcherDataArg))
                _watcherData = JsonSerializer.Deserialize<WatcherData>(Encoding.UTF8.GetString(Convert.FromBase64String(watcherDataArg)));

            if (_watcherData is null)
                throw new Exception("Watcher data is invalid");

            if (NeedsActivity)
            {
                ActivityWatcher = new(_watcherData.LogFile);

                bool tracking = App.Settings.Prop.EnableActivityTracking;

                if (tracking)
                    ActivityWatcher.OnGameLeave += (_, _) => ServerHistoryFile.Add(ActivityWatcher.History[0]);

                if (tracking && App.Settings.Prop.UseDisableAppPatch)
                {
                    ActivityWatcher.OnAppClose += delegate
                    {
                        App.Logger.WriteLine(LOG_IDENT, "Received desktop app exit, closing Roblox");
                        CloseProcess(_watcherData.ProcessId);
                    };
                }

                if (tracking && App.Settings.Prop.UseDiscordRichPresence)
                    RichPresence = new(ActivityWatcher);


                IntegrationWatcher = new IntegrationWatcher(ActivityWatcher);
            }

            _notifyIcon = new(this);
        }

        public void KillRobloxProcess() => CloseProcess(_watcherData!.ProcessId, true);

        public void CloseProcess(int pid, bool force = false)
        {
            const string LOG_IDENT = "Watcher::CloseProcess";

            try
            {
                using var process = Process.GetProcessById(pid);

                App.Logger.WriteLine(LOG_IDENT, $"Killing process '{process.ProcessName}' (pid={pid}, force={force})");

                if (process.HasExited)
                {
                    App.Logger.WriteLine(LOG_IDENT, $"PID {pid} has already exited");
                    return;
                }

                if (force)
                    process.Kill();
                else
                    process.CloseMainWindow();
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"PID {pid} could not be closed");
                App.Logger.WriteException(LOG_IDENT, ex);
            }
        }

        public async Task Run()
        {
            if (!_lock.IsAcquired || _watcherData is null)
                return;

            if (ActivityWatcher is not null)
                _ = RunActivityWatcherAsync();

            var diagnostics = App.Settings.Prop.CaptureHangDiagnostics
                ? new ClientHangDiagnostics(_watcherData.LogFile) : null;

            try
            {
                using var process = Process.GetProcessById(_watcherData.ProcessId);
                int cleanInterval = RobloxMemoryCleaner.IntervalSeconds;
                var sinceClean = Stopwatch.StartNew();

                while (!process.HasExited)
                {
                    if (cleanInterval > 0 && sinceClean.Elapsed.TotalSeconds >= cleanInterval)
                    {
                        RobloxMemoryCleaner.CleanAllRobloxMemory();
                        sinceClean.Restart();
                    }

                    if (diagnostics is not null) await diagnostics.ObserveAsync(process);
                    await Task.Delay(2000);
                }
            }
            catch (ArgumentException)
            {
                // The client may have exited before the watcher acquired it.
            }

            if (_watcherData.AutoclosePids is not null)
            {
                foreach (int pid in _watcherData.AutoclosePids)
                    CloseProcess(pid);
            }

            if (App.LaunchSettings.TestModeFlag.Active)
                Process.Start(Paths.Process, "-settings -testmode");
        }

        private async Task RunActivityWatcherAsync()
        {
            try
            {
                await ActivityWatcher!.StartAsync();
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("Watcher::RunActivityWatcherAsync", ex);
            }
        }

        public void Dispose()
        {
            App.Logger.WriteLine("Watcher::Dispose", "Disposing Watcher");

            if (App.Settings.Prop.EnableActivityTracking && ActivityWatcher?.InGame == true)
            {
                ActivityWatcher.Data.TimeLeft = DateTime.Now;
                ServerHistoryFile.Add(ActivityWatcher.Data);
            }

            IntegrationWatcher?.Dispose();
            ActivityWatcher?.Dispose();
            _notifyIcon?.Dispose();
            RichPresence?.Dispose();

            GC.SuppressFinalize(this);
        }
    }
}
