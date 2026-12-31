using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Claudestrap.Helpers
{
    public static class SmoothScrollBehavior
    {
        private static readonly DependencyProperty VerticalOffsetProxyProperty =
            DependencyProperty.RegisterAttached(
                "VerticalOffsetProxy",
                typeof(double),
                typeof(SmoothScrollBehavior),
                new PropertyMetadata(0.0, OnVerticalOffsetProxyChanged));

        private static readonly DependencyProperty TargetOffsetProperty =
            DependencyProperty.RegisterAttached(
                "TargetOffset",
                typeof(double),
                typeof(SmoothScrollBehavior),
                new PropertyMetadata(0.0));

        static SmoothScrollBehavior()
        {
            EventManager.RegisterClassHandler(
                typeof(ScrollViewer),
                UIElement.PreviewMouseWheelEvent,
                new MouseWheelEventHandler(OnPreviewMouseWheel),
                true);
        }

        private static void OnVerticalOffsetProxyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ScrollViewer sv)
            {
                sv.ScrollToVerticalOffset((double)e.NewValue);
            }
        }

        private static void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (sender is not ScrollViewer sv) return;
            if (IsInsideDataGrid(sv)) return;
            // Only the innermost scrollable list may react, so a dropdown does not also scroll the page behind it
            var inner = FindScrollTarget(e.OriginalSource as DependencyObject, out bool inPopup);
            if (inner != sv)
            {
                if (inner == null && inPopup) e.Handled = true;
                return;
            }

            e.Handled = true;
            double delta = -e.Delta * 0.4;
            double current = sv.VerticalOffset;
            double pending = (double)sv.GetValue(TargetOffsetProperty);
            // after dragging the scrollbar the stored target is stale, so continue from what is on screen
            if (Math.Abs(pending - current) > 300) pending = current;
            double target = Math.Max(0, Math.Min(pending + delta, sv.ScrollableHeight));
            sv.SetValue(TargetOffsetProperty, target);

            var animation = new DoubleAnimation
            {
                From = current,
                To = target,
                Duration = TimeSpan.FromMilliseconds(160),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            animation.FillBehavior = FillBehavior.Stop;
            animation.Completed += (s, a) => sv.SetValue(VerticalOffsetProxyProperty, target);

            sv.BeginAnimation(VerticalOffsetProxyProperty, animation);
        }

        private static ScrollViewer? FindScrollTarget(DependencyObject? node, out bool inPopup)
        {
            inPopup = false;
            while (node != null)
            {
                if (node is ScrollViewer viewer && viewer.ScrollableHeight > 0) return viewer;

                var parent = node is Visual ? VisualTreeHelper.GetParent(node) : null;
                parent ??= LogicalTreeHelper.GetParent(node);
                if (parent is System.Windows.Controls.Primitives.Popup)
                {
                    inPopup = true;
                    return null;
                }
                node = parent;
            }
            return null;
        }

        private static bool IsInsideDataGrid(DependencyObject obj)
        {
            while (obj != null)
            {
                if (obj is DataGrid) return true;
                obj = VisualTreeHelper.GetParent(obj);
            }
            return false;
        }
    }
}