using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Drawing;

namespace Claudestrap.Extensions
{
    static class BootstrapperIconEx
    {
        public static BitmapImage LoadLogo(bool light) =>
            new(new Uri($"pack://application:,,,/{(light ? "ClaudestrapLight" : "Claudestrap")}.png"));

        public static ImageSource GetLogo(this BootstrapperIcon icon, bool light) =>
            icon == BootstrapperIcon.IconClaudestrap
                ? LoadLogo(light)
                : icon.GetIcon().GetImageSource();

        public static Bitmap GetLogoBitmap(this BootstrapperIcon icon, bool light, int size = 128)
        {
            if (icon != BootstrapperIcon.IconClaudestrap)
                return icon.GetIcon().GetSized(size, size).ToBitmap();

            using var stream = System.Windows.Application.GetResourceStream(LoadLogo(light).UriSource).Stream;
            using var img = Image.FromStream(stream);
            var bmp = new Bitmap(size, size);
            using var g = Graphics.FromImage(bmp);
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(img, 0, 0, size, size);
            return bmp;
        }

        public static IReadOnlyCollection<BootstrapperIcon> Selections => new BootstrapperIcon[]
        {
            BootstrapperIcon.IconClaudestrap,
            BootstrapperIcon.Icon2022,
            BootstrapperIcon.Icon2019,
            BootstrapperIcon.Icon2017,
            BootstrapperIcon.IconLate2015,
            BootstrapperIcon.IconEarly2015,
            BootstrapperIcon.Icon2011,
            BootstrapperIcon.Icon2008,
            BootstrapperIcon.IconCustom
        };

        // small note on handling icon sizes
        // i'm using multisize icon packs here with sizes 16, 24, 32, 48, 64 and 128
        // use this for generating multisize packs: https://www.aconvert.com/icon/

        public static Icon GetIcon(this BootstrapperIcon icon)
        {
            const string LOG_IDENT = "BootstrapperIconEx::GetIcon";

            // load the custom icon file
            if (icon == BootstrapperIcon.IconCustom)
            {
                Icon? customIcon = null;
                string location = App.Settings.Prop.BootstrapperIconCustomLocation;

                if (String.IsNullOrEmpty(location)) 
                {
                    App.Logger.WriteLine(LOG_IDENT, "Warning: custom icon is not set.");
                }
                else
                {
                    try
                    {
                        customIcon = new Icon(location);
                    }
                    catch (Exception ex)
                    {
                        App.Logger.WriteLine(LOG_IDENT, $"Failed to load custom icon!");
                        App.Logger.WriteException(LOG_IDENT, ex);
                    }
                }

                return customIcon ?? Properties.Resources.IconClaudestrap;
            }

            return icon switch
            {
                BootstrapperIcon.IconClaudestrap => Properties.Resources.IconClaudestrap,
                BootstrapperIcon.Icon2008 => Properties.Resources.Icon2008,
                BootstrapperIcon.Icon2011 => Properties.Resources.Icon2011,
                BootstrapperIcon.IconEarly2015 => Properties.Resources.IconEarly2015,
                BootstrapperIcon.IconLate2015 => Properties.Resources.IconLate2015,
                BootstrapperIcon.Icon2017 => Properties.Resources.Icon2017,
                BootstrapperIcon.Icon2019 => Properties.Resources.Icon2019,
                BootstrapperIcon.Icon2022 => Properties.Resources.Icon2022,
                _ => Properties.Resources.IconClaudestrap
            };
        }
    }
}
