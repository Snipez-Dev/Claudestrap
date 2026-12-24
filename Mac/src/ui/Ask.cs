using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Claudestrap.Ui;

public static class Ask
{
    public static Task<bool> Show(Window owner, string text, string yes)
    {
        var ok = new Button { Content = yes, Classes = { "primary" } };
        var no = new Button { Content = "Cancel", VerticalAlignment = VerticalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Center, IsCancel = true };
        var win = new Window
        {
            Title = "Claudestrap", Width = 380, SizeToContent = SizeToContent.Height, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Margin = new Thickness(22), Spacing = 18,
                Children =
                {
                    new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
                    new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Children = { no, ok } }
                }
            }
        };
        ok.Click += (_, _) => win.Close(true);
        no.Click += (_, _) => win.Close(false);
        return win.ShowDialog<bool>(owner);
    }
}
