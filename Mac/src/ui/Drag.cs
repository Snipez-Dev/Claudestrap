using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace Claudestrap.Ui;

public static class Drag
{
    public static void Enable(Window win, double height = double.MaxValue) => win.PointerPressed += (_, e) =>
    {
        if (!e.GetCurrentPoint(win).Properties.IsLeftButtonPressed || e.GetPosition(win).Y > height || !IsFree(e.Source as Visual))
            return;

        if (e.ClickCount == 2 && win.CanMaximize)
            win.WindowState = win.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        else
            win.BeginMoveDrag(e);
    };

    public static bool IsFree(Visual? v) => v is not null && v.GetSelfAndVisualAncestors().All(x => x is not (Button or ComboBox or TextBox or Slider or RadioButton));
}
