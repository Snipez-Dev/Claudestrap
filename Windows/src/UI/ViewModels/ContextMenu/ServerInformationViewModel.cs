using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Claudestrap.Integrations;

namespace Claudestrap.UI.ViewModels.ContextMenu
{
    internal class ServerInformationViewModel : NotifyPropertyChangedViewModel
    {
        private readonly ActivityWatcher _activityWatcher;

        public string InstanceId => _activityWatcher?.Data?.JobId ?? Strings.Common_NotAvailable;
        public string ServerType => _activityWatcher?.Data?.ServerType.ToTranslatedString() ?? Strings.Common_NotAvailable;

        private string _serverLocation = Strings.Common_Loading;
        public string ServerLocation
        {
            get => _serverLocation;
            private set
            {
                if (_serverLocation != value)
                {
                    _serverLocation = value;
                    OnPropertyChanged(nameof(ServerLocation));
                }
            }
        }

        public Visibility ServerLocationVisibility => App.Settings.Prop.ShowServerDetails ? Visibility.Visible : Visibility.Collapsed;
        public Visibility ServerUptimeVisibility => App.Settings.Prop.ServerUptimeBetterBLOXcuzitsbetterXD ? Visibility.Visible : Visibility.Collapsed;

        private string _username = Strings.Common_Loading;
        public string Username
        {
            get => _username;
            private set { if (_username != value) { _username = value; OnPropertyChanged(nameof(Username)); } }
        }

        private string _playerCount = Strings.Common_Loading;
        public string PlayerCount
        {
            get => _playerCount;
            private set { if (_playerCount != value) { _playerCount = value; OnPropertyChanged(nameof(PlayerCount)); } }
        }

        private string _playersInGame = Strings.Common_Loading;
        public string PlayersInGame
        {
            get => _playersInGame;
            private set { if (_playersInGame != value) { _playersInGame = value; OnPropertyChanged(nameof(PlayersInGame)); } }
        }

        private string _uptime = Strings.Common_Loading;
        public string Uptime
        {
            get => _uptime;
            private set { if (_uptime != value) { _uptime = value; OnPropertyChanged(nameof(Uptime)); } }
        }

        private string _cpuUsage = Strings.Common_Loading;
        public string CpuUsage
        {
            get => _cpuUsage;
            private set { if (_cpuUsage != value) { _cpuUsage = value; OnPropertyChanged(nameof(CpuUsage)); } }
        }

        private string _memoryUsage = Strings.Common_Loading;
        public string MemoryUsage
        {
            get => _memoryUsage;
            private set { if (_memoryUsage != value) { _memoryUsage = value; OnPropertyChanged(nameof(MemoryUsage)); } }
        }

        private string _serverAge = Strings.Common_Loading;
        public string ServerAge
        {
            get => _serverAge;
            private set { if (_serverAge != value) { _serverAge = value; OnPropertyChanged(nameof(ServerAge)); } }
        }

        public ICommand CopyInstanceIdCommand { get; }
        public ICommand RefreshServerLocationCommand { get; }

        public ServerInformationViewModel(Watcher watcher)
        {
            _activityWatcher = watcher?.ActivityWatcher ?? throw new ArgumentNullException(nameof(watcher));

            RefreshServerLocationCommand = new AsyncRelayCommand(QueryServerLocationAsync);
            CopyInstanceIdCommand = new RelayCommand(CopyInstanceId);

            _activityWatcher.OnGameJoin += async (s, e) => await SafeUpdateMetricsAsync();
            _activityWatcher.OnGameLeave += async (s, e) => await SafeUpdateMetricsAsync();
            _activityWatcher.OnLogEntry += async (s, e) => await SafeUpdateMetricsAsync();
            _activityWatcher.OnNewPlayerRequest += async (s, e) => await SafeUpdateMetricsAsync();

            if (ServerLocationVisibility == Visibility.Visible) // a goofball did this :(
                _ = QueryServerLocationAsync();
                _ = QueryServerMetricsAsync();
        }

        private async Task QueryServerLocationAsync(CancellationToken cancellationToken = default)
        {
            ServerLocation = Strings.Common_Loading;

            try
            {
                if (_activityWatcher.Data == null)
                {
                    ServerLocation = Strings.Common_NotAvailable;
                    return;
                }

                string? location = await _activityWatcher.Data.QueryServerLocation();
                ServerLocation = !string.IsNullOrWhiteSpace(location)
                    ? location
                    : "Location not available";
            }
            catch (Exception ex)
            {
                ServerLocation = $"Error fetching location: {ex.Message}";
            }
        }

