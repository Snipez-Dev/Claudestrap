using System.Windows;
using System.Windows.Input;
using Claudestrap.UI.ViewModels.Settings;
using Wpf.Ui.Mvvm.Contracts;

namespace Claudestrap.UI.Elements.Settings.Pages
{
    public partial class GBSEditorPage
    {
        private GBSEditorViewModel _viewModel = null!;

        public GBSEditorPage()
        {
            SetupViewModel();
            InitializeComponent();
        }

        private void SetupViewModel()
        {
            _viewModel = new GBSEditorViewModel();
            DataContext = _viewModel;
        }

    }
}