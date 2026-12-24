using Markdig.Extensions.CustomContainers;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Threading;
using Claudestrap.Integrations;
using Claudestrap.UI.ViewModels.Settings;
using Wpf.Ui.Mvvm.Contracts;

namespace Claudestrap.UI.Elements.Settings.Pages
{
    public partial class FastFlagsPage // meowr
    {
        private bool _initialLoad = false;
        private bool _isLoading = true;
        public ObservableCollection<FFlagItem> FFlags { get; } = new();

        private FastFlagsViewModel _viewModel = null!;

        private static readonly Regex _intRegex = new Regex("^[0-9]+$");

        private void ValidateInt(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !_intRegex.IsMatch(e.Text);
        }

        public FastFlagsPage()
        {
            SetupViewModel();
            InitializeComponent();
            Loaded += FastFlagsPage_Loaded;
            Loaded += async (_, _) => await LoadFFlagsAsync();
        }

        private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = e.Uri.AbsoluteUri,
                UseShellExecute = true
            });
            e.Handled = true;
        }

        private static readonly HttpClient _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(10)
        };

        private async Task LoadFFlagsAsync()
        {
            const string url =
                "https://raw.githubusercontent.com/LeventGameing/allowlist/main/allowlist.json";

            if (FFlags.Count > 0) return;

            try
            {
                string json = await _httpClient.GetStringAsync(url).ConfigureAwait(false);

                var dict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
                    json,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                if (dict == null)
                    throw new InvalidOperationException("FFlags JSON returned null.");

                await Dispatcher.InvokeAsync(() =>
                {
                    FFlags.Clear();

                    foreach (var kv in dict)
                    {
                        FFlags.Add(new FFlagItem
                        {
                            Name = kv.Key,
                            Value = kv.Value.ValueKind switch
                            {
                                JsonValueKind.String => kv.Value.GetString(),
                                JsonValueKind.Number => kv.Value.GetRawText(),
                                JsonValueKind.True => "true",
                                JsonValueKind.False => "false",
                                _ => kv.Value.GetRawText()
                            }
                        });
                    }

                    DataGrid.ItemsSource = null;
                    DataGrid.ItemsSource = FFlags;
                });
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine("FastFlagsPage", $"Flag list unavailable: {ex.Message}");
            }
        }

        public class FFlagItem
        {
            public string Name { get; set; }
            public string Value { get; set; }
        }

        private void FastFlagsPage_Loaded(object sender, RoutedEventArgs e)
        {
            _isLoading = true;
        }

        private void OpenCustomEditor_Click(object sender, RoutedEventArgs e)
        {
            if (IsVulkanSelected())
            {
                Frontend.ShowMessageBox(
                    "Some FFlags may not work while Vulkan Rendering Mode is enabled in the NVIDIA FFlags Editor.\n\n" +
                    "Please switch to DirectX/Direct3D Rendering Mode."
                );
            }

            NavigationService.Navigate(new NvidiaFastFlagsPage());
        }

        private void OpenAmdSettings_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new AmdFastFlagsPage());
        }

        private bool IsVulkanSelected()
        {
            if (_viewModel?.SelectedRenderingMode == null)
                return false;

            string modeText = _viewModel.SelectedRenderingMode.ToString();
            return modeText.Contains("Vulkan", StringComparison.OrdinalIgnoreCase);
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (!_initialLoad)
            {
                _initialLoad = true;
                return;
            }

            SetupViewModel();
        }

        private void SetupViewModel()
        {
            _viewModel = new FastFlagsViewModel();

            _viewModel.RequestPageReloadEvent += (_, _) => SetupViewModel();
            DataContext = _viewModel;
        }

        private void CheckSystemButton_Click(object sender, RoutedEventArgs e)
        {
            if (Frontend.ShowMessageBox("Apply recommended FastFlags for this PC? Existing values of these flags are replaced, all other flags stay.",
                MessageBoxImage.Question, MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                return;

            var ci = new Microsoft.VisualBasic.Devices.ComputerInfo();
            double totalRamGb = Math.Round(ci.TotalPhysicalMemory / (1024.0 * 1024.0 * 1024.0), 2);
            int cpuCores = Environment.ProcessorCount;

            var tierFlags = new Dictionary<string, Dictionary<string, string>>
            {
                ["Low"] = new Dictionary<string, string>
                {
                    ["DFFlagDisableDPIScale"] = "True",
                    ["DFFlagTextureQualityOverrideEnabled"] = "True",
                    ["DFIntTextureQualityOverride"] = "1",
                    ["DFIntCSGLevelOfDetailSwitchingDistance"] = "10",
                    ["DFIntCSGLevelOfDetailSwitchingDistanceL12"] = "5",
                    ["DFIntCSGLevelOfDetailSwitchingDistanceL23"] = "0",
                    ["DFIntCSGLevelOfDetailSwitchingDistanceL34"] = "0",
                    ["FIntGrassMovementReducedMotionFactor"] = "0"
                },

                ["Mid"] = new Dictionary<string, string>
                {
                    ["DFFlagDisableDPIScale"] = "True",
                    ["DFFlagDebugPauseVoxelizer"] = "True",
                    ["DFFlagTextureQualityOverrideEnabled"] = "True",
                    ["DFIntTextureQualityOverride"] = "2",
                    ["DFIntCSGLevelOfDetailSwitchingDistance"] = "20",
                    ["DFIntCSGLevelOfDetailSwitchingDistanceL12"] = "10",
                    ["DFIntCSGLevelOfDetailSwitchingDistanceL23"] = "5",
                    ["DFIntCSGLevelOfDetailSwitchingDistanceL34"] = "0",
                    ["FIntGrassMovementReducedMotionFactor"] = "50"
                },

                ["High"] = new Dictionary<string, string>
                {
                    ["DFFlagDisableDPIScale"] = "True",
                    ["DFFlagTextureQualityOverrideEnabled"] = "True",
                    ["DFIntTextureQualityOverride"] = "3",
                    ["DFIntCSGLevelOfDetailSwitchingDistance"] = "30",
                    ["DFIntCSGLevelOfDetailSwitchingDistanceL12"] = "15",
                    ["DFIntCSGLevelOfDetailSwitchingDistanceL23"] = "10",
                    ["DFIntCSGLevelOfDetailSwitchingDistanceL34"] = "5",
                    ["FIntGrassMovementReducedMotionFactor"] = "75"
                },

                ["Ultra"] = new Dictionary<string, string>
                {
                    ["DFFlagDisableDPIScale"] = "True",
                    ["DFFlagTextureQualityOverrideEnabled"] = "True",
                    ["DFIntTextureQualityOverride"] = "3",
                    ["DFIntCSGLevelOfDetailSwitchingDistance"] = "50",
                    ["DFIntCSGLevelOfDetailSwitchingDistanceL12"] = "30",
                    ["DFIntCSGLevelOfDetailSwitchingDistanceL23"] = "20",
                    ["DFIntCSGLevelOfDetailSwitchingDistanceL34"] = "10",
                    ["FIntGrassMovementReducedMotionFactor"] = "100"
                }
            };

            string tier = "Mid";
            if (totalRamGb < 4 || cpuCores <= 2)
                tier = "Low";
            else if (totalRamGb >= 16 && cpuCores >= 12)
                tier = "Ultra";
            else if (totalRamGb >= 12 && cpuCores >= 8)
                tier = "High";

            foreach (var flag in tierFlags[tier])
                App.FastFlags.SetValue(flag.Key, flag.Value);

            App.FastFlags.Save();
            SetupViewModel();

            if (App.FastFlags.LastSaveSucceeded)
                Frontend.ShowMessageBox($"Applied the {tier} settings ({cpuCores} threads, {totalRamGb} GB RAM).", MessageBoxImage.Information);
        }
    }
}
