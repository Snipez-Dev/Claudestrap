using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Claudestrap.Integrations;
using Claudestrap.UI.Elements.Base;
using Claudestrap.UI.Elements.Controls;
using Claudestrap.UI.Elements.Dialogs;
using Claudestrap.UI.Elements.Settings.Pages;
using Claudestrap.UI.ViewModels.Settings;
using Wpf.Ui.Common;
using Wpf.Ui.Controls;
using Wpf.Ui.Controls.Interfaces;
using Wpf.Ui.Mvvm.Contracts;
using Path = System.IO.Path;

namespace Claudestrap.UI.Elements.Settings
{
    public partial class MainWindow : INavigationWindow
    {
        private Models.Persistable.WindowState _state => App.State.Prop.SettingsWindow;
        private readonly Random _snowRandom = new();
        private readonly List<Snowflake> _snowflakes = new();
        private readonly DispatcherTimer _snowTimer;
        private AppearanceViewModel _appearanceViewModel;
        private DispatcherTimer _backgroundUpdateTimer;
        private string? _currentBackgroundPath;
        private FileSystemWatcher? _appearanceViewModelWatcher;
        private DispatcherTimer _searchDebounceTimer;
        private List<TextBlock> _allTextBlocksCache = new List<TextBlock>();
        private Page _lastPage = null;
        private readonly Dictionary<Wpf.Ui.Controls.NavigationItem, Wpf.Ui.Common.SymbolRegular> _defaultIcons = new();
        private string TabsConfigPath => Path.Combine(Paths.Base, "TabsConfig.json");
        private readonly List<Type> _pagesToHideSearchBox = new List<Type> // idfk my lazy bum ass didnt wanna spent 4000hours tranna figure another way for all tis bullshit of work took me 1 day for this shit FAHHHHHHHHHH WSEIEWMIEWOMHGEW
        {
        typeof(FastFlagEditorPage),
        typeof(NewsPage),
        typeof(NvidiaFFlagEditorPage),
        typeof(ServerBrowserPage),
        };

        public MainWindow(bool showAlreadyRunningWarning)
        {
            InitializeComponent();
            InitializeViewModel();
            InitializeWindowState();
            UpdateButtonContent();
            RegisterHoverIcons();
            _appearanceViewModel = new AppearanceViewModel();
            InitializeBackgroundSettingsWatcher();
            ApplyBackgroundSettings();
            GlobalSearchBox.LostFocus += GlobalSearchBox_LostFocus;
            UpdateFastFlagEditorVisibility();
            _snowTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromMilliseconds(50)
            };
            _snowTimer.Tick += SnowTimer_Tick;
            _currentBackgroundPath = _appearanceViewModel.BackgroundFilePath;

            _backgroundUpdateTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _backgroundUpdateTimer.Tick += BackgroundUpdateTimer_Tick;
            _backgroundUpdateTimer.Start();

            SizeChanged += MainWindow_SizeChanged;

            RootFrame.Navigated += RootFrame_Navigated;

            App.Logger.WriteLine("MainWindow", "Initializing settings window");

            if (DataContext is MainWindowViewModel vm && vm.Tabs == null)
                vm.Tabs = new ObservableCollection<TabItemViewModel>();

            if (showAlreadyRunningWarning)
                _ = ShowAlreadyRunningSnackbarAsync();
        }


        private void RegisterHoverIcons()
        {
            IEnumerable<Wpf.Ui.Controls.NavigationItem> allItems = RootNavigation.Items
                .OfType<Wpf.Ui.Controls.NavigationItem>()
                .Concat(RootNavigation.Footer.OfType<Wpf.Ui.Controls.NavigationItem>())
                .Where(i => i.Tag != null);

            foreach (Wpf.Ui.Controls.NavigationItem item in allItems)
            {
                Wpf.Ui.Common.SymbolRegular defaultIcon = item.Icon;
                _defaultIcons[item] = defaultIcon;

                item.MouseEnter += (s, e) =>
                {
                    if (Enum.TryParse<Wpf.Ui.Common.SymbolRegular>(item.Tag?.ToString(), out Wpf.Ui.Common.SymbolRegular hoverIcon))
                        item.Icon = hoverIcon;
                };

                item.MouseLeave += (s, e) =>
                {
                    item.Icon = defaultIcon;
                };
            }
        }

