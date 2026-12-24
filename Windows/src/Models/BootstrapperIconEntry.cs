using System.Windows.Media;

namespace Claudestrap.Models
{
    public class BootstrapperIconEntry
    {
        public BootstrapperIcon IconType { get; set; }
        public ImageSource ImageSource => IconType.GetLogo(App.Settings.Prop.Theme2.GetFinal() == Theme.Light);
    }
}
