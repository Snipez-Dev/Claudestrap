using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Claudestrap.Ui.Pages;

public class EditorPage : Page
{
    private readonly FlagSet _flags;
    private readonly TextBox _text = new() { AcceptsReturn = true, FontFamily = new FontFamily("Menlo, Consolas"), FontSize = 13, VerticalContentAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 28, 12) };

    public EditorPage(FlagSet flags)
    {
        _flags = flags;
        Content = _text;
    }

    public override void Shown() => _text.Text = JsonSerializer.Serialize(_flags.All, new JsonSerializerOptions { WriteIndented = true });

    public string? Read()
    {
        try
        {
            var flags = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(string.IsNullOrWhiteSpace(_text.Text) ? "{}" : _text.Text) ?? new();
            var bad = flags.FirstOrDefault(f => f.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array or JsonValueKind.Null);
            if (bad.Key is not null)
                return $"{bad.Key} needs a simple value.";
            _flags.All = flags;
            return null;
        }
        catch (JsonException ex) { return $"The FastFlags are not valid JSON (line {ex.LineNumber + 1})."; }
    }

    public override string? Save()
    {
        App.Settings.Flags = new(_flags.All);
        return null;
    }
}
