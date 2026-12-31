using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Claudestrap.UI.Elements.Controls
{
    // Background effects shared by the launch menu and the settings window
    public class ParticleCanvas : Canvas
    {
        private readonly Random _random = new();
        private readonly List<P> _particles = new();
        private readonly List<Ellipse> _aurora = new();
        private readonly DispatcherTimer _timer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(50) };
        private Rectangle? _flash;
        private Window? _window;
        private string _built = "";
        private Size _size;
        private double _phase;
        private int _wait, _fade;
        private DateTime _nextShootingStar;

        public ParticleCanvas()
        {
            IsHitTestVisible = false;
            _timer.Tick += (_, _) => Step();
            Loaded += (_, _) =>
            {
                _window = Window.GetWindow(this);
                if (_window != null) { _window.Activated += Resume; _window.Deactivated += Pause; }
                _timer.Start();
            };
            Unloaded += (_, _) =>
            {
                _timer.Stop();
                if (_window != null) { _window.Activated -= Resume; _window.Deactivated -= Pause; }
            };
        }

        // The global theme wins over the background animation, which wins over the snow toggle
        private static string Kind => App.Settings.Prop.Theme2 switch
        {
            Enums.Theme.Thunderstorm => "Thunderstorm",
            Enums.Theme.PolarNight => "Polar Night",
            _ => App.Settings.Prop.BackgroundEffect is "Rain" or "Stars" or "Bubbles" ? App.Settings.Prop.BackgroundEffect
                : App.Settings.Prop.SnowWOWSOCOOLWpfSnowbtw ? "Snow" : "Off"
        };

        private void Resume(object? sender, EventArgs e) => _timer.Start();

        private void Pause(object? sender, EventArgs e) => _timer.Stop();

        protected override void OnRenderSizeChanged(SizeChangedInfo info)
        {
            base.OnRenderSizeChanged(info);
            Clip = new RectangleGeometry(new Rect(info.NewSize), 12, 12);
        }

        private void Step()
        {
            double width = ActualWidth, height = ActualHeight;
            if (width <= 0 || height <= 0) return;

            string kind = Kind;
            if (kind != _built || Math.Abs(width - _size.Width) > 20 || Math.Abs(height - _size.Height) > 20)
                Build(kind, width, height);

            foreach (var p in _particles)
            {
                p.X += p.Dx;
                p.Y += p.Dy;

                if (p.Y > height + p.Size) p.Y = -p.Size;
                else if (p.Y < -p.Size) p.Y = height + p.Size;
                if (p.X < -p.Size) p.X = width + p.Size;
                else if (p.X > width + p.Size) p.X = -p.Size;

                if (kind is "Stars" or "Polar Night")
                {
                    p.Phase += p.Speed;
                    p.Shape.Opacity = 0.3 + 0.22 * Math.Sin(p.Phase);
                }

                SetLeft(p.Shape, p.X);
                SetTop(p.Shape, p.Y);
            }

            if (kind is "Stars" or "Polar Night" && DateTime.UtcNow >= _nextShootingStar)
            {
                ShootingStar(width, height);
                ScheduleShootingStar();
            }

            _phase += 0.02;
            for (int i = 0; i < _aurora.Count; i++)
            {
                SetLeft(_aurora[i], width * (i * 0.3 - 0.15 + 0.08 * Math.Sin(_phase + i * 2.1)));
                _aurora[i].Opacity = 0.18 + 0.08 * Math.Sin(_phase * 1.7 + i);
            }

            // One soft flash that fades out, every 6 to 14 seconds; no rapid flickering
            if (_flash == null) return;
            _flash.Width = width;
            _flash.Height = height;
            if (_fade > 0)
                _flash.Opacity = 0.16 * --_fade / 16;
            else if (--_wait <= 0)
            {
                _fade = 16;
                _wait = _random.Next(190, 450);
            }
        }

        private void ScheduleShootingStar() => _nextShootingStar = DateTime.UtcNow.AddSeconds(_random.Next(30, 61));

        // A short streak with a fading tail that crosses the upper part of the window once
        private void ShootingStar(double width, double height)
        {
            bool toRight = _random.Next(2) == 0;
            double startX = width * (toRight ? _random.NextDouble() * 0.4 : 0.6 + _random.NextDouble() * 0.4);
            double startY = height * _random.NextDouble() * 0.35;
            double dx = (toRight ? 1 : -1) * width * 0.45, dy = height * 0.3;
            double length = Math.Sqrt(dx * dx + dy * dy), tail = 70;

            var move = new TranslateTransform(startX, startY);
            var star = new Line
            {
                X1 = -dx / length * tail,
                Y1 = -dy / length * tail,
                StrokeThickness = 1.6,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Opacity = 0,
                RenderTransform = move,
                Stroke = new LinearGradientBrush(Color.FromArgb(0, 255, 255, 255), Colors.White, new Point(-dx / length * tail, -dy / length * tail), new Point(0, 0))
                {
                    MappingMode = BrushMappingMode.Absolute
                }
            };
            Children.Add(star);

            var duration = TimeSpan.FromMilliseconds(1100);
            var fade = new DoubleAnimationUsingKeyFrames { Duration = duration };
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(0.9, KeyTime.FromPercent(0.2)));
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(0.7, KeyTime.FromPercent(0.6)));
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(1)));
            fade.Completed += (_, _) => Children.Remove(star);

            move.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(startX, startX + dx, duration));
            move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(startY, startY + dy, duration));
            star.BeginAnimation(OpacityProperty, fade);
        }

        private void Build(string kind, double width, double height)
        {
            _built = kind;
            ScheduleShootingStar();
            _size = new Size(width, height);
            _particles.Clear();
            _aurora.Clear();
            _flash = null;
            Children.Clear();

            bool rainy = kind is "Rain" or "Thunderstorm";
            bool starry = kind is "Stars" or "Polar Night";

            // Rain runs at about 30 FPS, the calmer effects at 20 FPS; idle only checks for a new choice
            _timer.Interval = TimeSpan.FromMilliseconds(kind == "Off" ? 500 : rainy ? 30 : 50);
            if (kind == "Off") return;

            if (kind == "Polar Night")
            {
                var colors = new[] { Color.FromRgb(60, 255, 170), Color.FromRgb(40, 200, 230), Color.FromRgb(150, 100, 255) };
                for (int i = 0; i < colors.Length; i++)
                {
                    var band = new Ellipse
                    {
                        Width = width * 0.75,
                        Height = height * 0.4,
                        Fill = new RadialGradientBrush(colors[i], Color.FromArgb(0, colors[i].R, colors[i].G, colors[i].B))
                    };
                    SetTop(band, height * (i % 2 == 0 ? -0.15 : -0.05));
                    Children.Add(band);
                    _aurora.Add(band);
                }
            }

            for (int i = 0; i < 40; i++)
            {
                double size = kind == "Bubbles" ? _random.Next(8, 20) : starry ? _random.Next(2, 4) : _random.Next(2, 6);
                Shape shape = rainy
                    ? new Rectangle { Width = 1.5, Height = size * 4 }
                    : new Ellipse { Width = size, Height = size };
                shape.Opacity = _random.NextDouble() * 0.6 + 0.3;
                if (kind == "Bubbles")
                {
                    shape.SetResourceReference(Shape.StrokeProperty, "IconColor");
                    shape.StrokeThickness = 1;
                }
                else
                    shape.SetResourceReference(Shape.FillProperty, "IconColor");

                var p = new P
                {
                    Shape = shape,
                    X = _random.NextDouble() * width,
                    Y = _random.NextDouble() * height,
                    Dx = rainy || starry ? 0 : -0.3 + _random.NextDouble() * 0.6,
                    Dy = rainy ? (9 + _random.NextDouble() * 5) * 0.62
                        : starry ? 0
                        : kind == "Bubbles" ? -(0.4 + _random.NextDouble() * 0.9)
                        : 0.7 + _random.NextDouble() * 1.5,
                    Size = rainy ? size * 4 : size,
                    Phase = _random.NextDouble() * Math.PI * 2,
                    Speed = 0.02 + _random.NextDouble() * 0.05
                };
                SetLeft(shape, p.X);
                SetTop(shape, p.Y);
                Children.Add(shape);
                _particles.Add(p);
            }

            if (kind == "Thunderstorm")
            {
                _flash = new Rectangle { Fill = Brushes.White, Opacity = 0 };
                Children.Add(_flash);
                _wait = _random.Next(60, 120);
                _fade = 0;
            }
        }

        private sealed class P
        {
            public Shape Shape = null!;
            public double X, Y, Dx, Dy, Size, Phase, Speed;
        }
    }
}
