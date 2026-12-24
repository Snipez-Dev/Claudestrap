using Avalonia.Controls;
using Avalonia.Platform;
using Avalonia.Threading;

namespace Claudestrap.Ui;

public class LoginWindow : Window
{
    private readonly NativeWebView _web = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private bool _reading;

    public LoginWindow()
    {
        Title = "Sign in to Roblox";
        Width = 480;
        Height = 720;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        _web.EnvironmentRequested += (_, e) =>
        {
            if (e is AppleWKWebViewEnvironmentRequestedEventArgs apple)
                apple.NonPersistentDataStore = true;
        };
        _web.Source = new Uri("https://www.roblox.com/login");
        Content = _web;

        _timer.Tick += async (_, _) => await Look();
        Opened += (_, _) => _timer.Start();
        Closed += (_, _) => _timer.Stop();
    }

    private async Task Look()
    {
        if (_reading || _web.TryGetCookieManager() is not { } manager)
            return;

        _reading = true;
        try
        {
            var cookies = await manager.GetCookiesAsync();
            string? value = cookies.FirstOrDefault(c => c.Name == ".ROBLOSECURITY" && c.Domain.TrimStart('.').EndsWith("roblox.com"))?.Value;
            if (string.IsNullOrEmpty(value) || !_timer.IsEnabled)
                return;
            _timer.Stop();
            Close(value);
        }
        catch (Exception ex) { App.Logger.WriteException("LoginWindow::Look", ex); }
        finally { _reading = false; }
    }
}
