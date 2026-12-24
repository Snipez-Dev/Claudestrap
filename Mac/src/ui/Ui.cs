using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace Claudestrap.Ui;

public abstract class Page : UserControl
{
    protected readonly StackPanel Body = new() { Margin = new Thickness(0, 0, 28, 12) };

    protected Page() => Content = new ScrollViewer { Content = Body };

    public virtual void Shown() { }
    public virtual string? Save() => null;

    protected SettingsWindow? Host => TopLevel.GetTopLevel(this) as SettingsWindow;

    protected HeaderedContentControl Card(string title, string info, Control? right = null)
    {
        var card = new HeaderedContentControl { Classes = { "card" }, Header = title, Tag = info, Content = right };
        Body.Children.Add(card);
        return card;
    }

    protected void Head(string text) => Body.Children.Add(new TextBlock { Text = text, Classes = { "head" } });

    protected static ToggleSwitch Toggle(bool on, Action<bool>? changed = null)
    {
        var t = new ToggleSwitch { IsChecked = on, OnContent = null, OffContent = null };
        if (changed is not null)
            t.IsCheckedChanged += (_, _) => changed(t.IsChecked == true);
        return t;
    }

    protected static ComboBox Combo(IEnumerable<string> items, string? selected, Action<string>? changed = null)
    {
        var list = items.ToList();
        if (selected is not null && !list.Contains(selected))
            list.Add(selected);
        var c = new ComboBox { ItemsSource = list, SelectedItem = selected, MinWidth = 130 };
        if (changed is not null)
            c.SelectionChanged += (_, _) => { if (c.SelectedItem is string s) changed(s); };
        return c;
    }

    protected static Button Btn(string text, Action click)
    {
        var b = new Button { Content = text };
        b.Click += (_, _) => click();
        return b;
    }

    protected static StackPanel Row(params Control[] items)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        p.Children.AddRange(items);
        return p;
    }

    protected static StackPanel Range(double min, double max, double step, double value, Func<double, string> text, Action<double> changed)
    {
        var label = new TextBlock { Text = text(value), Width = 46, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        var s = new Slider { Minimum = min, Maximum = max, TickFrequency = step, IsSnapToTickEnabled = true, Value = value, Width = 150 };
        s.ValueChanged += (_, e) =>
        {
            label.Text = text(e.NewValue);
            changed(e.NewValue);
        };
        return Row(s, label);
    }

    protected async Task<string?> Pick(string title, string kind, params string[] patterns)
    {
        if (TopLevel.GetTopLevel(this) is not { } top)
            return null;
        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = title, FileTypeFilter = new[] { new FilePickerFileType(kind) { Patterns = patterns } } });
        return files.FirstOrDefault()?.TryGetLocalPath();
    }

    protected static async void Open(params string[] args) => await Shell.Run("/usr/bin/open", args);
}
