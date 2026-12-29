using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Claudestrap.Models.Entities;
using Claudestrap.Utility;

namespace Claudestrap.Ui;

public partial class MainWindow : Window
{
    private const string Hint = "Head to Roblox.com and join a game to get started";
    private bool _filling;
    private CancellationTokenSource? _cts;

    public MainWindow()
    {
        InitializeComponent();
        Drag.Enable(this);
        AppVersion.Text = "v" + App.Version;
        Info.Text = Hint;
        ActualThemeVariantChanged += (_, _) => SetLogo();
        SetLogo();
        ShowBuild();
        FillAccounts();
        FillSync(Array.Empty<Executor>());
        Opened += async (_, _) => await Task.WhenAll(LoadSync(), CheckAccounts(), CheckUpdate());
        Closing += (_, e) =>
        {
            HideIfPlaying(e);
            if (!e.Cancel)
                _cts?.Cancel();
        };
        Watcher.Changed += RobloxChanged;
    }

    private void SetLogo() => Logo.Source = LoadLogo(this);

    public static Bitmap LoadLogo(Window win)
    {
        string name = win.ActualThemeVariant == ThemeVariant.Light ? "logo-light" : "logo";
        return new Bitmap(AssetLoader.Open(new Uri($"avares://Claudestrap/assets/{name}.png")));
    }

    private async Task CheckUpdate()
    {
        if (!App.Settings.CheckUpdates || await Updates.Newer() is not { } version)
            return;
        UpdateBtn.Tag = version;
        UpdateBtn.Content = "Update to " + version;
        UpdateBtn.IsVisible = true;
    }

