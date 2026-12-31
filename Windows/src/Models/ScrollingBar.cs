using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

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
            double target = Math.Max(0, Math.Min((double)sv.GetValue(TargetOffsetProperty) + delta, sv.ScrollableHeight));
            sv.SetValue(TargetOffsetProperty, target);

            var animation = new DoubleAnimation
            {
                From = (double)sv.GetValue(VerticalOffsetProxyProperty),
                To = target,
                Duration = TimeSpan.FromMilliseconds(250),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            animation.FillBehavior = FillBehavior.Stop;
            animation.Completed += (s, a) => sv.SetValue(VerticalOffsetProxyProperty, target);

            sv.BeginAnimation(VerticalOffsetProxyProperty, animation);

            if (Math.Abs(e.Delta) > 30)
            {
                if (!(sv.Effect is BlurEffect blur))
                {
                    blur = new BlurEffect { Radius = 0 };
                    sv.Effect = blur;
                }

                var blurAnim = new DoubleAnimation
                {
                    From = 2,
                    To = 0,
                    Duration = TimeSpan.FromMilliseconds(150),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                    FillBehavior = FillBehavior.Stop
                };
                blur.BeginAnimation(BlurEffect.RadiusProperty, blurAnim);
            }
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