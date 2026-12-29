using System.Windows;
using System.Windows.Media;

namespace Claudestrap.Utility
{
    public static class ThemeTint
    {
        private static readonly Color Ground = Color.FromRgb(0x10, 0x0C, 0x0A), Text = Color.FromRgb(0xF5, 0xEF, 0xEB);

        public static (Color Light, Color Mid, Color Deep)? Apply(ResourceDictionary theme)
        {
            if (theme.Contains("BackgroundBase"))
                return null;

            var raw = new[] { "Primary", "Secondary", "Third" }.Select(n => theme["WindowBackgroundColor" + n]).OfType<Color>().Select(c => Mix(Ground, c, c.A / 255.0)).ToArray();
            var stops = raw.Select(c => Limit(c, 0.075)).ToArray();
            if (stops.Length < 3 || stops.All(c => c == Color.FromRgb(0x15, 0x10, 0x0E)))
                return null;

            var gradient = new LinearGradientBrush { StartPoint = new Point(1, 1), EndPoint = new Point(0, 0) };
            gradient.GradientStops.Add(new GradientStop(stops[0], 0));
            gradient.GradientStops.Add(new GradientStop(stops[1], 0.7));
            gradient.GradientStops.Add(new GradientStop(stops[2], 1));
            gradient.Freeze();
            theme["BackgroundBase"] = gradient;

            var mid = Color.FromRgb((byte)stops.Average(c => c.R), (byte)stops.Average(c => c.G), (byte)stops.Average(c => c.B));
            void Put(string key, Brush brush)
            {
                if (theme.Contains(key))
                    return;
                brush.Freeze();
                theme[key] = brush;
            }
            void Set(double light, params string[] keys)
            {
                foreach (string key in keys)
                    Put(key, new SolidColorBrush(Mix(mid, Text, light)));
            }
            Set(0.06, "SecondaryBg", "CardBg", "CommitBg");
            Set(0.13, "HighlightBg", "ProgressTrack", "ButtonDisabled", "GridColor");
            Set(0.2, "SelectedBg", "VersionBg", "LineColor");
            Set(0.68, "TextDescription", "OrText", "CommitText", "IconColor");

            var strong = raw.OrderByDescending(Chroma).First();
            Color a = Tone(strong, 0.6, 0.85, 0.3), b = Tone(strong, 0.68, 0.75, 0.21), deep = Tone(strong, 0.74, 0.7, 0.17), high = Tone(strong, 0.5, 0.92, 0.38);
            Put("ButtonGradient", new LinearGradientBrush(a, deep, 90));
            Put("ButtonGradientHover", new LinearGradientBrush(high, b, 90));
            Put("ButtonBase", new SolidColorBrush(deep));
            Put("ButtonHover", new SolidColorBrush(b));
            Put("LinkBrush", new SolidColorBrush(a));
            Put("SearchHighlightBrush", new SolidColorBrush(Fade(a, 0x66)));
            Put("BorderSubtle", new SolidColorBrush(Fade(a, 0x33)));
            Put("ProgressFill", new LinearGradientBrush(new GradientStopCollection
            {
                new(b, 0), new(high, 0.25), new(Mix(high, Colors.White, 0.35), 0.5), new(high, 0.75), new(b, 1)
            }, 0));
            Put("BackgroundGlow", new RadialGradientBrush(new GradientStopCollection { new(Fade(a, 0x3D), 0), new(Fade(a, 0x14), 0.55), new(Fade(a, 0), 1) })
            {
                Center = new Point(0.82, 0.05), GradientOrigin = new Point(0.82, 0.05), RadiusX = 0.85, RadiusY = 1.05
            });
            theme["ButtonShadow"] = b;
            return (a, b, deep);
        }

        private static int Chroma(Color c) => Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B));

        private static Color Fade(Color c, byte alpha) => Color.FromArgb(alpha, c.R, c.G, c.B);

        private static Color Tone(Color from, double saturation, double value, double limit)
        {
            double max = Math.Max(from.R, Math.Max(from.G, from.B)), range = Chroma(from);
            byte Part(byte channel) => (byte)Math.Round(255 * value * (1 - (range < 12 ? 0 : saturation * (max - channel) / range)));
            return Limit(Color.FromRgb(Part(from.R), Part(from.G), Part(from.B)), limit);
        }

        private static Color Limit(Color c, double max)
        {
            while (0.2126 * c.ScR + 0.7152 * c.ScG + 0.0722 * c.ScB > max)
                c = Mix(c, Ground, 0.08);
            return c;
        }

        private static Color Mix(Color a, Color b, double part) => Color.FromRgb(
            (byte)Math.Round(a.R + (b.R - a.R) * part), (byte)Math.Round(a.G + (b.G - a.G) * part), (byte)Math.Round(a.B + (b.B - a.B) * part));
    }
}