        private void SaveTabsStructure()
        {
            if (DataContext is not MainWindowViewModel vm) return;

            var blueprint = vm.Tabs.Select(tab => new TabBlueprint
            {
                Title = tab.Title,
                Headers = GetHeaderControls(tab),
                Options = GetOptionControls(tab)
            }).ToList();

            string json = JsonSerializer.Serialize(blueprint, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(TabsConfigPath, json);
        }

        private List<HeaderControlData> GetHeaderControls(TabItemViewModel tab)
        {
            var list = new List<HeaderControlData>();
            if (tab.PageInstance?.Content is not Grid root) return list;

            var headers = root.Children.OfType<StackPanel>().FirstOrDefault();
            if (headers == null) return list;

            foreach (var child in headers.Children)
            {
                if (child is System.Windows.Controls.Button btn)
                {
                    string content = btn.Content?.ToString();
                    if (content == "X" || content == "+") continue;
                }

                if (child is System.Windows.Controls.TextBox tb)
                {
                    list.Add(new HeaderControlData
                    {
                        Type = "TextBox",
                        Text = tb.Text,
                        Width = tb.Width,
                        Height = tb.Height,
                        Margin = new SerializableThickness(tb.Margin)
                    });
                }
                else if (child is System.Windows.Controls.Button actionBtn)
                {
                    list.Add(new HeaderControlData
                    {
                        Type = "Button",
                        Text = actionBtn.Content?.ToString() ?? "",
                        Width = actionBtn.Width,
                        Height = actionBtn.Height,
                        Margin = new SerializableThickness(actionBtn.Margin)
                    });
                }
            }
            return list;
        }

        private List<OptionControlData> GetOptionControls(TabItemViewModel tab)
        {
            var list = new List<OptionControlData>();
            if (tab.PageInstance?.Content is not Grid root) return list;

            var scroll = root.Children.OfType<ScrollViewer>().FirstOrDefault();
            if (scroll?.Content is not Grid controlsGrid) return list;

            foreach (var child in controlsGrid.Children.OfType<OptionControl>())
            {
                if (child.Content is Border border && border.Child is StackPanel stack)
                {
                    var textBlocks = stack.Children.OfType<TextBlock>().ToList();
                    var headerText = textBlocks.FirstOrDefault()?.Text ?? "";
                    var descText = textBlocks.Count > 1 ? textBlocks[1].Text : "";

                    var toggle = stack.Children.OfType<ToggleSwitch>().FirstOrDefault();

                    list.Add(new OptionControlData
                    {
                        Header = headerText,
                        Description = descText,
                        ControlType = "ToggleSwitch",
                        IsChecked = toggle?.IsChecked ?? false,
                        Margin = new SerializableThickness(toggle?.Margin ?? new Thickness(0, 5, 0, 0))
                    });
                }
            }
            return list;
        }
        private void LoadTabsStructure()
        {
            if (!File.Exists(TabsConfigPath)) return;
            if (DataContext is not MainWindowViewModel vm) return;

            try
            {
                string json = File.ReadAllText(TabsConfigPath);
                var blueprint = JsonSerializer.Deserialize<List<TabBlueprint>>(json);
                if (blueprint == null) return;

                vm.Tabs.Clear();

                foreach (var tabData in blueprint)
                {
                    var newTab = new TabItemViewModel { Title = tabData.Title };
                    var rootGrid = new Grid();
                    rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                    rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

                    var headerPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10) };

                    var deleteBtn = new System.Windows.Controls.Button
                    {
                        Content = "X",
                        Width = 34,
                        Height = 34,
                        Margin = new Thickness(0, 0, 5, 0)
                    };
                    deleteBtn.Click += (s, e) =>
                    {
                        vm.Tabs.Remove(newTab);
                        if (vm.SelectedTab == newTab)
                            vm.SelectedTab = vm.Tabs.FirstOrDefault();
                        SaveTabsStructure();
                    };
                    headerPanel.Children.Add(deleteBtn);
                    var plusBtn = new System.Windows.Controls.Button
                    {
                        Content = "+",
                        Width = 34,
                        Height = 34,
                        Margin = new Thickness(5, 0, 5, 0)
                    };
                    plusBtn.Click += (s, e) => OpenToolbox(newTab, vm);
                    headerPanel.Children.Add(plusBtn);

                    if (tabData.Headers != null)
                    {
                        foreach (var header in tabData.Headers)
                        {
                            if (header.Text == "X" || header.Text == "+") continue;

                            var btn = new System.Windows.Controls.Button
                            {
                                Content = header.Text,
                                Width = header.Width,
                                Height = header.Height,
                                Margin = header.Margin.ToThickness()
                            };
                            headerPanel.Children.Add(btn);
                        }
                    }

                    Grid.SetRow(headerPanel, 0);
                    rootGrid.Children.Add(headerPanel);

                    var scrollViewer = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
                    var controlsGrid = new Grid { Margin = new Thickness(10) };
                    for (int i = 0; i < 3; i++) controlsGrid.ColumnDefinitions.Add(new ColumnDefinition());
                    scrollViewer.Content = controlsGrid;
                    Grid.SetRow(scrollViewer, 1);
                    rootGrid.Children.Add(scrollViewer);

                    newTab.PageInstance = new Page { Background = Brushes.Transparent, Content = rootGrid };

                    if (tabData.Options != null)
                    {
                        foreach (var option in tabData.Options)
                        {
                            AddOption(option.Header, option.Description, true, newTab, vm);
                        }
                    }

                    vm.Tabs.Add(newTab);
                }

                if (vm.Tabs.Any()) vm.SelectedTab = vm.Tabs.First();
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine("MainWindow", $"Load Error: {ex.Message}");
            }
        }

        private void OpenToolbox(TabItemViewModel targetTab, MainWindowViewModel vm)
        {
            var toolboxWindow = new Window
            {
                Title = "Add Tools",
                Width = 320,
                Height = 400,
                Owner = this,
                Background = Brushes.Transparent
            };

            var backgroundGradient = new LinearGradientBrush
            {
                StartPoint = new Point(1, 1),
                EndPoint = new Point(0, 0)
            };

            backgroundGradient.GradientStops.Add(new GradientStop((Color)TryFindResource("WindowBackgroundColorPrimary"), 0.00));
            backgroundGradient.GradientStops.Add(new GradientStop((Color)TryFindResource("WindowBackgroundColorSecondary"), 0.80));
            backgroundGradient.GradientStops.Add(new GradientStop((Color)TryFindResource("WindowBackgroundColorThird"), 1.10));

            var rootGrid = new Grid { Background = backgroundGradient };

            var toolboxPanel = new StackPanel { Margin = new Thickness(15) };
            var scrollViewer = new ScrollViewer
            {
                Content = toolboxPanel,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };

            rootGrid.Children.Add(scrollViewer);
            toolboxWindow.Content = rootGrid;

            void CreateToolItem(string name, string desc)
            {
                var toolBtn = new System.Windows.Controls.Button
                {
                    Margin = new Thickness(0, 0, 0, 10),
                    Padding = new Thickness(10),
                    HorizontalContentAlignment = HorizontalAlignment.Left
                };

                var stack = new StackPanel();
                stack.Children.Add(new TextBlock { Text = name, FontWeight = FontWeights.Medium });
                stack.Children.Add(new TextBlock { Text = desc, FontSize = 12, TextWrapping = TextWrapping.Wrap });
                toolBtn.Content = stack;

                toolBtn.Click += (_, _) =>
                {
                    AddOption(name, desc, true, targetTab, vm);
                    SaveTabsStructure();
                    toolboxWindow.Close();
                };
                toolboxPanel.Children.Add(toolBtn);
            }

            CreateToolItem("FullBright", "Attempt to recreate Fullbright without FFlags.");
            CreateToolItem("Windows FPS Counter", "Displays your computer's FPS.");
            CreateToolItem("Enable Overlay", "Enables the Overlay Mods to work over Roblox.");
            CreateToolItem("Crosshair", "Show a crosshair on screen. (In-Game Only)");
            CreateToolItem("Current Time", "Displays the current system time.");
            CreateToolItem("Lighting Changer (BETA)", "Adds a Experimental overlay-based lighting changer. Customize your Roblox lighting.");
            CreateToolItem(Strings.Menu_Integrations_EnableActivityTracking_Title, Strings.Menu_Integrations_EnableActivityTracking_Description);
            CreateToolItem(Strings.Menu_Integrations_QueryServerLocation_Title, Strings.Menu_Integrations_QueryServerLocation_Description);
            CreateToolItem(Strings.Menu_Integrations_DesktopApp_Title, Strings.Menu_Integrations_DesktopApp_Description);
            CreateToolItem(Strings.Menu_Integrations_ShowGameActivity_Title, Strings.Menu_Integrations_ShowGameActivity_Description);
            CreateToolItem(Strings.Menu_Integrations_ShowAccountOnProfile_Title, Strings.Menu_Integrations_ShowAccountOnProfile_Description);
            CreateToolItem(Strings.Menu_Behaviour_ConfirmLaunches_Title, Strings.Menu_Behaviour_ConfirmLaunches_Description);
            CreateToolItem(Strings.Menu_Behaviour_ForceRobloxLanguage_Title, Strings.Menu_Behaviour_ForceRobloxLanguage_Description);
            CreateToolItem("Disable Background Window", "Disables Background Window when Launching Roblox");
            CreateToolItem("Disable RobloxCrashHandler", "Disables the RobloxCrashHandler that runs on startup, improving memory and RAM efficiency.");
            CreateToolItem("Exclusive Fullscreen", "Enables exclusive fullscreen mode. This may fix latency issues.");
            CreateToolItem("Background Snow", "Adds Snow to Claudestraps background (Restart Required)");
            CreateToolItem("Smooth ScrollBar", "Adds a Smooth ScrollBar Movement (Restart Required)");

            toolboxWindow.ShowDialog();
        }

        private void AddOption(string header, string description, bool isShared, TabItemViewModel newTab, MainWindowViewModel vm)
        {
            if (newTab.PageInstance?.Content is not Grid rootGrid) return;
            var controlsGrid = rootGrid.Children.OfType<ScrollViewer>().FirstOrDefault()?.Content as Grid;
            if (controlsGrid == null) return;

            int columns = 3;
            int index = controlsGrid.Children.Count;
            int row = index / columns;
            int col = index % columns;
            while (controlsGrid.RowDefinitions.Count <= row)
                controlsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var optionControl = new OptionControl { Margin = new Thickness(5) };
            var border = new Border
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8)
            };
            border.SetResourceReference(Border.BorderBrushProperty, "LineColor");

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock { Text = header, FontWeight = FontWeights.Bold });

            if (!string.IsNullOrEmpty(description))
            {
                stack.Children.Add(new TextBlock
                {
                    Text = description,
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 5, 0, 5)
                });
            }

            bool currentValue = GlobalToggleManager.Get(header);
            var toggle = new ToggleSwitch { IsChecked = currentValue, Margin = new Thickness(0, 5, 0, 0), Tag = header };

            toggle.Checked += (s, e) =>
            {
                GlobalToggleManager.Set(header, true);
                SaveTabsStructure();
            };

            toggle.Unchecked += (s, e) =>
            {
                GlobalToggleManager.Set(header, false);
                SaveTabsStructure();
            };

            stack.Children.Add(toggle);
            border.Child = stack;
            optionControl.Content = border;

            Grid.SetRow(optionControl, row);
            Grid.SetColumn(optionControl, col);
            controlsGrid.Children.Add(optionControl);

            newTab.Options[header] = currentValue;
        }

        private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) yield break;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T t) yield return t;
                foreach (var sub in FindVisualChildren<T>(child))
                    yield return sub;
            }
        }

        private void AddTab_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not MainWindowViewModel vm) return;

            if (vm.Tabs.Count >= 4)
            {
                // hmmmm yea 4 :nerd:
                return;
            }

            int nextNumber = 1;
            if (vm.Tabs.Any())
            {
                var existingNumbers = vm.Tabs
                    .Select(t => System.Text.RegularExpressions.Regex.Match(t.Title, @"\d+"))
                    .Where(m => m.Success)
                    .Select(m => int.Parse(m.Value))
                    .ToList();

                if (existingNumbers.Any())
                {
                    nextNumber = existingNumbers.Max() + 1;
                }
                else
                {
                    nextNumber = vm.Tabs.Count + 1;
                }
            }

            var newTab = new TabItemViewModel
            {
                Title = $"Tab #{nextNumber}"
            };

            var rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var headerPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(10)
            };

            var deleteButton = new System.Windows.Controls.Button
            {
                Content = "X",
                Width = 34,
                Height = 34,
                Margin = new Thickness(0, 0, 5, 0)
            };

            deleteButton.Click += (s, ev) =>
            {
                vm.Tabs.Remove(newTab);
                if (vm.SelectedTab == newTab)
                    vm.SelectedTab = vm.Tabs.FirstOrDefault();

                SaveTabsStructure();
            };

            var plusButton = new System.Windows.Controls.Button
            {
                Content = "+",
                Width = 34,
                Height = 34,
                Margin = new Thickness(5, 0, 0, 0)
            };
            headerPanel.Children.Add(deleteButton);
            headerPanel.Children.Add(plusButton);

            Grid.SetRow(headerPanel, 0);
            rootGrid.Children.Add(headerPanel);

            var scrollViewer = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            Grid.SetRow(scrollViewer, 1);
            rootGrid.Children.Add(scrollViewer);

            var controlsGrid = new Grid { Margin = new Thickness(10) };
            scrollViewer.Content = controlsGrid;

            int columns = 3;
            for (int i = 0; i < columns; i++)
                controlsGrid.ColumnDefinitions.Add(new ColumnDefinition());

            plusButton.Click += (_, _) =>
            {
                OpenToolbox(newTab, vm);
            };

            newTab.PageInstance = new Page { Background = Brushes.Transparent, Content = rootGrid };
            vm.Tabs.Add(newTab);
            vm.SelectedTab = newTab;

            SaveTabsStructure();
        }

        public static class GlobalToggleManager
        {
            public static bool Get(string key)
            {
                return key switch
                {
                    "FullBright" => App.Settings.Prop.Fullbright,
                    "Crosshair" => App.Settings.Prop.Crosshair,
                    "Enable Overlay" => App.Settings.Prop.OverlaysEnabled,
                    "Windows FPS Counter" => App.Settings.Prop.FPSCounter,
                    "Current Time" => App.Settings.Prop.CurrentTimeDisplay,
                    "Lighting Changer (BETA)" => App.Settings.Prop.MotionBlurOverlay,
                    var s when s == Strings.Menu_Integrations_EnableActivityTracking_Title => App.Settings.Prop.EnableActivityTracking,
                    var s when s == Strings.Menu_Integrations_QueryServerLocation_Title => App.Settings.Prop.ShowServerDetails,
                    var s when s == Strings.Menu_Integrations_DesktopApp_Title => App.Settings.Prop.UseDisableAppPatch,
                    var s when s == Strings.Menu_Integrations_ShowGameActivity_Title => App.Settings.Prop.UseDiscordRichPresence,
                    var s when s == Strings.Menu_Integrations_ShowAccountOnProfile_Title => App.Settings.Prop.ShowAccountOnRichPresence,
                    var s when s == Strings.Menu_Behaviour_ConfirmLaunches_Title => App.Settings.Prop.ConfirmLaunches,
                    var s when s == Strings.Menu_Behaviour_ForceRobloxLanguage_Title => App.Settings.Prop.ForceRobloxLanguage,
                    "Disable Background Window" => App.Settings.Prop.BackgroundWindow,
                    "Disable RobloxCrashHandler" => App.Settings.Prop.DisableCrash,
                    "Exclusive Fullscreen" => App.Settings.Prop.ExclusiveFullscreen,
                    "Background Snow" => App.Settings.Prop.SnowWOWSOCOOLWpfSnowbtw,
                    "Smooth ScrollBar" => App.Settings.Prop.SmooothBARRyesirikikthxlucipook,
                    _ => false
                };
            }

            public static void Set(string key, bool value)
            {
                switch (key)
                {
                    case "FullBright": App.Settings.Prop.Fullbright = value; break;
                    case "Crosshair": App.Settings.Prop.Crosshair = value; break;
                    case "Enable Overlay": App.Settings.Prop.OverlaysEnabled = value; break;
                    case "Windows FPS Counter": App.Settings.Prop.FPSCounter = value; break;
                    case "Current Time": App.Settings.Prop.CurrentTimeDisplay = value; break;
                    case "Lighting Changer (BETA)": App.Settings.Prop.MotionBlurOverlay = value; break;
                    case var s when s == Strings.Menu_Integrations_EnableActivityTracking_Title: App.Settings.Prop.EnableActivityTracking = value; break;
                    case var s when s == Strings.Menu_Integrations_QueryServerLocation_Title: App.Settings.Prop.ShowServerDetails = value; break;
                    case var s when s == Strings.Menu_Integrations_DesktopApp_Title: App.Settings.Prop.UseDisableAppPatch = value; break;
                    case var s when s == Strings.Menu_Integrations_ShowGameActivity_Title: App.Settings.Prop.UseDiscordRichPresence = value; break;
                    case var s when s == Strings.Menu_Integrations_ShowAccountOnProfile_Title: App.Settings.Prop.ShowAccountOnRichPresence = value; break;
                    case var s when s == Strings.Menu_Behaviour_ConfirmLaunches_Title: App.Settings.Prop.ConfirmLaunches = value; break;
                    case var s when s == Strings.Menu_Behaviour_ForceRobloxLanguage_Title: App.Settings.Prop.ForceRobloxLanguage = value; break;
                    case "Disable Background Window": App.Settings.Prop.BackgroundWindow = value; break;
                    case "Disable RobloxCrashHandler": App.Settings.Prop.DisableCrash = value; break;
                    case "Exclusive Fullscreen": App.Settings.Prop.ExclusiveFullscreen = value; break;
                    case "Background Snow": App.Settings.Prop.SnowWOWSOCOOLWpfSnowbtw = value; break;
                    case "Smooth ScrollBar": App.Settings.Prop.SmooothBARRyesirikikthxlucipook = value; break;
                }

                RefreshAllSwitches(key, value);
            }

            private static void RefreshAllSwitches(string key, bool value)
            {
                foreach (Window window in Application.Current.Windows)
                {
                    foreach (var toggle in FindVisualChildren<ToggleSwitch>(window))
                    {
                        if (toggle.Tag?.ToString() == key)
                        {
                            toggle.IsChecked = value;
                        }
                    }
                }
            }

            private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
            {
                if (parent == null) yield break;
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
                {
                    var child = VisualTreeHelper.GetChild(parent, i);
                    if (child is T t) yield return t;
                    foreach (var sub in FindVisualChildren<T>(child)) yield return sub;
                }
            }
        }

        private void WorkspaceTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (WorkspaceTabs.SelectedItem is TabItemViewModel tab)
            {
                if (tab.PageInstance != null)
                {
                    RootFrame.Navigate(tab.PageInstance);
                }
            }
        }

        private void RootFrame_Navigated(object sender, System.Windows.Navigation.NavigationEventArgs e)
        {
            _allTextBlocksCache.Clear();
            _lastPage = null;

            object currentPage = e.Content;
            if (currentPage != null && _pagesToHideSearchBox.Contains(currentPage.GetType()))
            {
                GlobalSearchBox.Visibility = Visibility.Collapsed;
            }
            else
            {
                GlobalSearchBox.Visibility = Visibility.Visible;
            }

            Wpf.Ui.Controls.NavigationItem selectedItem = RootNavigation.Items
                .OfType<Wpf.Ui.Controls.NavigationItem>()
                .Concat(RootNavigation.Footer.OfType<Wpf.Ui.Controls.NavigationItem>())
                .FirstOrDefault(i => i.IsActive);

            if (selectedItem != null && _defaultIcons.TryGetValue(selectedItem, out Wpf.Ui.Common.SymbolRegular icon))
                BreadcrumbIcon.Symbol = icon;
        }

        //fuck man I dont even understand whats going on in this code dont go asking me 👇 nvm it was just 3am I do understand..
        private void GlobalSearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_searchDebounceTimer == null)
            {
                _searchDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
                _searchDebounceTimer.Tick += (s, args) =>
                {
                    _searchDebounceTimer.Stop();
                    PerformSearch(GlobalSearchBox.Text.Trim().ToLower());
                };
            }

            _searchDebounceTimer.Stop();
            _searchDebounceTimer.Start();
        }

        private void GlobalSearchBox_LostFocus(object sender, RoutedEventArgs e)
        {
            GlobalSearchBox.Text = "";
            PerformSearch("");
        }

        private void PerformSearch(string query)
        {
            if (!(RootFrame.Content is Page page)) return;

            if (page != _lastPage)
            {
                _allTextBlocksCache.Clear();
                _lastPage = page;
            }

            if (!_allTextBlocksCache.Any())
                CacheAllTextBlocks(page);

            if (string.IsNullOrEmpty(query))
            {
                foreach (var tb in _allTextBlocksCache)
                    tb.Background = Brushes.Transparent;
                return;
            }

            var matches = new List<TextBlock>();

            foreach (var tb in _allTextBlocksCache)
            {
                if (IsFuzzyMatch(tb.Text, query))
                {
                    tb.SetResourceReference(TextBlock.BackgroundProperty, "SearchHighlightBrush");
                    FlashHighlight(tb);
                    matches.Add(tb);
                }
                else
                {
                    tb.Background = Brushes.Transparent;
                }
            }

            ScrollToClosestMatch(matches);
        }

        private void CacheAllTextBlocks(Page page)
        {
            _allTextBlocksCache.Clear();

            void Recurse(DependencyObject parent)
            {
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
                {
                    var child = VisualTreeHelper.GetChild(parent, i);

                    if (child is TextBlock textBlock && !string.IsNullOrWhiteSpace(textBlock.Text))
                        _allTextBlocksCache.Add(textBlock);

                    Recurse(child);
                }
            }

            Recurse(page);
        }

        private void ScrollToClosestMatch(List<TextBlock> matches)
        {
            if (!matches.Any()) return;

            foreach (var textBlock in matches)
            {
                ScrollViewer scrollViewer = null;
                DependencyObject parent = textBlock;
                while (parent != null)
                {
                    if (parent is ScrollViewer sv)
                    {
                        scrollViewer = sv;
                        break;
                    }
                    parent = VisualTreeHelper.GetParent(parent);
                }

                if (scrollViewer != null)
                {
                    GeneralTransform transform = textBlock.TransformToAncestor(scrollViewer);
                    Point position = transform.Transform(new Point(0, 0));

                    double viewportHeight = scrollViewer.ViewportHeight;
                    double elementTop = position.Y;
                    double elementBottom = elementTop + textBlock.ActualHeight;

                    if (elementBottom < 0 || elementTop > viewportHeight)
                    {
                        SmoothScrollTo(scrollViewer, scrollViewer.VerticalOffset + position.Y);
                    }

                    break;
                }
            }
        }

        private void SmoothScrollTo(ScrollViewer scrollViewer, double targetOffset)
        {
            double startOffset = scrollViewer.VerticalOffset;
            double distance = targetOffset - startOffset;
            int steps = 15;
            int currentStep = 0;

            DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(15) };
            timer.Tick += (s, e) =>
            {
                currentStep++;
                double t = (double)currentStep / steps;
                t = t * t * (3 - 2 * t);
                scrollViewer.ScrollToVerticalOffset(startOffset + distance * t);

                if (currentStep >= steps)
                    timer.Stop();
            };
            timer.Start();
        }

        private void FlashHighlight(TextBlock tb)
        {
            var originalBrush = tb.Background;
            DispatcherTimer flashTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            flashTimer.Tick += (s, e) =>
            {
                flashTimer.Stop();
                tb.Background = originalBrush;
            };
            flashTimer.Start();
        }

        private static bool IsFuzzyMatch(string text, string query)
        {
            text = text.ToLower();
            query = query.ToLower();

            if (text.Contains(query)) return true;

            int distance = LevenshteinDistance(text, query);
            int threshold = Math.Max(1, query.Length / 3);
            return distance <= threshold;
        }

        private static int LevenshteinDistance(string s, string t)
        {
            int n = s.Length;
            int m = t.Length;
            int[,] d = new int[n + 1, m + 1];

            for (int i = 0; i <= n; i++) d[i, 0] = i;
            for (int j = 0; j <= m; j++) d[0, j] = j;

            for (int i = 1; i <= n; i++)
            {
                for (int j = 1; j <= m; j++)
                {
                    int cost = s[i - 1] == t[j - 1] ? 0 : 1;
                    d[i, j] = Math.Min(
                        Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                        d[i - 1, j - 1] + cost
                    );
                }
            }
            return d[n, m];
        }

        private void AnimateOpacity(UIElement element, double toOpacity, double durationSeconds = 0.5)
        {
            if (element == null) return;

            var animation = new DoubleAnimation
            {
                To = toOpacity,
                Duration = TimeSpan.FromSeconds(durationSeconds),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };
            element.BeginAnimation(UIElement.OpacityProperty, animation);
        }

        private void InitializeBackgroundSettingsWatcher()
        {
            string filePath = Path.Combine(Paths.Base, "backgroundSettings.json");
            string? directory = Path.GetDirectoryName(filePath);
            string? fileName = Path.GetFileName(filePath);

            if (directory == null || fileName == null)
                return;

            _appearanceViewModelWatcher = new FileSystemWatcher(directory, fileName)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size
            };

            _appearanceViewModelWatcher.Changed += (s, e) =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    try
                    {
                        var newSettings = new AppearanceViewModel();

                        _appearanceViewModel.BackgroundFilePath = newSettings.BackgroundFilePath;
                        _appearanceViewModel.GradientOpacity = newSettings.GradientOpacity;
                    }
                    catch {}
                });
            };

            _appearanceViewModelWatcher.EnableRaisingEvents = true;
        }

        private void BackgroundUpdateTimer_Tick(object? sender, EventArgs e)
        {
            if (_appearanceViewModel == null) return;

            string? newPath = _appearanceViewModel.BackgroundFilePath;

            if (newPath != _currentBackgroundPath)
            {
                SetBackgroundImage(newPath);
            }

            if (_gradientLayerOpacity != _appearanceViewModel.GradientOpacity)
                GradientLayerOpacity = _appearanceViewModel.GradientOpacity;
        }

        private void ApplyBackgroundSettings()
        {
            if (!string.IsNullOrEmpty(_appearanceViewModel.BackgroundFilePath))
                SetBackgroundImage(_appearanceViewModel.BackgroundFilePath);

            GradientLayerOpacity = _appearanceViewModel.GradientOpacity;
        }

        private double _gradientLayerOpacity = 0;
        public double GradientLayerOpacity
        {
            get => _gradientLayerOpacity;
            set
            {
                if (_gradientLayerOpacity != value)
                {
                    _gradientLayerOpacity = value;

                    if (GradientLayer != null)
                        AnimateOpacity(GradientLayer, _gradientLayerOpacity);

                    if (_appearanceViewModel != null)
                        _appearanceViewModel.GradientOpacity = _gradientLayerOpacity;
                }
            }
        }

        public async Task SetBackgroundImage(string? path, bool loop = true)
        {
            if (BackgroundImage == null || BackgroundMedia == null || GradientLayer == null)
                return;

            if (BackgroundImage.Visibility == Visibility.Visible)
                await FadeOutElementAsync(BackgroundImage, 0.3);

            if (BackgroundMedia.Visibility == Visibility.Visible)
            {
                BackgroundMedia.Stop();
                BackgroundMedia.MediaEnded -= BackgroundMedia_MediaEnded;
                await FadeOutElementAsync(BackgroundMedia, 0.3);
            }

            WpfAnimatedGif.ImageBehavior.SetAnimatedSource(BackgroundImage, null);

            AnimateOpacity(GradientLayer, _appearanceViewModel?.GradientOpacity ?? 0.5);
            GradientLayer.Visibility = Visibility.Visible;

            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                _currentBackgroundPath = null;
                BackgroundImage.Visibility = Visibility.Collapsed;
                BackgroundMedia.Visibility = Visibility.Collapsed;
                return;
            }

            _currentBackgroundPath = path;
            string ext = Path.GetExtension(path).ToLowerInvariant();

            if (ext is ".png" or ".jpg" or ".jpeg" or ".bmp")
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(path, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();

                BackgroundImage.Source = bitmap;
                BackgroundImage.Visibility = Visibility.Visible;
                BackgroundMedia.Visibility = Visibility.Collapsed;

                await FadeInElementAsync(BackgroundImage, 0.5);
            }
            else if (ext == ".gif")
            {
                var gifSource = new BitmapImage(new Uri(path, UriKind.Absolute));
                WpfAnimatedGif.ImageBehavior.SetAnimatedSource(BackgroundImage, gifSource);
                WpfAnimatedGif.ImageBehavior.SetRepeatBehavior(
                    BackgroundImage,
                    loop ? System.Windows.Media.Animation.RepeatBehavior.Forever : new System.Windows.Media.Animation.RepeatBehavior(1)
                );

                BackgroundImage.Visibility = Visibility.Visible;
                BackgroundMedia.Visibility = Visibility.Collapsed;

                await FadeInElementAsync(BackgroundImage, 0.5);
            }
            else if (ext is ".mp4" or ".webm" or ".avi" or ".mov")
            {
                BackgroundMedia.Source = new Uri(path, UriKind.Absolute);
                BackgroundMedia.Visibility = Visibility.Visible;
                BackgroundImage.Visibility = Visibility.Collapsed;
                BackgroundMedia.LoadedBehavior = MediaState.Manual;
                BackgroundMedia.UnloadedBehavior = MediaState.Stop;
                BackgroundMedia.Volume = 0;

                if (loop)
                    BackgroundMedia.MediaEnded += BackgroundMedia_MediaEnded;

                BackgroundMedia.Play();
                await FadeInElementAsync(BackgroundMedia, 0.5);
            }
        }

        private Task FadeOutElementAsync(UIElement element, double durationSeconds)
        {
            if (element == null) return Task.CompletedTask;

            var tcs = new TaskCompletionSource<bool>();
            var animation = new DoubleAnimation
            {
                To = 0,
                Duration = TimeSpan.FromSeconds(durationSeconds),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };
            animation.Completed += (s, e) =>
            {
                element.Visibility = Visibility.Collapsed;
                tcs.SetResult(true);
            };
            element.BeginAnimation(UIElement.OpacityProperty, animation);
            return tcs.Task;
        }

        private Task FadeInElementAsync(UIElement element, double durationSeconds)
        {
            if (element == null) return Task.CompletedTask;

            var tcs = new TaskCompletionSource<bool>();
            element.Visibility = Visibility.Visible;

            var animation = new DoubleAnimation
            {
                To = 1,
                Duration = TimeSpan.FromSeconds(durationSeconds),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };
            animation.Completed += (s, e) => tcs.SetResult(true);
            element.BeginAnimation(UIElement.OpacityProperty, animation);

            return tcs.Task;
        }

        private void BackgroundMedia_MediaEnded(object? sender, RoutedEventArgs e)
        {
            if (sender is MediaElement media)
            {
                media.Position = TimeSpan.Zero;
                media.Play();
            }
        }

        public void UpdateFastFlagEditorVisibility()
        {
            if (FastFlagEditorNavItem == null)
                return;

            var shouldBeVisible = !App.Settings.Prop.LockDefault;
            if (FastFlagEditorNavItem.Visibility == (shouldBeVisible ? Visibility.Visible : Visibility.Collapsed))
                return;

            FastFlagEditorNavItem.Visibility = shouldBeVisible ? Visibility.Visible : Visibility.Collapsed;
        }

        private void MainWindow_Loaded(object? sender, RoutedEventArgs e)
        {
            LoadTabsStructure();
            InitializeNavigation();
            if (ParticleKind != "Off")
            {
                InitSnow();
                _snowTimer.Start();
                if (SnowCanvas != null)
                    SnowCanvas.Visibility = Visibility.Visible;
            }
            else
            {
                if (SnowCanvas != null)
                    SnowCanvas.Visibility = Visibility.Collapsed;
            }
        }

        private Size _lastSnowCanvasSize = Size.Empty;
        private void MainWindow_SizeChanged(object? sender, SizeChangedEventArgs e)
        {
            if (SnowCanvas == null)
                return;

            var newSize = new Size(SnowCanvas.ActualWidth, SnowCanvas.ActualHeight);
            if (newSize.Width <= 0 || newSize.Height <= 0)
                return;
            const double minDelta = 20.0;
            if (Math.Abs(newSize.Width - _lastSnowCanvasSize.Width) < minDelta &&
                Math.Abs(newSize.Height - _lastSnowCanvasSize.Height) < minDelta)
                return;

            _lastSnowCanvasSize = newSize;
            InitSnow();
        }

        private static string ParticleKind =>
            App.Settings.Prop.BackgroundEffect is "Rain" or "Stars" or "Bubbles" ? App.Settings.Prop.BackgroundEffect
            : App.Settings.Prop.SnowWOWSOCOOLWpfSnowbtw ? "Snow" : "Off";

        private const int FlakeCount = 40;
        private void InitSnow()
        {
            if (SnowCanvas == null) return;

            double width = SnowCanvas.ActualWidth;
            double height = SnowCanvas.ActualHeight;

            if (width <= 0 || height <= 0)
                return;

            if (_snowflakes.Count == FlakeCount)
                return;

            _snowflakes.Clear();
            SnowCanvas.Children.Clear();

            for (int i = 0; i < FlakeCount; i++)
            {
                string kind = ParticleKind;
                double size = kind == "Bubbles" ? _snowRandom.Next(8, 20) : kind == "Stars" ? _snowRandom.Next(2, 4) : _snowRandom.Next(2, 6);
                Shape shape = kind == "Rain"
                    ? new Rectangle { Width = 1.5, Height = size * 4 }
                    : new Ellipse { Width = size, Height = size };
                shape.Opacity = _snowRandom.NextDouble() * 0.6 + 0.3;
                if (kind == "Bubbles")
                {
                    shape.SetResourceReference(Shape.StrokeProperty, "IconColor");
                    shape.StrokeThickness = 1;
                }
                else
                {
                    shape.SetResourceReference(Shape.FillProperty, "IconColor");
                }
                SnowCanvas.Children.Add(shape);

                _snowflakes.Add(new Snowflake
                {
                    Shape = shape,
                    X = _snowRandom.NextDouble() * width,
                    Y = _snowRandom.NextDouble() * height,
                    SpeedY = kind switch
                    {
                        "Rain" => 9 + _snowRandom.NextDouble() * 5,
                        "Stars" => 0,
                        "Bubbles" => -(0.4 + _snowRandom.NextDouble() * 0.9),
                        _ => 0.7 + _snowRandom.NextDouble() * 1.5
                    },
                    DriftX = kind is "Rain" or "Stars" ? 0 : -0.3 + _snowRandom.NextDouble() * 0.6,
                    Size = kind == "Rain" ? size * 4 : size,
                    Phase = _snowRandom.NextDouble() * Math.PI * 2
                });
            }
        }

        private void UpdateSnow()
        {
            if (SnowCanvas == null) return;

            double width = SnowCanvas.ActualWidth;
            double height = SnowCanvas.ActualHeight;
            bool twinkle = ParticleKind == "Stars";

            for (int i = 0; i < _snowflakes.Count; i++)
            {
                var flake = _snowflakes[i];
                flake.Y += flake.SpeedY;
                flake.X += flake.DriftX;

                if (flake.Y > height + flake.Size) flake.Y = -flake.Size;
                else if (flake.Y < -flake.Size) flake.Y = height + flake.Size;
                if (flake.X < -flake.Size) flake.X = width + flake.Size;
                else if (flake.X > width + flake.Size) flake.X = -flake.Size;

                if (twinkle)
                {
                    flake.Phase += 0.06;
                    flake.Shape.Opacity = 0.15 + 0.75 * Math.Abs(Math.Sin(flake.Phase));
                }

                Canvas.SetLeft(flake.Shape, flake.X);
                Canvas.SetTop(flake.Shape, flake.Y);
            }
        }

        private void SnowTimer_Tick(object? sender, EventArgs e)
        {
            UpdateSnow();
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            if (ParticleKind != "Off")
                _snowTimer.Start();
        }

        protected override void OnDeactivated(EventArgs e)
        {
            base.OnDeactivated(e);
            _snowTimer.Stop();
        }

        private sealed class Snowflake
        {
            public Shape Shape { get; set; } = null!;
            public double Phase { get; set; }
            public double X { get; set; }
            public double Y { get; set; }
            public double SpeedY { get; set; }
            public double DriftX { get; set; }
            public double Size { get; set; }
        }

        #region Initialization

        private void InitializeViewModel()
        {
            var viewModel = new MainWindowViewModel();
            DataContext = viewModel;

            viewModel.RequestSaveNoticeEvent += OnRequestSaveNotice;
            viewModel.RequestSaveLaunchNoticeEvent += OnRequestSaveLaunchNotice;
            viewModel.RequestCloseWindowEvent += OnRequestCloseWindow;
        }

        private void UpdateButtonContent()
        {
            if (InstallLaunchButton == null)
                return;

            string versionsPath = Paths.Versions;

            InstallLaunchButton.Content =
                (Directory.Exists(versionsPath) && Directory.EnumerateFileSystemEntries(versionsPath).Any())
                    ? "Save and Launch"
                    : "Install";
        }

        private void InitializeWindowState()
        {
            if (_state.LeftUpdateV2 > SystemParameters.VirtualScreenWidth || _state.TopUpdateV2 > SystemParameters.VirtualScreenHeight)
            {
                _state.LeftUpdateV2 = 0;
                _state.TopUpdateV2 = 0;
            }

            if (_state.WidthUpdateV2 > 0) Width = _state.WidthUpdateV2;
            if (_state.HeightUpdateV2 > 0) Height = _state.HeightUpdateV2;

            if (_state.LeftUpdateV2 > 0 && _state.TopUpdateV2 > 0)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = _state.LeftUpdateV2;
                Top = _state.TopUpdateV2;
            }
        }

        private void ApplyModernNavigation()
        {
            if (!App.Settings.Prop.ModernNavigation)
                return;

            var groups = new List<(NavigationItem Header, List<NavigationItem> Children)>();
            List<NavigationItem>? current = null;
            foreach (object entry in RootNavigation.Items)
            {
                if (entry is not NavigationItem item)
                    current = null;
                else if (item.Content as string is "Core" or "Configuration")
                    groups.Add((item, current = new List<NavigationItem>()));
                else if (item.PageType is not null)
                    current?.Add(item);
                else
                    current = null;
            }

            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
            NavigationItem? opened = null;

            void Slide(NavigationItem child, bool show)
            {
                var duration = TimeSpan.FromMilliseconds(220);
                var ease = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut };
                double from = child.Visibility == Visibility.Visible ? child.ActualHeight : 0;
                child.Visibility = Visibility.Visible;
                child.ClipToBounds = true;
                child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                double full = Math.Max(48, child.DesiredSize.Height);

                var height = new System.Windows.Media.Animation.DoubleAnimation(from, show ? full : 0, duration) { EasingFunction = ease };
                height.Completed += (_, _) =>
                {
                    // a newer hover may have reversed the direction while this one was running
                    bool wanted = groups.Any(g => g.Header == opened && g.Children.Contains(child));
                    if (wanted)
                        child.BeginAnimation(MaxHeightProperty, null);
                    else
                        child.Visibility = Visibility.Collapsed;
                };
                child.BeginAnimation(MaxHeightProperty, height);
                child.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(show ? 1 : 0, duration));
            }

            void Open(NavigationItem? header)
            {
                timer.Stop();
                if (header is not null)
                    timer.Start();
                if (header == opened)
                    return;
                opened = header;

                foreach (var group in groups)
                {
                    bool show = group.Header == header;
                    group.Header.Icon = show ? Wpf.Ui.Common.SymbolRegular.ChevronUp24 : Wpf.Ui.Common.SymbolRegular.ChevronDown24;
                    foreach (var child in group.Children)
                        if (show || child.Visibility == Visibility.Visible)
                            Slide(child, show);
                }
            }
            timer.Tick += (_, _) => Open(null);
            Closed += (_, _) => timer.Stop();

            foreach (var group in groups)
            {
                NavigationItem header = group.Header;
                header.IsEnabled = true;
                header.Opacity = 1;
                header.MouseEnter += (_, _) => Open(header);
                header.PreviewMouseLeftButtonUp += (_, _) => Open(header);
                header.Icon = Wpf.Ui.Common.SymbolRegular.ChevronDown24;
                foreach (var child in group.Children)
                    child.Visibility = Visibility.Collapsed;
            }
        }

        private void InitializeNavigation()
        {
            if (RootNavigation == null)
                return;

            var pages = RootNavigation.Items.Concat(RootNavigation.Footer).OfType<NavigationItem>().ToList();
            int page = App.State.Prop.LastPage;
            if (pages.ElementAtOrDefault(page)?.PageType is null)
                page = pages.FindIndex(x => x.PageType is not null);

            RootNavigation.SelectedPageIndex = page;
            RootNavigation.Navigated += SaveNavigation;
            ApplyModernNavigation();
        }

        #endregion
        #region Snackbar Events

        private void OnRequestSaveNotice(object? sender, EventArgs e)
        {
            SettingsSavedSnackbar.Show();
        }

        private void OnRequestSaveLaunchNotice(object? sender, EventArgs e)
        {
            SettingsSavedLaunchSnackbar.Show();
        }

        private async Task ShowAlreadyRunningSnackbarAsync()
        {
            await Task.Delay(225);
            if (!Dispatcher.HasShutdownStarted)
                Dispatcher.InvokeAsync(() => AlreadyRunningSnackbar?.Show());
        }

        #endregion
        #region ViewModel Events

        private async void OnRequestCloseWindow(object? sender, EventArgs e)
        {
            await Task.Yield();
            Close();
        }

        #endregion

        #region Window Events

        private void WpfUiWindow_Closing(object sender, CancelEventArgs e)
        {
            SaveTabsStructure();
            SaveWindowState();
        }

        private void WpfUiWindow_Closed(object sender, EventArgs e)
        {
            if (App.LaunchSettings.TestModeFlag.Active)
                LaunchHandler.LaunchRoblox(LaunchMode.Player);
            else
                App.SoftTerminate();
        }

        private void SaveWindowState()
        {
            _state.WidthUpdateV2 = Width;
            _state.HeightUpdateV2 = Height;
            _state.TopUpdateV2 = Top;
            _state.LeftUpdateV2 = Left;

            App.State.Save();
        }

        #endregion

        #region Navigation

        private void SaveNavigation(INavigation sender, RoutedNavigationEventArgs e)
        {
            App.State.Prop.LastPage = RootNavigation.SelectedPageIndex;
        }

        #endregion

        #region INavigationWindow Implementation

        public Frame GetFrame() => RootFrame;
        public INavigation GetNavigation() => RootNavigation;
        public bool Navigate(Type pageType) => RootNavigation.Navigate(pageType);
        public void SetPageService(IPageService pageService) => RootNavigation.PageService = pageService;
        public void ShowWindow() => Show();
        public void CloseWindow() => Close();

        #endregion

        public class TabItemViewModel
        {
            public string Title { get; set; } = "";
            public Page PageInstance { get; set; } = null!;
            public Dictionary<string, bool> Options { get; } = new();
            public override string ToString() => Title;
        }

        public class TabBlueprint
        {
            public string Title { get; set; } = "";
            public List<HeaderControlData> Headers { get; set; } = new();
            public List<OptionControlData> Options { get; set; } = new();
        }

        public struct SerializableThickness
        {
            public double Left;
            public double Top;
            public double Right;
            public double Bottom;

            public SerializableThickness(double left, double top, double right, double bottom)
            {
                Left = left;
                Top = top;
                Right = right;
                Bottom = bottom;
            }

            public SerializableThickness(Thickness thickness)
            {
                Left = thickness.Left;
                Top = thickness.Top;
                Right = thickness.Right;
                Bottom = thickness.Bottom;
            }

            public Thickness ToThickness() => new Thickness(Left, Top, Right, Bottom);
        }

        public class HeaderControlData
        {
            public string Type { get; set; } = "TextBox";
            public string Text { get; set; } = "";
            public double Width { get; set; }
            public double Height { get; set; }
            public SerializableThickness Margin { get; set; } = new SerializableThickness();
        }

        public class OptionControlData
        {
            public string Header { get; set; } = "";
            public string Description { get; set; } = "";
            public string ControlType { get; set; } = "ToggleSwitch";
            public bool IsChecked { get; set; }
            public SerializableThickness Margin { get; set; } = new SerializableThickness();
        }
    }
}