        private async Task QueryServerMetricsAsync()
        {
            while (!_activityWatcher.IsDisposed)
            {
                await SafeUpdateMetricsAsync();
                await Task.Delay(2000);
            }
        }

        private async Task SafeUpdateMetricsAsync()
        {
            try
            {
                await UpdateMetricsAsync();
                await UpdateServerAgeAsync();
            }
            catch (Exception ex)
            {
                Username = Strings.Common_NotAvailable;
                PlayerCount = Strings.Common_ErrorFetchingPlayerCount;
                PlayersInGame = Strings.Common_NotAvailable;
                Uptime = CpuUsage = MemoryUsage = ServerAge = "Error fetching metrics";
                Console.WriteLine($"ServerInformationViewModel: Error updating metrics: {ex}");
            }
        }
        private Task UpdateMetricsAsync()
        {
            if (_activityWatcher.Data == null)
            {
                Username = Strings.Common_NotAvailable;
                PlayerCount = "0";
                PlayersInGame = Strings.Common_NotAvailable;
                Uptime = CpuUsage = MemoryUsage = Strings.Common_NotAvailable;
                return Task.CompletedTask;
            }

            try
            {
                var logs = _activityWatcher.Data.PlayerLogs?.Values;
                if (logs != null && logs.Any())
                {
                    var active = logs
                        .Where(p => p != null)
                        .GroupBy(p => p.UserId?.Trim() ?? "")
                        .Select(g => g.OrderByDescending(x => x.Time).First())
                        .Where(u => string.Equals(u.Type, "added", StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    PlayerCount = active.Count.ToString();

                    var allPlayers = active
                        .Where(p => !string.IsNullOrWhiteSpace(p?.Username))
                        .Select(p => p.Username)
                        .Distinct()
                        .ToList();

                    PlayersInGame = allPlayers.Count > 0
                        ? string.Join(", ", allPlayers)
                        : Strings.Common_NotAvailable;

                    var localUserLog = logs
                        .Where(u => (u.UserId?.Trim() ?? "") == _activityWatcher.Data.UserId.ToString())
                        .OrderByDescending(u => u.Time)
                        .FirstOrDefault();

                    Username = localUserLog?.Username ?? allPlayers.FirstOrDefault() ?? Strings.Common_NotAvailable;
                }
                else
                {
                    PlayerCount = "0";
                    PlayersInGame = Strings.Common_NotAvailable;
                    Username = Strings.Common_NotAvailable;
                }

                Uptime = _activityWatcher.Data.TimeJoined != default
                    ? (DateTime.Now - _activityWatcher.Data.TimeJoined).ToString(@"hh\:mm\:ss")
                    : Strings.Common_NotAvailable;

                CpuUsage = "N/A";
                MemoryUsage = "N/A";
            }
            catch (Exception)
            {
                PlayerCount = "0";
                PlayersInGame = Strings.Common_NotAvailable;
                Username = Strings.Common_NotAvailable;
                Uptime = CpuUsage = MemoryUsage = "Error fetching metrics";
            }

            return Task.CompletedTask;
        }


        private string _ageJob = "";
        private async Task UpdateServerAgeAsync()
        {
            var data = _activityWatcher.Data;
            if (data is null || data.JobId.Length == 0 || data.JobId == _ageJob)
                return;

            _ageJob = data.JobId;
            ServerAge = Strings.Common_Loading;
            try
            {
                var found = await ServerDetails.Load(App.HttpClient, data.PlaceId, new[] { data.JobId });
                string age = found.TryGetValue(data.JobId, out var info) ? info.Age(DateTime.UtcNow) : "";
                ServerAge = age.Length > 0 ? age : Strings.Common_NotAvailable;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                App.Logger.WriteException("ServerInformationViewModel::UpdateServerAge", ex);
                ServerAge = Strings.Common_NotAvailable;
            }
        }

        private void CopyInstanceId()
        {
            try
            {
                Clipboard.SetDataObject(InstanceId);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error copying instance ID: {ex.Message}", "Clipboard Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    public static class Strings
    {
        public static string Common_Loading => "Loading...";
        public static string Common_NotAvailable => "Not Available";
        public static string Common_ErrorFetchingPlayerCount => "Error fetching player count";
    }
}
