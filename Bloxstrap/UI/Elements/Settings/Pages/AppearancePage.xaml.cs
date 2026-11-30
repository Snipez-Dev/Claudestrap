using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Claudestrap.Enums;
using Claudestrap.UI.Elements.ContextMenu;
using Claudestrap.UI.ViewModels.Settings;

namespace Claudestrap.UI.Elements.Settings.Pages
{
    public partial class AppearancePage
    {
        private readonly AppearanceViewModel _appearanceViewModel;
        private bool isThemeInitialized = false;

        public AppearancePage()
        {
            InitializeComponent();

            _appearanceViewModel = new AppearanceViewModel();
            DataContext = _appearanceViewModel;
        }

        #region Existing Theme Logic

        public void CustomThemeSelection(object sender, SelectionChangedEventArgs e)
        {
            _appearanceViewModel.SelectedCustomTheme = (string)((ListBox)sender).SelectedItem;
            _appearanceViewModel.SelectedCustomThemeName = _appearanceViewModel.SelectedCustomTheme;

            _appearanceViewModel.OnPropertyChanged(nameof(_appearanceViewModel.SelectedCustomTheme));
            _appearanceViewModel.OnPropertyChanged(nameof(_appearanceViewModel.SelectedCustomThemeName));
        }

        private async void ThemeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!isThemeInitialized)
            {
                isThemeInitialized = true;
                return;
            }

            Frontend.ShowMessageBox(
                "Theme applied!\nIf the theme didn't apply, please restart Claudestrap.",
                MessageBoxImage.Information
            );
        }

        private void OptionControl_Loaded(object sender, RoutedEventArgs e)
        {
            var root = (DependencyObject)sender;

            var combo = FindChild<ComboBox>(root);
            var button = FindChild<Button>(root);

            if (combo == null || button == null)
                return;

            void Update()
            {
                button.Visibility =
                    combo.SelectedItem?.ToString() == "Custom"
                        ? Visibility.Visible
                        : Visibility.Collapsed;
            }

            combo.SelectionChanged += (_, __) => Update();

            Update();
        }

        private static T FindChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child is T match)
                    return match;

                var found = FindChild<T>(child);
                if (found != null)
                    return found;
            }
            return null;
        }

        private void OpenCustomThemeEditor_Click(object sender, RoutedEventArgs e)
        {
            var editor = new CustomThemeEditor();
            editor.Owner = Window.GetWindow(this);
            editor.ShowDialog();
        }

        #endregion

    }
}
