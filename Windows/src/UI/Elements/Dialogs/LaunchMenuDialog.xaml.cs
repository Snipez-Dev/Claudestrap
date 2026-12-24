using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Claudestrap.UI.ViewModels.Dialogs;
using Claudestrap.UI.ViewModels.Installer;
using Wpf.Ui.Mvvm.Interfaces;
using Claudestrap.Utility;

namespace Claudestrap.UI.Elements.Dialogs
{
    /// <summary>
    /// Interaction logic for LaunchMenuDialog.xaml
    /// </summary>
    public partial class LaunchMenuDialog
    {
        public NextAction CloseAction = NextAction.Terminate;

        public LaunchMenuDialog()
        {
            var viewModel = new LaunchMenuViewModel();
            viewModel.CloseWindowRequest += (_, closeAction) =>
            {
                CloseAction = closeAction;
                Close();
            };

            DataContext = viewModel;

            Closed += (_, _) => viewModel.CancelBackgroundWork();

            InitializeComponent();
            ContentRendered += (_, _) =>
            {
                LauncherStartup.FirstWindowReady();
                App.Logger.WriteLine("Startup", $"Menu rendered in {LauncherStartup.FirstWindowMilliseconds} ms after managed entry; settings ready at {LauncherStartup.SettingsReadyMilliseconds} ms.");
            };
        }

        private void Header_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            if (e.LeftButton != MouseButtonState.Pressed) return;

            WindowDrag.Begin(this);
        }

        private async void ExecutorBox_DropDownOpened(object sender, EventArgs e)
        {
            var model = (LaunchMenuViewModel)DataContext;
            await model.LoadExecutorsAsync();
            if (model.HasPinnedExecutors)
                return;
            await Dispatcher.InvokeAsync(() =>
                (ExecutorBox.ItemContainerGenerator.ContainerFromItem(ExecutorBox.SelectedItem) as FrameworkElement)?.BringIntoView(),
                System.Windows.Threading.DispatcherPriority.Background);
        }

        private void ExecutorBox_DropDownClosed(object sender, EventArgs e)
            => ((LaunchMenuViewModel)DataContext).SortExecutors();

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = System.Windows.WindowState.Minimized;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
