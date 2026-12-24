using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Claudestrap.Integrations;
using Claudestrap.UI.ViewModels.Settings;

namespace Claudestrap.UI.Elements.Settings.Pages
{
    public partial class IntegrationsPage
    {
        public IntegrationsPage()
        {
            InitializeComponent();
            ActivityWatcher watcher = new ActivityWatcher();
            DataContext = new IntegrationsViewModel(watcher);
        }

        public void CustomIntegrationSelection(object sender, SelectionChangedEventArgs e)
        {
            IntegrationsViewModel viewModel = (IntegrationsViewModel)DataContext;
            viewModel.SelectedCustomIntegration = (CustomIntegration)((ListBox)sender).SelectedItem;
            viewModel.OnPropertyChanged(nameof(viewModel.SelectedCustomIntegration));
        }

        private void OpenMobileExplain_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new MobilePageExplain());
        }

        private void OpenDisyChatExplain_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new DiscordChatExplain());
        }
    }
}
