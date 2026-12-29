using Claudestrap.Integrations;
using Microsoft.Web.WebView2.Core;
using System;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media.Animation;
using Wpf.Ui.Common;
using static System.Net.Mime.MediaTypeNames;
using Claudestrap.Utility;

namespace Claudestrap.UI.Elements.Overlay
{
    public partial class AnimeWindow : Window
    {
        private bool _isFullscreen = false;
        private readonly string saveFilePath;
        private bool _fullscreenNotificationShown = false;
        private double _prevLeft, _prevTop, _prevWidth, _prevHeight;
        private const string Home = "https://aniworld.to/";
        private bool _closed;
        private const string DISCORD_CLIENT_ID = "1587263292215402539";
        private readonly AdBlocker _adBlocker = new();

        public AnimeWindow()
        {
            InitializeComponent();
            MainBorder.MouseLeftButtonDown += DragWindow;
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Claudestrap");
            Directory.CreateDirectory(folder);
            saveFilePath = Path.Combine(folder, "OPOS.txt");
            LoadWindowPosition();
            DiscordManager.Initialize(DISCORD_CLIENT_ID);
            InitializeWebView();
            Loaded += AnimeWindow_Loaded;
            this.LocationChanged += AnimeWindow_LocationChanged;
        }

        private void DragWindow(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed && !_isFullscreen)
            {
                try
                {
                    WindowDrag.Begin(this);
                }
                catch {}
            }
        }

        private void AnimeWindow_LocationChanged(object sender, EventArgs e)
        {
            if (!_isFullscreen)
            {
                SaveWindowPosition();
            }
        }

        private void SaveWindowPosition()
        {
            try
            {
                string data = FormattableString.Invariant($"{this.Left},{this.Top}");
                File.WriteAllText(saveFilePath, data);
            }
            catch {}
        }

