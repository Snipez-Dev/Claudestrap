using Avalonia.Controls;

namespace Claudestrap.Ui.Pages;

public class AppearancePage : Page
{
    private readonly ComboBox _theme;
    private int _radius = App.Settings.Radius;

    public AppearancePage()
    {
        Card("Theme", "System follows the setting of macOS.", _theme = Combo(new[] { "System", "Dark", "Light" }, App.Settings.Theme));
        Card("Corner radius", "Roundness of buttons, fields and labels. You see the change right away.", Range(0, 12, 1, _radius, v => $"{v:0} px", v => App.ApplyCorners(_radius = (int)v)));
        Card("Preview", "This is how controls look.", Row(new Button { Content = "Launch Roblox", Classes = { "primary" } }, new Button { Content = "Studio" }, Combo(new[] { "Sync off" }, "Sync off")));
        DetachedFromVisualTree += (_, _) => App.ApplyCorners(App.Settings.Radius);
        AttachedToVisualTree += (_, _) => App.ApplyCorners(_radius);
    }

    public override string? Save()
    {
        App.Settings.Theme = _theme.SelectedItem as string ?? "System";
        App.Settings.Radius = _radius;
        App.ApplyTheme();
        App.ApplyCorners(_radius);
        return null;
    }
}
