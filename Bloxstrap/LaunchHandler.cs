using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Claudestrap.Integrations;
using Claudestrap.UI.Elements.Dialogs;
using Claudestrap.UI.ViewModels.Settings;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace Claudestrap
{
    public static class LaunchHandler
    {
        public static void ProcessNextAction(NextAction action, bool isUnfinishedInstall = false)
        {
            const string LOG_IDENT = "LaunchHandler::ProcessNextAction";

            switch (action)
            {
                case NextAction.LaunchSettings:
                    App.Logger.WriteLine(LOG_IDENT, "Opening settings");
                    LaunchSettings();
                    break;

                case NextAction.LaunchRoblox:
                    App.Logger.WriteLine(LOG_IDENT, "Opening Roblox");
                    LaunchRoblox(LaunchMode.Player);
                    break;

                case NextAction.LaunchRobloxStudio:
                    App.Logger.WriteLine(LOG_IDENT, "Opening Roblox Studio");
                    LaunchRoblox(LaunchMode.Studio);
                    break;

                case NextAction.LaunchRobloxDiagnostic:
                    App.Logger.WriteLine(LOG_IDENT, "Opening Roblox without Claudestrap mods and FastFlags");
                    LaunchRoblox(LaunchMode.Player, true);
                    break;

                default:
                    App.Logger.WriteLine(LOG_IDENT, "Closing");
                    App.Terminate(isUnfinishedInstall ? ErrorCode.ERROR_INSTALL_USEREXIT : ErrorCode.ERROR_SUCCESS);
                    break;
            }
        }

        public static async Task ProcessLaunchArgs()
        {
            const string LOG_IDENT = "LaunchHandler::ProcessLaunchArgs";
            if (App.LaunchSettings.UninstallFlag.Active)
            {
                App.Logger.WriteLine(LOG_IDENT, "Opening uninstaller");
                LaunchUninstaller();
            }
            else if (App.LaunchSettings.MenuFlag.Active)
            {
                App.Logger.WriteLine(LOG_IDENT, "Opening settings");
                LaunchSettings();
            }
            else if (App.LaunchSettings.WatcherFlag.Active)
            {
                App.Logger.WriteLine(LOG_IDENT, "Opening watcher");
                LaunchWatcher();
            }
            else if (App.LaunchSettings.MultiInstanceHolderFlag.Active)
            {
                App.Logger.WriteLine(LOG_IDENT, "Starting multi-instance holder");
                LaunchMultiInstanceHolder();
            }
            else if (App.LaunchSettings.RobloxLaunchMode != LaunchMode.None)
            {
                App.Logger.WriteLine(LOG_IDENT, $"Opening bootstrapper ({App.LaunchSettings.RobloxLaunchMode})");
                LaunchRoblox(App.LaunchSettings.RobloxLaunchMode);
            }
            else if (App.LaunchSettings.BloxshadeFlag.Active)
            {
                App.Logger.WriteLine(LOG_IDENT, "Opening Bloxshade");
                LaunchBloxshadeConfig();
            }
            else if (!App.LaunchSettings.QuietFlag.Active)
            {
                App.Logger.WriteLine(LOG_IDENT, "Opening menu");
                await LaunchMenu();
            }
            else
            {
                App.Logger.WriteLine(LOG_IDENT, "Closing - quiet flag active");
                App.Terminate();
            }
        }

        public static async Task LaunchInstaller()
        {
            var interlock = new InterProcessLock("Installer");

            try
            {
                if (!interlock.IsAcquired)
                {
                    Frontend.ShowMessageBox(Strings.Dialog_AlreadyRunning_Installer, MessageBoxImage.Stop);
                    App.Terminate();
                    return;
                }

                if (App.LaunchSettings.UninstallFlag.Active)
                {
                    Frontend.ShowMessageBox(Strings.Bootstrapper_FirstRunUninstall, MessageBoxImage.Error);
                    App.Terminate(ErrorCode.ERROR_INVALID_FUNCTION);
                    return;
                }

                if (App.LaunchSettings.QuietFlag.Active)
                {
                    var installer = new Installer();

                    if (!installer.CheckInstallLocation())
                        App.Terminate(ErrorCode.ERROR_INSTALL_FAILURE);

                    installer.DoInstall();
                    interlock.Dispose();

                    await ProcessLaunchArgs();
                }
                else
                {
#if QA_BUILD
                    Frontend.ShowMessageBox(
                        "You are about to install a QA build of Claudestrap. The red window border indicates that this is a QA build.\n\n" +
                        "QA builds are handled completely separately of your standard installation, like a virtual environment.",
                        MessageBoxImage.Information);
#endif

                    new LanguageSelectorDialog().ShowDialog();

                    var installer = new UI.Elements.Installer.MainWindow();
                    installer.ShowDialog();
                    interlock.Dispose();

                    ProcessNextAction(installer.CloseAction, !installer.Finished);
                }
            }
            finally
            {
                interlock.Dispose();
            }
        }

        public static void LaunchUninstaller()
        {
            using var interlock = new InterProcessLock("Uninstaller");

            if (!interlock.IsAcquired)
            {
                Frontend.ShowMessageBox(Strings.Dialog_AlreadyRunning_Uninstaller, MessageBoxImage.Stop);
                App.Terminate();
                return;
            }

            bool confirmed;
            bool keepData = true;

            if (App.LaunchSettings.QuietFlag.Active)
            {
                confirmed = true;
            }
            else
            {
                var dialog = new UninstallerDialog();
                dialog.ShowDialog();

                confirmed = dialog.Confirmed;
                keepData = dialog.KeepData;
            }

            if (!confirmed)
            {
                App.Terminate();
                return;
            }

            Installer.DoUninstall(keepData);

            Frontend.ShowMessageBox(Strings.Bootstrapper_SuccessfullyUninstalled, MessageBoxImage.Information);
            App.Terminate();
        }

        public static void LaunchSettings()
        {
            const string LOG_IDENT = "LaunchHandler::LaunchSettings";

            using var interlock = new InterProcessLock("Settings");

            if (interlock.IsAcquired)
            {
                bool showAlreadyRunningWarning = Process.GetProcessesByName(App.ProjectName).Length > 1
                    && RobloxProcessDetector.IsAnyRunning();

                var window = new UI.Elements.Settings.MainWindow(showAlreadyRunningWarning);
                window.ShowDialog();
            }
            else
            {
                App.Logger.WriteLine(LOG_IDENT, "Found an already existing menu window");

                var process = Utilities.GetProcessesSafe()
                    .FirstOrDefault(x => x.MainWindowTitle == Strings.Menu_Title);

                if (process is not null && process.MainWindowHandle != IntPtr.Zero)
                {
                    PInvoke.SetForegroundWindow(new HWND(process.MainWindowHandle));
                }

                App.Terminate();
            }
        }

        public static Task LaunchMenu()
        {
            var dialog = new LaunchMenuDialog();
            dialog.ContentRendered += async (_, _) =>
            {
#if (!DEBUG || DEBUG_UPDATER) && !QA_BUILD
                if (App.Settings.Prop.CheckForUpdates && !App.LaunchSettings.UpgradeFlag.Active)
                    await GithubUpdater.CheckForUpdateAsync(quiet: false);
#endif
            };
            dialog.ShowDialog();
            ProcessNextAction(dialog.CloseAction);
            return Task.CompletedTask;
        }
        public static void LaunchRoblox(LaunchMode launchMode, bool diagnosticMode = false)
        {
            const string LOG_IDENT = "LaunchHandler::LaunchRoblox";

            if (launchMode == LaunchMode.None)
                throw new InvalidOperationException("No Roblox launch mode set");

            if (!File.Exists(Path.Combine(Paths.System, "mfplat.dll")))
            {
                Frontend.ShowMessageBox(Strings.Bootstrapper_WMFNotFound, MessageBoxImage.Error);

                if (!App.LaunchSettings.QuietFlag.Active)
                {
                    Utilities.ShellExecute(
                        "https://support.microsoft.com/en-us/topic/media-feature-pack-list-for-windows-n-editions-c1c6fffa-d052-8338-7a79-a4bb980a700a");
                }

                App.Terminate(ErrorCode.ERROR_FILE_NOT_FOUND);
                return;
            }

            // If neither Player nor Studio has ever been installed under this Claudestrap
            // profile, don't silently kick off a full download -- ask first, same as any
            // other launch confirmation below.
            bool alreadyInstalled = launchMode == LaunchMode.Studio
                ? !string.IsNullOrWhiteSpace(App.State.Prop.Studio.VersionGuid)
                : !string.IsNullOrWhiteSpace(App.State.Prop.Player.VersionGuid);

            if (!alreadyInstalled && !App.LaunchSettings.QuietFlag.Active)
            {
                var installResult = Frontend.ShowMessageBox(
                    "No Roblox installation was found. Claudestrap needs to download and install it before it can launch.\n\nInstall it now?",
                    MessageBoxImage.Information,
                    MessageBoxButton.OKCancel,
                    MessageBoxResult.OK);

                if (installResult != MessageBoxResult.OK)
                {
                    App.Terminate();
                    return;
                }
            }

            // Only ever *claim* Roblox is running when there's a client the user can
            // actually see. Both of the obvious signals lie: the singleton mutex outlives
            // abnormal exits (crash, kill, sign-out), and crashed/half-shut-down clients
            // leave windowless processes behind that keep showing up in the process list.
            // RobloxProcessDetector filters both out.
            bool robloxRunning = RobloxProcessDetector.IsPlayerRunning();

            App.Logger.WriteLine(LOG_IDENT, $"Live Roblox client detected: {robloxRunning}");

            if (diagnosticMode && robloxRunning)
            {
                Frontend.ShowMessageBox("Close Roblox before starting diagnostics so its files can be restored safely.", MessageBoxImage.Warning);
                App.Terminate();
                return;
            }

            bool multiInstanceEnabled = App.Settings.Prop.MultiInstanceLaunching && launchMode == LaunchMode.Player;

            if (App.Settings.Prop.ConfirmLaunches
                && launchMode == LaunchMode.Player
                && robloxRunning
                && !multiInstanceEnabled
                && !(App.Settings.Prop.IsGameEnabled && !string.IsNullOrWhiteSpace(App.Settings.Prop.LaunchGameID)))
            {
                var result = Frontend.ShowMessageBox(
                    Strings.Bootstrapper_ConfirmLaunch,
                    MessageBoxImage.Warning,
                    MessageBoxButton.YesNo);

                if (result != MessageBoxResult.Yes)
                {
                    App.Terminate();
                    return;
                }
            }

            // A launch carrying an auth ticket means a specific account was picked, so
            // no Roblox process may survive into it: whichever one is already there --
            // a visible client, or the invisible tray resident left behind when the
            // window was closed -- owns the client singleton, gets handed our launch
            // args, and restores the account it is already signed in as instead of
            // redeeming the ticket.
            bool accountSwitch = launchMode == LaunchMode.Player
                && App.LaunchSettings.RobloxLaunchArgs.Contains("gameinfo:", StringComparison.OrdinalIgnoreCase);

            if (accountSwitch)
            {
                App.Logger.WriteLine(LOG_IDENT, "Account switch requested, clearing background Roblox processes");
                AccountLauncher.CloseBackgroundPlayers();

                if (robloxRunning && !multiInstanceEnabled)
                {
                    App.Logger.WriteLine(LOG_IDENT, "Another account is already running, closing it before switching");
                    AccountLauncher.CloseRunningPlayer();
                }
            }

            if (multiInstanceEnabled)
            {
                App.Logger.WriteLine(LOG_IDENT, "Multi-instance launching enabled, preparing singleton bypass");
                MultiInstance.PrepareForLaunch();
            }

            App.Logger.WriteLine(LOG_IDENT, "Initializing bootstrapper");
            App.Bootstrapper = new Bootstrapper(launchMode, diagnosticMode);

            IBootstrapperDialog? dialog = null;
            if (!App.LaunchSettings.QuietFlag.Active)
            {
                App.Logger.WriteLine(LOG_IDENT, "Initializing bootstrapper dialog");
                dialog = App.Settings.Prop.BootstrapperStyle.GetNew();
                App.Bootstrapper.Dialog = dialog;
                dialog.Bootstrapper = App.Bootstrapper;
            }

            Mutex? mutex = null;

            if (App.Settings.Prop.ExclusiveFullscreen && !App.Settings.Prop.ClientStabilityMode)
            {
                _ = Task.Run(RobloxFullscreen.WaitAndTriggerFullscreen); // redid https://github.com/Claudestrap/Claudestrap/pull/362/changes/f0177af4ec39475a5b5c8ea5adc365dcdba0b0d9#diff-ed77fad50af3a8225af6d4c3e81af6095905805d31369da2b5d54f0c2382180e
            }

            Task.Run(App.Bootstrapper.Run).ContinueWith(t =>
            {
                App.Logger.WriteLine(LOG_IDENT, "Bootstrapper task has finished");

                try
                {
                    if (t.IsFaulted)
                    {
                        App.Logger.WriteLine(LOG_IDENT, "An exception occurred when running the bootstrapper");

                        if (t.Exception is not null)
                            App.FinalizeExceptionHandling(t.Exception);
                    }

                    if (mutex != null)
                    {
                        string processName = App.RobloxPlayerAppName.Split('.')[0];
                        App.Logger.WriteLine(LOG_IDENT, $"Resolved Roblox name {processName}.exe, running in background.");

                        while (Process.GetProcessesByName(processName).Any())
                            Thread.Sleep(5000);

                        App.Logger.WriteLine(LOG_IDENT, "Every Roblox instance is closed, terminating the process");
                    }
                }
                finally
                {
                    if (mutex != null)
                    {
                        try { mutex.ReleaseMutex(); } catch { }
                        mutex.Dispose();
                    }

                    App.Terminate();
                }
            });

            dialog?.ShowBootstrapper();
            App.Logger.WriteLine(LOG_IDENT, "Exiting");
        }

        public static void LaunchMultiInstanceHolder()
        {
            const string LOG_IDENT = "LaunchHandler::LaunchMultiInstanceHolder";

            App.Logger.WriteLine(LOG_IDENT, "Running multi-instance mutex holder");
            MultiInstance.RunHolder();
            App.Terminate();
        }

        public static void LaunchWatcher()
        {
            const string LOG_IDENT = "LaunchHandler::LaunchWatcher";

            var watcher = new Watcher();

            Task.Run(watcher.Run).ContinueWith(t =>
            {
                App.Logger.WriteLine(LOG_IDENT, "Watcher task has finished");

                watcher.Dispose();

                if (t.IsFaulted)
                {
                    App.Logger.WriteLine(LOG_IDENT, "An exception occurred when running the watcher");

                    if (t.Exception is not null)
                        App.FinalizeExceptionHandling(t.Exception);
                }

                if (App.Settings.Prop.CleanerOptions != CleanerOptions.Never)
                    Cleaner.DoCleaning();

                App.Terminate();
            });
        }

        public static void LaunchBloxshadeConfig()
        {
            const string LOG_IDENT = "LaunchHandler::LaunchBloxshade";

            App.Logger.WriteLine(LOG_IDENT, "Showing unsupported warning");

            new BloxshadeDialog().ShowDialog();
            App.SoftTerminate();
        }
    }
}
