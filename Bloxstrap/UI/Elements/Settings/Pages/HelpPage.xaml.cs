using Claudestrap.Utility;
using Microsoft.Win32;
using System;
using System.Windows;

namespace Claudestrap.UI.Elements.Settings.Pages
{
    public partial class HelpPage
    {
        public HelpPage()
        {
            InitializeComponent();
        }

        private void ExportDiagnostics_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "ZIP archive (*.zip)|*.zip",
                FileName = $"Claudestrap-diagnostics-{DateTime.Now:yyyyMMdd-HHmmss}.zip",
                OverwritePrompt = true
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                DiagnosticBundle.Create(dialog.FileName, App.Logger.FileLocation, App.Version);
                Frontend.ShowMessageBox("Diagnostic ZIP saved. Review it before sharing.");
            }
            catch (Exception ex)
            {
                Frontend.ShowMessageBox($"Could not export diagnostics: {ex.Message}", MessageBoxImage.Error);
            }
        }

        private void Expander_Scroll(object sender, System.Windows.Controls.Primitives.ScrollEventArgs e)
        {

        }
    }
}