    private async void OpenUpdate(object? sender, RoutedEventArgs e)
    {
        string version = (string)UpdateBtn.Tag!;
        if (!await Ask.Show(this, $"Install Claudestrap {version} now? Claudestrap restarts afterwards.", "Install"))
            return;

        var ct = Begin("Updating Claudestrap", "Loading the update...");
        UpdateBtn.IsEnabled = false;
        try
        {
            await Updates.Install(version, ShowProgress, ct);
            await Updates.Restart();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { ShowCancelled(); }
        catch (Exception ex)
        {
            ShowError(ex);
            await Shell.Run("/usr/bin/open", Updates.Page(version));
        }
        finally
        {
            Busy(false);
            UpdateBtn.IsEnabled = true;
        }
    }

    public async void OpenLink(string link)
    {
        App.Logger.WriteLine("MainWindow::OpenLink", link.Split(':')[0]);
        Reopen();
        foreach (var win in OwnedWindows.ToList())
            win.Close();
        if (Working.IsVisible)
            return;

        if (link.StartsWith("roblox-player:", StringComparison.OrdinalIgnoreCase))
            await Start(false, null, link);
        else if (Launch.TargetFrom(link) is { } target)
            await Start(false, target);
        else if (link.StartsWith("roblox:", StringComparison.OrdinalIgnoreCase))
            await Start(false, null, link);
    }

    private void ShowBuild() => Build.Text = Client.Player.Installed() ?? "no build installed";

    private RobloxAccount? Selected => Account.SelectedItem is Choice c ? Accounts.All.FirstOrDefault(a => a.Id == c.Id) : null;

    private void FillAccounts()
    {
        _filling = true;
        var items = new List<Choice> { new("", "No account") };
        items.AddRange(Accounts.All.Select(a => new Choice(a.Id, a.Username, true)));
        items.Add(new Choice(Choice.Add, "+ Add Account"));
        Account.ItemsSource = items;
        Account.SelectedItem = items.FirstOrDefault(i => i.Id == App.Settings.AccountId) ?? items[0];
        _filling = false;
    }

    private async Task CheckAccounts()
    {
        if (Account.ItemsSource is not List<Choice> items)
            return;

        foreach (var acc in Accounts.All.ToList())
        {
            var status = await Accounts.Status(acc);
            items.FirstOrDefault(i => i.Id == acc.Id)?.Set(status.Label, status.State == AccountState.Banned ? Mark.Bad : Mark.Warn, status.State == AccountState.LoggedOut);
        }
    }

    private void FillSync(IReadOnlyList<Executor> executors)
    {
        _filling = true;
        var items = new List<Choice> { new("", "Sync off") };
        items.AddRange(executors.Select(e => new Choice(e.Title, e.Title).Set(e.Label, e.Updated ? Mark.None : Mark.Warn)));

        string want = App.Settings.SyncEnabled ? App.Settings.Executor : "";
        if (want.Length > 0 && items.All(i => i.Id != want))
            items.Add(new Choice(want, want));

        Sync.ItemsSource = items;
        Sync.SelectedItem = items.First(i => i.Id == want);
        _filling = false;
    }

    private async Task LoadSync() => FillSync(await Executors.Load());

    private void SyncChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_filling || Sync.SelectedItem is not Choice c)
            return;
        App.Settings.SyncEnabled = c.Id.Length > 0;
        App.Settings.Executor = c.Id;
        App.SaveSettings();
    }

    private async void AccountChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_filling || Account.SelectedItem is not Choice c)
            return;
        if (c.Id == Choice.Add)
        {
            FillAccounts();
            await Login();
            return;
        }
        App.Settings.AccountId = c.Id.Length > 0 ? c.Id : null;
        App.SaveSettings();
    }

    private async void Relogin(object? sender, RoutedEventArgs e)
    {
        Account.IsDropDownOpen = false;
        await Login();
    }

    private async Task Login()
    {
        try
        {
            string? cookie = await new LoginWindow().ShowDialog<string?>(this);
            if (cookie is null)
                return;
            var acc = await Accounts.Add(cookie);
            App.Settings.AccountId = acc.Id;
            App.SaveSettings();
            FillAccounts();
            await CheckAccounts();
        }
        catch (Exception ex) { ShowError(ex); }
    }

    private async void RemoveAccount(object? sender, RoutedEventArgs e)
    {
        Account.IsDropDownOpen = false;
        if ((sender as Control)?.DataContext is not Choice c || Accounts.All.FirstOrDefault(a => a.Id == c.Id) is not { } acc || !await Ask.Show(this, $"Remove {acc.Username} from Claudestrap?", "Remove"))
            return;
        Accounts.Remove(acc);
        if (App.Settings.AccountId == acc.Id)
            App.Settings.AccountId = null;
        App.SaveSettings();
        FillAccounts();
        await CheckAccounts();
    }

    private async void OpenSettings(object? sender, RoutedEventArgs e) => await ShowSettings("Deployment");

    private async void OpenAbout(object? sender, RoutedEventArgs e) => await ShowSettings("About");

    private async Task ShowSettings(string page)
    {
        var target = await new SettingsWindow(page).ShowDialog<Target?>(this);
        FillSync(await Executors.Get());
        if (target is not null)
            await Start(false, target);
    }

    public void Reopen()
    {
        Show();
        Activate();
    }

    private void HideIfPlaying(WindowClosingEventArgs e)
    {
        if (!Watcher.RobloxOpen || e.CloseReason is not WindowCloseReason.WindowClosing)
            return;
        e.Cancel = true;
        Hide();
    }

    private void RobloxChanged() => Dispatcher.UIThread.Post(() =>
    {
        if (!Watcher.RobloxOpen && !IsVisible)
            Close();
        else if (!Watcher.RobloxOpen && Head.Text == "Roblox is running")
        {
            Head.Text = "Ready to launch";
            Info.Text = Hint;
        }
    });

    private void Cancel(object? sender, RoutedEventArgs e) => _cts?.Cancel();

    private void Busy(bool on)
    {
        Working.IsVisible = on;
        Idle.IsVisible = Sync.IsEnabled = Account.IsEnabled = !on;
    }

    private void ShowError(Exception ex)
    {
        App.Logger.WriteException("MainWindow", ex);
        Head.Text = "That didn't work";
        Info.Text = ex is RobloxException ? ex.Message : "Something went wrong: " + ex.Message;
    }

    private void ShowProgress(double p, string text) => Dispatcher.UIThread.Post(() =>
    {
        Bar.IsIndeterminate = p >= 1;
        Bar.Value = p;
        Info.Text = text;
    });

    private CancellationToken Begin(string head, string info)
    {
        _cts = new CancellationTokenSource();
        CancelBtn.IsVisible = true;
        Bar.IsIndeterminate = true;
        Head.Text = head;
        Info.Text = info;
        Busy(true);
        return _cts.Token;
    }

    private async void StudioClick(object? sender, RoutedEventArgs e)
    {
        var studio = Client.Studio;
        var ct = Begin("Starting Roblox Studio", "Checking the version...");
        try
        {
            string? installed = studio.Installed();
            if (installed is null || studio.Running().Count == 0)
            {
                string live;
                try { live = await Roblox.LiveVersion(studio); }
                catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException && installed is not null) { live = installed!; }
                await Roblox.Install(studio, live, ShowProgress, ct);
                installed = live;
            }
            ct.ThrowIfCancellationRequested();
            await Roblox.Start(studio, installed, null);
            for (int i = 0; i < 40 && studio.Running().Count == 0; i++)
                await Task.Delay(250, ct);
            if (studio.Running().Count == 0)
                throw new RobloxException("Roblox Studio closed right after the start.");

            Head.Text = Watcher.RobloxOpen ? "Roblox is running" : "Ready to launch";
            Info.Text = Hint;
            Close();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { ShowCancelled(); }
        catch (Exception ex) { ShowError(ex); }
        finally { Busy(false); }
    }

    private void ShowCancelled()
    {
        Head.Text = "Ready to launch";
        Info.Text = "Cancelled";
    }

    private async void CleanClick(object? sender, RoutedEventArgs e)
    {
        if (!await Ask.Show(this, "Delete all of Roblox's local data (saved login session, local storage, logs, cache)?\n\nAny open Roblox window will be closed. Studio and your settings are kept.", "Delete"))
            return;

        Begin("Cleaning Roblox data", "Closing Roblox...");
        CancelBtn.IsVisible = false;
        try
        {
            await Roblox.Close();
            var progress = new Progress<double>(p => ShowProgress(Math.Min(p, .99), $"{p:P0}"));
            int n = await Task.Run(() => Cleaner.Run(Paths.Home, progress));
            await Task.Delay(100);
            Head.Text = "Ready to launch";
            Info.Text = n > 0 ? $"Deleted {n} Roblox data files" : "Nothing to clean, no Roblox data found";
        }
        catch (Exception ex) { ShowError(ex); }
        finally { Busy(false); }
    }

    private async void LaunchClick(object? sender, RoutedEventArgs e) => await Start(false);

    private async void DiagnoseClick(object? sender, RoutedEventArgs e) => await Start(true);

    private async Task Start(bool plain, Target? target = null, string? link = null)
    {
        if (await Watcher.HasWindow() && !await Ask.Show(this, "Roblox is still running and has to be closed first.", "Close and launch"))
            return;

        var ct = Begin("Starting Roblox", "Checking the version...");
        try
        {
            var acc = Selected;
            string version = await PickVersion();
            if (App.Settings.Reinstall)
            {
                await Roblox.Close();
                Roblox.Delete(Client.Player, version);
            }
            await Roblox.Install(Client.Player, version, ShowProgress, ct);
            ShowBuild();
            if (App.Settings.Reinstall)
            {
                App.Settings.Reinstall = false;
                App.SaveSettings();
            }

            Info.Text = "Applying mods...";
            await Roblox.Close();
            string app = Client.Player.App(version);
            Roblox.AllowSelfUpdate(Client.Player, version, !App.Settings.SyncEnabled || await IsLive(version));
            int mods = await Task.Run(() => Mods.Apply(plain ? null : Paths.Mods, Client.Player.Dir(version), app), ct);
            Mods.WriteFlags(app, plain ? new() : App.Settings.Flags);
            App.Logger.WriteLine("MainWindow::Start", $"{version}, {mods} mod files, {(plain ? 0 : App.Settings.Flags.Count)} flags");

            string? uri = link;
            if (uri is null && acc is not null)
            {
                Info.Text = $"Signing in as {acc.Username}...";
                uri = await Accounts.LaunchUri(acc);
                if (target is not null)
                    uri = Launch.WithTarget(uri, target);
            }
            else if (uri is null && target is not null)
                uri = Launch.DeepLink(target);
            ct.ThrowIfCancellationRequested();

            await Watcher.StartPrograms();
            await Roblox.Start(Client.Player, version, uri);
            for (int i = 0; i < 40 && !(Watcher.RobloxOpen && Roblox.Players().Count > 0); i++)
                await Task.Delay(250, ct);
            if (Roblox.Players().Count == 0)
                throw new RobloxException("Roblox closed right after the start.");

            Head.Text = "Roblox is running";
            Info.Text = acc is null || link is not null ? Hint : $"Started as {acc.Username}";
            if (Watcher.RobloxOpen)
                Close();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            ShowCancelled();
        }
        catch (Exception ex) { ShowError(ex); }
        finally { Busy(false); }
    }

    private static async Task<bool> IsLive(string version)
    {
        try { return await Roblox.LiveVersion(Client.Player) == version; }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException) { return false; }
    }

    private static async Task<string> PickVersion()
    {
        if (App.Settings.SyncEnabled)
            return await Executors.VersionFor(App.Settings.Executor)
                ?? throw new RobloxException($"The Roblox version for {App.Settings.Executor} could not be loaded. Turn sync off or try again.");

        try { return await Roblox.LiveVersion(Client.Player); }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException && Client.Player.Installed() is not null)
        {
            App.Logger.WriteException("MainWindow::PickVersion", ex);
            return Client.Player.Installed()!;
        }
    }
}
