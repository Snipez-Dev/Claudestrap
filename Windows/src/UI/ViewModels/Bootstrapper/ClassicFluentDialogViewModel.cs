using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Claudestrap.UI.ViewModels.Bootstrapper
{
    public class ClassicFluentDialogViewModel : BootstrapperDialogViewModel
    {
        public double FooterOpacity => Environment.OSVersion.Version.Build >= 22000 ? 0.4 : 1;

        public ClassicFluentDialogViewModel(IBootstrapperDialog dialog) : base(dialog)
        {
            Icon = App.Settings.Prop.BootstrapperIcon.GetLogo(App.Settings.Prop.Theme2.GetFinal() == Enums.Theme.Light);
        }
    }
}
