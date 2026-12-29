global using Claudestrap.Core;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Claudestrap.Ui;

namespace Claudestrap;

public class App : Application
{
    public static Logger Logger { get; } = new();
    public static AppSettings Settings { get; private set; } = new();
    public static string Version => typeof(App).Assembly.GetName().Version!.ToString(3);

    public static void Use(AppSettings settings)
    {
        Settings = settings;
        SaveSettings();
        ApplyTheme();
        ApplyCorners(settings.Radius);
    }

    public static void SaveSettings() => Store.Save(Paths.Settings, Settings);

    public static void ApplyTheme() => Current!.RequestedThemeVariant = Settings.Theme switch
    {
        "Dark" => ThemeVariant.Dark,
        "Light" => ThemeVariant.Light,
        _ => ThemeVariant.Default
    };

    public static void ApplyCorners(int radius)
    {
        radius = Math.Clamp(radius, 0, 12);
        Current!.Resources["Radius"] = new CornerRadius(radius);
        Current.Resources["RadiusSmall"] = new CornerRadius(Math.Round(radius * 0.6));
        Current.Resources["RadiusLarge"] = new CornerRadius(Math.Round(radius * 1.6));
    }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        Paths.Create();
        Logger.WriteLine("App", $"Claudestrap for Mac {Version}, macOS {Environment.OSVersion.Version}");
        Settings = Store.Load<AppSettings>(Paths.Settings);
        Accounts.Load();
        Updates.Cleanup();
        ApplyTheme();
        ApplyCorners(Settings.Radius);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var main = new MainWindow();
            desktop.MainWindow = main;
            desktop.Exit += (_, _) => Discord.Close();
            if (this.TryGetFeature<IActivatableLifetime>() is { } life)
                life.Activated += (_, e) =>
                {
                    if (e is ProtocolActivatedEventArgs link)
                        main.OpenLink(link.Uri.OriginalString);
                    else if (e.Kind == ActivationKind.Reopen)
                        main.Reopen();
                };
            _ = Watcher.Run();
        }
        base.OnFrameworkInitializationCompleted();
    }
}
