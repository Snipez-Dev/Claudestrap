using Claudestrap.RobloxInterfaces;
using System;
using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

using Claudestrap.Integrations;
using Claudestrap.Models.Entities;
using Claudestrap.UI.Elements.About;
using Claudestrap.UI.Elements.Dialogs;
using Claudestrap.Utility;

namespace Claudestrap.UI.ViewModels.Installer
{
    /// <summary>One entry in the bottom-right account dropdown -- either a saved
    /// account, or the trailing "+ Add Account" action row (Model is null).</summary>
    public sealed class AccountDropdownItem : INotifyPropertyChanged
    {
        public RobloxAccount? Model { get; }

        public bool IsAddAccountOption => Model is null;

        public string DisplayName => Model is null
            ? "+ Add Account"
            : (string.IsNullOrEmpty(Model.Username) ? "Unknown" : Model.Username);

        private AccountStatus _status = new(AccountState.Unknown);
        public AccountStatus Status
        {
            get => _status;
            set
            {
                if (_status == value)
                    return;

                _status = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status)));
            }
        }

        public AccountDropdownItem(RobloxAccount? model) => Model = model;

        public event PropertyChangedEventHandler? PropertyChanged;

        // ComboBox.SelectionBoxItem falls back to the raw item's ToString() rather
        // than DisplayMemberPath once it's rendered through a custom ControlTemplate
        // -- without this override the closed dropdown showed the class's namespace
        // instead of the account name.
        public override string ToString() => DisplayName;
    }

    public class LaunchMenuViewModel : INotifyPropertyChanged
    {
        public string Version => string.Format(Strings.Menu_About_Version, App.Version);

        /// <summary>Short version pill text — "v1.1.1.1".</summary>
        public string VersionShort => "v" + App.Version;

        /// <summary>Installed Roblox version guid, or "no build installed" when none yet.</summary>
        public string RobloxVersionCommit
        {
            get
            {
                var guid = App.State?.Prop?.Player?.VersionGuid;
                return string.IsNullOrWhiteSpace(guid) ? "no build installed" : guid;
            }
        }

        public Visibility RobloxStudioOptionVisibility => App.IsStudioVisible ? Visibility.Visible : Visibility.Collapsed;

        /// <summary>Saved accounts, always followed by a trailing "+ Add Account" row —
        /// picking an account here and pressing Launch skips the account manager
        /// entirely for the common case.</summary>
        public ObservableCollection<AccountDropdownItem> AccountOptions { get; } = new();

        private AccountDropdownItem? _selectedAccountOption;
        public AccountDropdownItem? SelectedAccountOption
        {
            get => _selectedAccountOption;
            set
            {
                if (value is null || value == _selectedAccountOption)
                    return;

                if (value.IsAddAccountOption)
                {
                    // Action row, not a real selection -- fire the add-account flow and
                    // snap the dropdown back to whatever was actually selected before.
                    OnPropertyChanged(nameof(SelectedAccountOption));
                    _ = AddAccountAsync();
                    return;
                }

                _selectedAccountOption = value;
                RememberSelection(value.Model);
                OnPropertyChanged(nameof(SelectedAccountOption));
            }
        }

        private bool _isLaunching;
        public bool IsLaunching
        {
            get => _isLaunching;
            set { _isLaunching = value; OnPropertyChanged(nameof(IsLaunching)); }
        }

        // Cached rather than allocated per-access: WPF re-reads an ICommand-bound
        // property far more often than once (window activation, focus changes, etc.),
        // and each expression-bodied `=> new RelayCommand(...)` getter used to hand
        // back a fresh instance every time.
        public ICommand LaunchSettingsCommand { get; }

        public ICommand LaunchRobloxCommand { get; }

        public ICommand LaunchRobloxDiagnosticCommand { get; }

        public ICommand LaunchRobloxStudioCommand { get; }

        public ICommand LaunchAboutCommand { get; }

        public ICommand CleanTracesCommand { get; }

        public ICommand DeleteAccountCommand { get; }

        public ICommand RelinkAccountCommand { get; }

        public ICommand PinExecutorCommand { get; }

        private bool _isCleaning;
        public bool IsCleaning
        {
            get => _isCleaning;
            private set { _isCleaning = value; OnPropertyChanged(nameof(IsCleaning)); }
        }

        private double _cleanProgress;
        /// <summary>0 to 100, drives the progress bar under the Clean button.</summary>
        public double CleanProgress
        {
            get => _cleanProgress;
            private set { _cleanProgress = value; OnPropertyChanged(nameof(CleanProgress)); }
        }

        /// <summary>Wipes Roblox's local data on demand, with a progress bar while it runs.</summary>
        private async Task CleanTracesAsync()
        {
            var result = Frontend.ShowMessageBox(
                "Delete all of Roblox's local data (saved login session, local storage, logs, cache, downloads)?\nAny open Roblox window will be closed. Studio and your settings are kept.",
                MessageBoxImage.Question,
                MessageBoxButton.OKCancel,
                MessageBoxResult.Cancel);

            if (result != MessageBoxResult.OK)
                return;

            CleanProgress = 0;
            IsCleaning = true;

            try
            {
                // Progress is created here, on the UI thread, so its reports land back on it.
                var progress = new Progress<double>(fraction => CleanProgress = fraction * 100);
                int count = await Task.Run(() => Cleaner.CleanRobloxData(progress));

                IsCleaning = false;
                Frontend.ShowMessageBox(
                    count > 0
                        ? $"Deleted {count} Roblox data files."
                        : "Nothing to clean — no Roblox data found.",
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                IsCleaning = false;
                Frontend.ShowMessageBox($"Failed to clean Roblox data:\n{ex.Message}", MessageBoxImage.Error);
            }
        }

        public event EventHandler<NextAction>? CloseWindowRequest;
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public LaunchMenuViewModel()
        {
            LaunchSettingsCommand = new RelayCommand(LaunchSettings);
            LaunchRobloxCommand = new AsyncRelayCommand(() => LaunchRobloxAsync());
            LaunchRobloxDiagnosticCommand = new AsyncRelayCommand(() => LaunchRobloxAsync(true));
            LaunchRobloxStudioCommand = new RelayCommand(LaunchRobloxStudio);
            LaunchAboutCommand = new RelayCommand(LaunchAbout);
            CleanTracesCommand = new AsyncRelayCommand(CleanTracesAsync);
            DeleteAccountCommand = new RelayCommand<AccountDropdownItem?>(DeleteAccount);
            RelinkAccountCommand = new AsyncRelayCommand<AccountDropdownItem?>(RelinkAccountAsync);
            PinExecutorCommand = new RelayCommand<ExecutorOption?>(PinExecutor);

            ReloadAccountOptions();
            SetExecutors(Array.Empty<WeaoAPI.Executor>());
        }

        private static readonly ExecutorOption SyncOff = new() { Name = "Off, use the newest Roblox" };

        public ObservableCollection<ExecutorOption> ExecutorOptions { get; } = new() { SyncOff };

        private ExecutorOption? _selectedExecutor;
        public ExecutorOption? SelectedExecutor
        {
            get => _selectedExecutor;
            set
            {
                if (value is null || value.IsInfo || value == _selectedExecutor)
                    return;

                _selectedExecutor = value;
                App.Settings.Prop.ExecutorSyncEnabled = value.Title is not null;
                if (value.Title is not null && value.Title != App.Settings.Prop.SelectedExecutor)
                {
                    App.Settings.Prop.SelectedExecutor = value.Title;
                    App.Settings.Prop.ExecutorSyncedVersionGuid = "";
                }
                App.Settings.Save();

                OnPropertyChanged(nameof(SelectedExecutor));
            }
        }

        public bool HasPinnedExecutors => App.Settings.Prop.PinnedExecutors.Count > 0;

        private IReadOnlyList<WeaoAPI.Executor> _executors = Array.Empty<WeaoAPI.Executor>();
        private string? _executorInfo;
        private bool _pinsChanged;

        private void PinExecutor(ExecutorOption? option)
        {
            if (option?.Title is not { } title)
                return;

            var pinned = App.Settings.Prop.PinnedExecutors;
            option.IsPinned = !pinned.Remove(title);
            if (option.IsPinned)
                pinned.Add(title);
            App.Settings.Save();
            _pinsChanged = true;
        }

        public void SortExecutors()
        {
            if (!_pinsChanged)
                return;

            _pinsChanged = false;
            SetExecutors(_executors, _executorInfo);
        }

        private void SetExecutors(IReadOnlyList<WeaoAPI.Executor> executors, string? info = null)
        {
            _executors = executors;
            _executorInfo = info;
            var pinned = App.Settings.Prop.PinnedExecutors;
            var entries = (executors.Count > 0 ? executors.Select(x => (x.Title, Tag: x.SupportLabel)) : pinned.Select(x => (Title: x, Tag: "")))
                .OrderByDescending(x => pinned.Contains(x.Title))
                .ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase)
                .ToList();

            string current = App.Settings.Prop.SelectedExecutor ?? "";
            var remembered = ExecutorOptions.FirstOrDefault(x => x.Title is not null && x.Title == current);
            if (remembered is null && current.Length > 0)
                ExecutorOptions.Add(remembered = new ExecutorOption { Title = current, Name = current });

            foreach (var old in ExecutorOptions.Where(x => x != SyncOff && x != remembered).ToList())
                ExecutorOptions.Remove(old);

            // Moving or replacing the selected entry makes the ComboBox drop its selection
            bool listed = entries.Any(x => x.Title == current);
            int index = remembered is not null && !listed ? 2 : 1;
            foreach (var entry in entries)
            {
                if (entry.Title != current)
                    ExecutorOptions.Insert(index, new ExecutorOption { Title = entry.Title, Name = entry.Title, Tag = entry.Tag, IsPinned = pinned.Contains(entry.Title) });
                else if (remembered is not null)
                    remembered.Tag = entry.Tag;
                index++;
            }

            if (remembered is not null)
                remembered.IsPinned = pinned.Contains(current);

            if (info is not null)
                ExecutorOptions.Add(new ExecutorOption { Name = info, IsInfo = true });

            _selectedExecutor = App.Settings.Prop.ExecutorSyncEnabled && remembered is not null ? remembered : SyncOff;
            OnPropertyChanged(nameof(SelectedExecutor));
        }

        private bool _executorsLoaded;
        public async Task LoadExecutorsAsync()
        {
            if (_executorsLoaded)
                return;

            _executorsLoaded = true;
            SetExecutors(Array.Empty<WeaoAPI.Executor>(), "Loading executors...");

            var executors = await WeaoAPI.GetExecutorsAsync();
            if (_backgroundWork.IsCancellationRequested)
                return;

            _executorsLoaded = executors.Count > 0;
            SetExecutors(executors, executors.Count > 0 ? null : "Could not reach weao.xyz");
        }

        private void ReloadAccountOptions(RobloxAccount? preferSelect = null)
        {
            AccountOptions.Clear();

            foreach (var account in App.Accounts.Prop.Accounts.OrderByDescending(a => a.LastUsedUtc ?? a.AddedUtc))
                AccountOptions.Add(new AccountDropdownItem(account));

            AccountOptions.Add(new AccountDropdownItem(null));

            // Nothing explicitly requested -- fall back to whatever was selected last
            // session so the dropdown reopens on the account the user actually uses.
            string? targetId = preferSelect?.Id ?? App.Accounts.Prop.LastSelectedAccountId;

            _selectedAccountOption = string.IsNullOrEmpty(targetId)
                ? null
                : AccountOptions.FirstOrDefault(o => o.Model?.Id == targetId);

            // The remembered account may have since been removed -- drop the stale id
            // rather than leaving it to fail the same lookup on every start.
            if (_selectedAccountOption is null && preferSelect is null && !string.IsNullOrEmpty(targetId))
                RememberSelection(null);
            else
                RememberSelection(_selectedAccountOption?.Model);

            OnPropertyChanged(nameof(SelectedAccountOption));

            _ = RefreshLoginStatusAsync();
        }

        /// <summary>Stops the background login check. The window calls this when it
        /// closes: each answer flips a dropdown item, and a flip after the window is gone
        /// invalidates hit-testing on a window that no longer has a presentation source,
        /// which WPF answers with a NullReferenceException from inside its own input
        /// plumbing -- a crash with no frame of ours anywhere in it.</summary>
        public void CancelBackgroundWork() => _backgroundWork.Cancel();

        private readonly CancellationTokenSource _backgroundWork = new();

        /// <summary>Checks each saved account's cookie against Roblox in the background
        /// and sets <see cref="AccountDropdownItem.Status"/> so the dropdown can mark
        /// accounts that are logged out or banned.</summary>
        private async Task RefreshLoginStatusAsync()
        {
            // One request per account, and they don't depend on each other -- run them
            // together. Checked one after the other, the dropdown took as long as the
            // sum of every account's round trip to settle.
            var checks = AccountOptions
                .Where(o => o.Model is not null)
                .Select(CheckLoginAsync)
                .ToList();

            await Task.WhenAll(checks).ConfigureAwait(true);
        }

        private async Task CheckLoginAsync(AccountDropdownItem item)
        {
            if (_backgroundWork.IsCancellationRequested)
                return;

            string? cookie = AccountCookieProtector.Unprotect(item.Model!.EncryptedCookie);

            var status = await RobloxAuthApi.FetchStatusAsync(cookie, item.Model.UserId).ConfigureAwait(true);

            // The answer can land long after the user has picked an account and the
            // window has closed.
            if (_backgroundWork.IsCancellationRequested)
                return;

            item.Status = status;
        }

        private void DeleteAccount(AccountDropdownItem? item)
        {
            if (item?.Model is null)
                return;

            var result = Frontend.ShowMessageBox(
                $"Remove the saved account \"{item.DisplayName}\"?",
                MessageBoxImage.Question,
                MessageBoxButton.YesNo,
                MessageBoxResult.No);

            if (result != MessageBoxResult.Yes)
                return;

            App.Accounts.Prop.Accounts.Remove(item.Model);

            if (App.Accounts.Prop.LastSelectedAccountId == item.Model.Id)
                App.Accounts.Prop.LastSelectedAccountId = null;

            App.Accounts.Save();
            ReloadAccountOptions();
        }

        private async Task RelinkAccountAsync(AccountDropdownItem? item)
        {
            if (item?.Model is null)
                return;

            var dialog = new RobloxLoginDialog();
            var result = await dialog.ShowAndWaitAsync();

            if (!result.Ok || result.Cookie is null)
                return;

            item.Model.EncryptedCookie = AccountCookieProtector.Protect(result.Cookie);

            if (!string.IsNullOrEmpty(result.Username))
                item.Model.Username = result.Username;

            App.Accounts.Save();
            ReloadAccountOptions(preferSelect: item.Model);
        }

        /// <summary>Persists the dropdown's current pick for the next start.</summary>
        private static void RememberSelection(RobloxAccount? account)
        {
            if (App.Accounts.Prop.LastSelectedAccountId == account?.Id)
                return;

            App.Accounts.Prop.LastSelectedAccountId = account?.Id;
            App.Accounts.Save();
        }

        private async Task AddAccountAsync()
        {
            var dialog = new RobloxLoginDialog();
            var result = await dialog.ShowAndWaitAsync();

            if (!result.Ok || result.Cookie is null)
                return;

            var existing = App.Accounts.Prop.Accounts.FirstOrDefault(a => a.UserId == result.UserId);
            if (existing is not null)
            {
                existing.EncryptedCookie = AccountCookieProtector.Protect(result.Cookie);
                existing.Username = result.Username ?? existing.Username;
            }
            else
            {
                existing = new RobloxAccount
                {
                    Username = result.Username ?? "Unknown",
                    UserId = result.UserId ?? "",
                    EncryptedCookie = AccountCookieProtector.Protect(result.Cookie)
                };
                App.Accounts.Prop.Accounts.Add(existing);
            }

            App.Accounts.Save();
            ReloadAccountOptions(preferSelect: existing);
        }

        private void LaunchSettings() => CloseWindowRequest?.Invoke(this, NextAction.LaunchSettings);

        private async Task LaunchRobloxAsync(bool diagnosticMode = false)
        {
            var selected = SelectedAccountOption;

            if (selected is not null && !selected.IsAddAccountOption && selected.Model is not null)
            {
                IsLaunching = true;

                var result = await AccountLauncher.PrepareLaunchUriAsync(selected.Model);

                IsLaunching = false;

                if (!result.Ok || string.IsNullOrEmpty(result.Uri))
                {
                    string error = selected.Status.State is AccountState.Banned or AccountState.Warned or AccountState.LoggedOut
                        ? $"{selected.DisplayName} can't be started: {selected.Status.Label}."
                        : result.Error ?? "Failed to launch Roblox.";
                    Frontend.ShowMessageBox(error, MessageBoxImage.Warning);
                    return;
                }

                // Route through the normal bootstrapper flow (update check, mods, loading
                // screen) instead of spawning Roblox directly -- it just launches with a
                // fresh ticket for the selected account instead of the default session.
                App.LaunchSettings.RobloxLaunchArgs = result.Uri;
            }

            CloseWindowRequest?.Invoke(this, diagnosticMode ? NextAction.LaunchRobloxDiagnostic : NextAction.LaunchRoblox);
        }

        private void LaunchRobloxStudio() => CloseWindowRequest?.Invoke(this, NextAction.LaunchRobloxStudio);

        private void LaunchAbout() => new MainWindow().ShowDialog();
    }
}