        private void LoadWindowPosition()
        {
            if (File.Exists(saveFilePath))
            {
                string[] parts = File.ReadAllText(saveFilePath).Split(',');
                if (parts.Length == 2 &&
                    double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double savedLeft) &&
                    double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double savedTop))
                {
                    var screenBounds = Screen.PrimaryScreen.WorkingArea;
                    if (savedLeft >= 0 && savedLeft + this.Width <= screenBounds.Width &&
                        savedTop >= 0 && savedTop + this.Height <= screenBounds.Height)
                    {
                        Left = savedLeft;
                        Top = savedTop;
                        return;
                    }
                }
            }

            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        private async void InitializeWebView()
        {
            try { await StartWebView(); }
            catch (Exception ex)
            {
                App.Logger.WriteException("AnimeWindow", ex);
                if (!_closed)
                    Frontend.ShowMessageBox($"AniWorld could not be opened: {ex.Message}", MessageBoxImage.Warning);
            }
        }

        private async Task StartWebView()
        {
            var ublock = UBlock.GetAsync();
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Paths.Base, "AniWorld"),
                new CoreWebView2EnvironmentOptions { AreBrowserExtensionsEnabled = true });
            await AnimeWebView.EnsureCoreWebView2Async(env);
            var core = AnimeWebView.CoreWebView2;

            core.Settings.AreDefaultScriptDialogsEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreDevToolsEnabled = false;

            if (!await AddUBlock(core, await ublock))
            {
                core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
                core.WebResourceRequested += (_, args) =>
                {
                    if (_adBlocker.ShouldBlock(args.Request.Uri))
                        args.Response = env.CreateWebResourceResponse(null, 403, "Blocked", "Content-Type: text/plain");
                };
            }

            core.NavigationStarting += (_, args) => args.Cancel = !IsAniWorld(args.Uri);
            core.NewWindowRequested += (_, args) =>
            {
                args.Handled = true;
                if (IsAniWorld(args.Uri))
                    core.Navigate(args.Uri);
            };
            core.DocumentTitleChanged += async (_, _) => await UpdateDiscord(core);

            core.Navigate(Home);
        }

        private static async Task<bool> AddUBlock(CoreWebView2 core, string? folder)
        {
            if (folder is null)
                return false;

            string marker = Path.Combine(Paths.Base, "AniWorld", "ublock.txt");
            try
            {
                var old = (await core.Profile.GetBrowserExtensionsAsync()).Where(x => x.Name == "uBlock Origin").ToList();
                if (old.Count == 1 && File.Exists(marker) && File.ReadAllText(marker) == folder)
                {
                    await Task.Delay(2500);
                    return true;
                }

                foreach (var ext in old)
                    await ext.RemoveAsync();
                await core.Profile.AddBrowserExtensionAsync(folder);
                File.WriteAllText(marker, folder);
                UBlock.RemoveOthers(folder);
                await Task.Delay(4000);
                return true;
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("AnimeWindow::AddUBlock", ex);
                return false;
            }
        }

        private static bool IsAniWorld(string url) =>
            Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && (uri.Host == "aniworld.to" || uri.Host.EndsWith(".aniworld.to"));

        private async Task UpdateDiscord(CoreWebView2 core)
        {
            string url = core.Source, title = core.DocumentTitle.Split('|')[0].Trim();
            if (_closed || !url.StartsWith(Home + "anime/", StringComparison.OrdinalIgnoreCase))
            {
                DiscordManager.UpdatePresence("Browsing Anime", "on AniWorld", new[] { ("AniWorld", Home) });
                return;
            }

            string poster;
            try { poster = await core.ExecuteScriptAsync("document.querySelector('meta[property=\"og:image\"]')?.content ?? ''"); }
            catch (Exception) when (_closed) { return; }
            DiscordManager.UpdatePresence(title, "on AniWorld", new[] { ("Watch on AniWorld", url) }, JsonSerializer.Deserialize<string>(poster));
        }

        protected override void OnClosed(EventArgs e)
        {
            _closed = true;
            AnimeWebView.Dispose();
            DiscordManager.Shutdown();
            base.OnClosed(e);
        }

        private void AnimeWindow_Loaded(object sender, RoutedEventArgs e)
        {
            Show();
        }

        private void Grid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                WindowDrag.Begin(this);
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        public void FadeIn()
        {
            MainBorder.Opacity = 0;
            var fade = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(300)
            };
            MainBorder.BeginAnimation(OpacityProperty, fade);
        }

        public void FadeOut()
        {
            var fade = new DoubleAnimation
            {
                From = 1,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(300)
            };
            fade.Completed += (_, __) => Hide();
            MainBorder.BeginAnimation(OpacityProperty, fade);
        }

        protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Escape && _isFullscreen)
                FullscreenButton_Click(null, null);

            base.OnKeyDown(e);
        }

        private void HomeButton_Click(object sender, RoutedEventArgs e) => AnimeWebView.CoreWebView2?.Navigate(Home);

        private void NewButton_Click(object sender, RoutedEventArgs e) => AnimeWebView.CoreWebView2?.Navigate(Home + "neue-episoden");

        private void RandomButton_Click(object sender, RoutedEventArgs e) => AnimeWebView.CoreWebView2?.Navigate(Home + "random");

        private async void FullscreenButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isFullscreen)
            {
                _prevLeft = Left;
                _prevTop = Top;
                _prevWidth = Width;
                _prevHeight = Height;

                MainGrid.RowDefinitions[1].Height = new GridLength(0);
                MainBorder.Padding = new Thickness(0);
                MainBorder.CornerRadius = new CornerRadius(0);

                Left = SystemParameters.VirtualScreenLeft;
                Top = SystemParameters.VirtualScreenTop;
                Width = SystemParameters.VirtualScreenWidth;
                Height = SystemParameters.VirtualScreenHeight;

                _isFullscreen = true;

                if (!_fullscreenNotificationShown)
                {
                    _fullscreenNotificationShown = true;

                    await Dispatcher.InvokeAsync(() =>
                    {
                        try
                        {
                            if (!(App.Current.Resources["NotificationWindow"] is NotificationWindow notificationWindow))
                            {
                                notificationWindow = new NotificationWindow();
                                App.Current.Resources["NotificationWindow"] = notificationWindow;
                            }

                            if (!notificationWindow.IsVisible)
                                notificationWindow.Show();

                            notificationWindow.Activate();
                            notificationWindow.ShowNotification("Press 'ESC' To Exit Fullscreen!", "https://online.fliphtml5.com/rxkgl/rnfj/files/large/95e7a87a9e858ca0085f76054ed3a16d.webp?1701104491", 4
                            );
                        }
                        catch { }
                    });
                }
            }
            else
            {
                MainGrid.RowDefinitions[1].Height = new GridLength(40);
                MainBorder.Padding = new Thickness(4);
                MainBorder.CornerRadius = new CornerRadius(4);

                Left = _prevLeft;
                Top = _prevTop;
                Width = _prevWidth;
                Height = _prevHeight;

                _isFullscreen = false;
                _fullscreenNotificationShown = false;
            }
        }
    }
}