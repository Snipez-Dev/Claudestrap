using System;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;
using Wpf.Ui.Mvvm.Contracts;
using Wpf.Ui.Mvvm.Services;

namespace Claudestrap.UI.Elements.Base
{
    /// <summary>
    /// Base window class that integrates theme management and software rendering control.
    /// </summary>
    public abstract class WpfUiWindow : UiWindow, IDisposable
    {
        private static readonly Color Clay = Color.FromRgb(0xD9, 0x77, 0x57);
        private static readonly Color MidClay = Color.FromRgb(0xC6, 0x61, 0x3F);
        private static readonly Color DeepClay = Color.FromRgb(0xB5, 0x53, 0x2F);

        private static ResourceDictionary? _themeDictionary;
        private static Enums.Theme? _appliedTheme;

        private readonly IThemeService _themeService = new ThemeService();
        private bool _disposed = false;

        protected WpfUiWindow()
        {
            ApplyTheme();
            ApplyCorners();
            Topmost = App.Settings.Prop.TopMost;
        }

        /// <summary>
        /// Applies the current theme based on application settings.
        /// </summary>
        public void ApplyTheme()
        {
            var theme = App.Settings.Prop.Theme2.GetFinal();

            if (Application.Current is not { } app || (theme == _appliedTheme && theme != Enums.Theme.Custom))
                return;

            bool light = theme == Enums.Theme.Light;
            var type = light ? ThemeType.Light : ThemeType.Dark;

            _themeService.SetTheme(type);

            app.Resources["AppLogo"] = BootstrapperIconEx.LoadLogo(light);

            var dictionary = (theme == Enums.Theme.Custom ? LoadCustomTheme() : null)
                ?? new ResourceDictionary { Source = new Uri($"pack://application:,,,/UI/Style/{theme}.xaml") };

            if (light)
                Accent.Apply(DeepClay, DeepClay, DeepClay, DeepClay);
            else if (ThemeTint.Apply(dictionary) is { } tint)
                Accent.Apply(tint.Light, tint.Light, tint.Mid, tint.Light);
            else
                Accent.Apply(Clay, Clay, MidClay, Clay);

            var merged = app.Resources.MergedDictionaries;
            merged.Add(dictionary);
            if (_themeDictionary is not null)
                merged.Remove(_themeDictionary);

            _themeDictionary = dictionary;
            _appliedTheme = theme;
        }

        public static void ApplyCorners()
        {
            if (Application.Current is not { } app)
                return;

            int radius = Math.Clamp(App.Settings.Prop.CornerRadius, 0, 12);
            app.Resources["ControlCornerRadius"] = new CornerRadius(radius);
            app.Resources["OverlayCornerRadius"] = new CornerRadius(radius);
            app.Resources["PopupCornerRadius"] = new CornerRadius(radius);
            app.Resources["UiRadiusSmall"] = new CornerRadius(Math.Round(radius * 0.6));
            app.Resources["UiRadiusLarge"] = new CornerRadius(Math.Round(radius * 1.6));
        }

        private static ResourceDictionary? LoadCustomTheme()
        {
            string path = Path.Combine(Paths.Base, "Custom.xaml");
            if (!File.Exists(path))
                return null;

            try
            {
                using var stream = File.OpenRead(path);
                return (ResourceDictionary)XamlReader.Load(stream);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("WpfUiWindow::LoadCustomTheme", ex);
                Frontend.ShowMessageBox($"Failed to load Custom.xaml:\n{ex.Message}\nUsing the default custom theme.", MessageBoxImage.Warning);
                return null;
            }
        }

        /// <summary>
        /// Enables software rendering if configured in settings.
        /// </summary>
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            if (App.Settings.Prop.WPFSoftwareRender || App.LaunchSettings.NoGPUFlag.Active)
            {
                if (PresentationSource.FromVisual(this) is HwndSource hwndSource)
                {
                    hwndSource.CompositionTarget.RenderMode = RenderMode.SoftwareOnly;
                }
            }
        }

        /// <summary>
        /// Cleans up resources on window close.
        /// </summary>
        protected override void OnClosed(EventArgs e)
        {
            Dispose();
            base.OnClosed(e);
        }

        /// <summary>
        /// Disposes the window and internal services.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            if (_themeService is IDisposable disposable)
                disposable.Dispose();

            _disposed = true;
        }
    }
}
