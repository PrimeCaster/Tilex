using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace Tilex
{
    public class WindowDropdownItem
    {
        public WindowInfo Info { get; set; }
        public string Label { get; set; }
        public bool IsPlaceholder { get; set; }

        public override string ToString()
        {
            return Label;
        }
    }

    public class MainWindow : Window
    {
        private const int HOTKEY_TOGGLE_PICKER = 9001;
        private const int HOTKEY_TOGGLE_DIVIDERS = 9002;
        private const uint VK_L = 0x4C;
        private const uint VK_D = 0x44;

        // PS5 Pearl-White Light Frosted Palette
        private static readonly Brush GlassSurface = MakeBrush("#CCFFFFFF");
        private static readonly Brush GlassTileBg = MakeBrush("#E6FFFFFF");
        private static readonly Brush GlassTileActive = MakeBrush("#FFFFFFFF");
        private static readonly Brush GlassCardBorder = MakeBrush("#DCE5F2");
        private static readonly Brush GlassPaneFill = MakeBrush("#DCE6F5");
        private static readonly Brush GlassPaneActive = MakeBrush("#0070FF");
        private static readonly Brush AccentBlue = MakeBrush("#0070FF");
        private static readonly Brush PsBlue = MakeBrush("#0060E6");
        private static readonly Brush TextPrimary = MakeBrush("#0F172A");
        private static readonly Brush TextMuted = MakeBrush("#64748B");
        private static readonly Brush BadgeRunning = MakeBrush("#10B981");
        private static readonly Brush BadgeRunningTint = MakeBrush("#ECFDF5");
        private static readonly Brush BadgeClosed = MakeBrush("#F59E0B");
        private static readonly Brush BadgeClosedTint = MakeBrush("#FFFBEB");
        private static readonly Brush BadgeEmpty = MakeBrush("#94A3B8");
        private static readonly Brush BadgeEmptyTint = MakeBrush("#F1F5F9");
        private static readonly Brush WhiteBrush = MakeBrush("#FFFFFF");

        private ResourceDictionary _theme;
        private PresetStoreData _store;
        private LayoutPreset _currentPreset;
        private List<WindowInfo> _openWindows = new List<WindowInfo>();
        private List<ManagedSlot> _activeManagedSlots = new List<ManagedSlot>();
        private Dictionary<LayoutMode, Border> _layoutCards = new Dictionary<LayoutMode, Border>();
        private Dictionary<LayoutMode, Grid> _layoutCardIcons = new Dictionary<LayoutMode, Grid>();
        private DividerOverlay _overlay = new DividerOverlay();
        private Forms.NotifyIcon _trayIcon;
        private bool _forceExit;
        private bool _suppressUiEvents;
        private CancellationTokenSource _launchCts;
        private System.Windows.Threading.DispatcherTimer _maximizeVerifyTimer;
        private List<WindowInfo> _pendingMaximizeTargets;

        // UI Controls
        private Border _shellBorder;
        private ComboBox _presetCombo;
        private TextBox _presetNameBox;
        private ComboBox _monitorCombo;
        private StackPanel _slotsPanel;
        private TextBlock _ratioLabel;
        private Slider _ratioXSlider;
        private Slider _ratioX2Slider;
        private Slider _ratioYSlider;
        private StackPanel _ratioX2Row;
        private StackPanel _ratioYRow;
        private CheckBox _autoLaunchCheck;
        private CheckBox _showDividersCheck;
        private CheckBox _keepTogetherCheck;
        private Button _toggleDividersBtn;
        private Button _applyBtn;
        private TextBlock _statusText;
        private Grid _miniPreviewGrid;

        public MainWindow()
        {
            _store = PresetStore.Load();
            _currentPreset = PickInitialPreset();
            _theme = Ps5Theme.GetDictionary();
            Resources.MergedDictionaries.Add(_theme);

            Title = "Tilex v0.9 — Window Layout Manager";
            Width = 1040;
            Height = 890;
            MinWidth = 880;
            MinHeight = 760;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            FontFamily = new FontFamily("Segoe UI");
            UseLayoutRounding = true;

            try
            {
                string icoPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\assets\tilex.ico");
                if (!File.Exists(icoPath))
                {
                    icoPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"assets\tilex.ico");
                }
                if (File.Exists(icoPath))
                {
                    System.Windows.Media.Imaging.BitmapImage bi = new System.Windows.Media.Imaging.BitmapImage(new Uri(System.IO.Path.GetFullPath(icoPath)));
                    Icon = bi;
                }
            }
            catch { }

            _overlay.OnRatiosChanged = OnOverlayRatiosChanged;
            _overlay.OnDragEnded = OnOverlayDragEnded;

            Content = BuildUi();
            SetupTrayIcon();

            SourceInitialized += OnSourceInitialized;
            Closing += OnWindowClosing;
            Closed += OnWindowClosed;

            RefreshWindowsList(false);
            PopulatePresetCombo();
            SyncControlsFromPreset();
        }

        private static Brush MakeBrush(string hex)
        {
            SolidColorBrush b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
            b.Freeze();
            return b;
        }

        private Style GetStyle(string key)
        {
            return (Style)_theme[key];
        }

        private static Brush BuildCosmicBackground()
        {
            LinearGradientBrush lg = new LinearGradientBrush();
            lg.StartPoint = new Point(0, 0);
            lg.EndPoint = new Point(1, 1);
            lg.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#F8FBFF"), 0.0));
            lg.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#EDF3FC"), 0.5));
            lg.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#E2EBF8"), 1.0));
            lg.Freeze();
            return lg;
        }

        private LayoutPreset PickInitialPreset()
        {
            if (_store.Presets.Count == 0)
            {
                _store = PresetStore.CreateDefaults();
            }
            for (int i = 0; i < _store.Presets.Count; i++)
            {
                if (string.Equals(_store.Presets[i].Name, _store.LastPresetName, StringComparison.OrdinalIgnoreCase))
                {
                    return _store.Presets[i].Clone();
                }
            }
            return _store.Presets[0].Clone();
        }

        private UIElement BuildUi()
        {
            // Outer transparent margin holds soft PS5 ambient window shadow
            Grid outerWrap = new Grid { Margin = new Thickness(18) };

            _shellBorder = new Border
            {
                CornerRadius = new CornerRadius(26),
                Background = BuildCosmicBackground(),
                BorderBrush = MakeBrush("#FFFFFF"),
                BorderThickness = new Thickness(1.5),
                ClipToBounds = true
            };
            _shellBorder.Effect = new DropShadowEffect
            {
                Color = (Color)ColorConverter.ConvertFromString("#1E3A5F"),
                BlurRadius = 26,
                ShadowDepth = 8,
                Opacity = 0.24
            };

            Grid shellContent = new Grid();

            // Soft PS5 pastel sky-blue & periwinkle ambient glows
            Canvas glowCanvas = new Canvas { IsHitTestVisible = false };
            Ellipse topGlow = new Ellipse { Width = 680, Height = 380, Opacity = 0.55 };
            RadialGradientBrush rg1 = new RadialGradientBrush();
            rg1.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#BAE6FD"), 0.0));
            rg1.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#00BAE6FD"), 1.0));
            topGlow.Fill = rg1;
            Canvas.SetLeft(topGlow, -150);
            Canvas.SetTop(topGlow, -170);
            glowCanvas.Children.Add(topGlow);

            Ellipse sideGlow = new Ellipse { Width = 580, Height = 440, Opacity = 0.45 };
            RadialGradientBrush rg2 = new RadialGradientBrush();
            rg2.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#C7D2FE"), 0.0));
            rg2.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#00C7D2FE"), 1.0));
            sideGlow.Fill = rg2;
            Canvas.SetLeft(sideGlow, 560);
            Canvas.SetTop(sideGlow, 370);
            glowCanvas.Children.Add(sideGlow);
            shellContent.Children.Add(glowCanvas);

            Grid root = new Grid { Margin = new Thickness(24, 18, 24, 20) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Custom Header / Drag Bar
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // PS5 Layout Tiles
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Body
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Footer pill bar

            // ===== CUSTOM DRAGGABLE HEADER (PS5 Top Bar) =====
            Grid header = new Grid { Margin = new Thickness(0, 0, 0, 18), Background = Brushes.Transparent };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { DragMove(); } catch { }
                }
            };

            StackPanel brandRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            // Crisp minimalist 2x2 rounded logo mark
            Border logoMark = new Border
            {
                Width = 38,
                Height = 38,
                CornerRadius = new CornerRadius(12),
                Background = WhiteBrush,
                BorderBrush = MakeBrush("#DCE5F2"),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 12, 0),
                Padding = new Thickness(7)
            };
            logoMark.Effect = new DropShadowEffect { Color = (Color)ColorConverter.ConvertFromString("#0070FF"), BlurRadius = 10, ShadowDepth = 2, Opacity = 0.14 };
            UniformGrid logoGrid = new UniformGrid { Rows = 2, Columns = 2 };
            logoGrid.Children.Add(new Border { CornerRadius = new CornerRadius(3), Background = MakeBrush("#0070FF"), Margin = new Thickness(1.5) });
            logoGrid.Children.Add(new Border { CornerRadius = new CornerRadius(3), Background = MakeBrush("#38BDF8"), Margin = new Thickness(1.5) });
            logoGrid.Children.Add(new Border { CornerRadius = new CornerRadius(3), Background = MakeBrush("#818CF8"), Margin = new Thickness(1.5) });
            logoGrid.Children.Add(new Border { CornerRadius = new CornerRadius(3), Background = MakeBrush("#34D399"), Margin = new Thickness(1.5) });
            logoMark.Child = logoGrid;
            brandRow.Children.Add(logoMark);

            StackPanel brandText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            StackPanel titleLine = new StackPanel { Orientation = Orientation.Horizontal };
            titleLine.Children.Add(new TextBlock
            {
                Text = "Tilex",
                FontSize = 23,
                FontWeight = FontWeights.Bold,
                Foreground = TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });
            Border verPill = new Border
            {
                Background = MakeBrush("#E0F2FE"),
                BorderBrush = MakeBrush("#BAE6FD"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(9, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            verPill.Child = new TextBlock { Text = "v0.9", FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = MakeBrush("#0369A1") };
            titleLine.Children.Add(verPill);
            brandText.Children.Add(titleLine);

            brandText.Children.Add(new TextBlock
            {
                Text = "Ctrl + Alt + L  Picker   •   Ctrl + Alt + D  Live Seams",
                FontSize = 11.5,
                Foreground = TextMuted,
                Margin = new Thickness(0, 1, 0, 0)
            });
            brandRow.Children.Add(brandText);
            Grid.SetColumn(brandRow, 0);
            header.Children.Add(brandRow);

            // Display selector pill
            StackPanel monPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
            monPanel.Children.Add(new TextBlock { Text = "Display", FontSize = 12, Foreground = TextMuted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            _monitorCombo = new ComboBox { Width = 200, Style = GetStyle("Ps5ComboBox") };
            Forms.Screen[] screens = Forms.Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
            {
                Forms.Screen sc = screens[i];
                string tag = sc.Primary ? "Primary" : "Monitor " + (i + 1);
                _monitorCombo.Items.Add(string.Format("{0}  ({1}×{2})", tag, sc.WorkingArea.Width, sc.WorkingArea.Height));
            }
            if (_store.MonitorIndex >= 0 && _store.MonitorIndex < _monitorCombo.Items.Count) _monitorCombo.SelectedIndex = _store.MonitorIndex;
            else if (_monitorCombo.Items.Count > 0) _monitorCombo.SelectedIndex = 0;
            _monitorCombo.SelectionChanged += delegate
            {
                if (_suppressUiEvents) return;
                _store.MonitorIndex = Math.Max(0, _monitorCombo.SelectedIndex);
                PresetStore.Save(_store);
                UpdateMiniPreview();
            };
            monPanel.Children.Add(_monitorCombo);
            Grid.SetColumn(monPanel, 1);
            header.Children.Add(monPanel);

            // Minimal circular window chrome buttons (- and X to tray)
            StackPanel chromeBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Button minBtn = new Button { Content = "—", Style = GetStyle("Ps5ChromeButton"), Margin = new Thickness(0, 0, 7, 0), ToolTip = "Minimize" };
            minBtn.Click += delegate { WindowState = WindowState.Minimized; };
            Button closeBtn = new Button { Content = "✕", Style = GetStyle("Ps5ChromeCloseButton"), ToolTip = "Minimize to Tray" };
            closeBtn.Click += delegate { Close(); };
            chromeBtns.Children.Add(minBtn);
            chromeBtns.Children.Add(closeBtn);
            Grid.SetColumn(chromeBtns, 2);
            header.Children.Add(chromeBtns);

            Grid.SetRow(header, 0);
            root.Children.Add(header);

            // ===== PS5 HOME SCREEN LAYOUT TILES =====
            StackPanel tilesSection = new StackPanel { Margin = new Thickness(0, 0, 0, 18) };
            tilesSection.Children.Add(new TextBlock
            {
                Text = "Split Layouts",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextMuted,
                Margin = new Thickness(4, 0, 0, 10)
            });

            UniformGrid cardsGrid = new UniformGrid { Columns = 6 };
            for (int i = 0; i < LayoutMeta.All.Length; i++)
            {
                LayoutMeta meta = LayoutMeta.All[i];
                Border card = BuildLayoutCard(meta);
                _layoutCards.Add(meta.Mode, card);
                cardsGrid.Children.Add(card);
            }
            tilesSection.Children.Add(cardsGrid);
            Grid.SetRow(tilesSection, 1);
            root.Children.Add(tilesSection);

            // ===== BODY (Zone Tiles Left + Presets & Proportions Right) =====
            Grid body = new Grid();
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.58, GridUnitType.Star) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });

            // Left: Glass Zone Cards Container
            Border slotsCard = MakeGlassCard(20, new Thickness(18));
            Grid slotsOuter = new Grid();
            slotsOuter.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            slotsOuter.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid slotsHdrRow = new Grid { Margin = new Thickness(2, 0, 2, 12) };
            slotsHdrRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            slotsHdrRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            slotsHdrRow.Children.Add(new TextBlock
            {
                Text = "Assigned Zones",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });
            Button refreshBtn = new Button { Content = "↻  Refresh", Style = GetStyle("Ps5GlassButton"), Padding = new Thickness(13, 5, 13, 5), FontSize = 11.5 };
            refreshBtn.Click += delegate { RefreshWindowsList(true); };
            Grid.SetColumn(refreshBtn, 1);
            slotsHdrRow.Children.Add(refreshBtn);
            Grid.SetRow(slotsHdrRow, 0);
            slotsOuter.Children.Add(slotsHdrRow);

            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(0, 0, 4, 0) };
            _slotsPanel = new StackPanel();
            sv.Content = _slotsPanel;
            Grid.SetRow(sv, 1);
            slotsOuter.Children.Add(sv);
            slotsCard.Child = slotsOuter;
            Grid.SetColumn(slotsCard, 0);
            body.Children.Add(slotsCard);

            // Right Column
            StackPanel rightCol = new StackPanel();

            // Presets Glass Card
            Border presetCard = MakeGlassCard(20, new Thickness(16, 13, 16, 13));
            presetCard.Margin = new Thickness(0, 0, 0, 12);
            StackPanel pStack = new StackPanel();
            pStack.Children.Add(new TextBlock { Text = "Presets", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = TextPrimary, Margin = new Thickness(0, 0, 0, 8) });

            _presetCombo = new ComboBox { Style = GetStyle("Ps5ComboBox"), Margin = new Thickness(0, 0, 0, 8) };
            _presetCombo.SelectionChanged += OnPresetSelected;
            pStack.Children.Add(_presetCombo);

            _presetNameBox = new TextBox { Height = 34, Style = GetStyle("Ps5TextBox"), Margin = new Thickness(0, 0, 0, 8), ToolTip = "Preset name" };
            pStack.Children.Add(_presetNameBox);

            UniformGrid pBtns = new UniformGrid { Columns = 2 };
            Button saveBtn = new Button { Content = "Save / Update", Style = GetStyle("Ps5GlassButton"), Margin = new Thickness(0, 0, 5, 0) };
            saveBtn.Click += delegate { SaveCurrentPreset(); };
            Button delBtn = new Button { Content = "Delete", Style = GetStyle("Ps5DangerButton"), Margin = new Thickness(5, 0, 0, 0) };
            delBtn.Click += delegate { DeleteSelectedPreset(); };
            pBtns.Children.Add(saveBtn);
            pBtns.Children.Add(delBtn);
            pStack.Children.Add(pBtns);
            presetCard.Child = pStack;
            rightCol.Children.Add(presetCard);

            // Split Proportions + Live Glass Preview
            Border ratioCard = MakeGlassCard(20, new Thickness(16, 13, 16, 13));
            StackPanel rStack = new StackPanel();
            Grid rHdrRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            rHdrRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            rHdrRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            rHdrRow.Children.Add(new TextBlock { Text = "Proportions", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = TextPrimary, VerticalAlignment = VerticalAlignment.Center });
            Button resetBtn = new Button { Content = "Reset Equal", Style = GetStyle("Ps5GlassButton"), Padding = new Thickness(11, 4, 11, 4), FontSize = 11 };
            resetBtn.Click += delegate { ResetRatiosEqual(); };
            Grid.SetColumn(resetBtn, 1);
            rHdrRow.Children.Add(resetBtn);
            rStack.Children.Add(rHdrRow);

            Border previewOuter = new Border
            {
                Height = 108,
                Background = MakeBrush("#EEF4FC"),
                BorderBrush = MakeBrush("#DCE5F2"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(6),
                Margin = new Thickness(0, 0, 0, 8)
            };
            _miniPreviewGrid = new Grid();
            previewOuter.Child = _miniPreviewGrid;
            rStack.Children.Add(previewOuter);

            _ratioLabel = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = AccentBlue, Margin = new Thickness(2, 0, 0, 8) };
            rStack.Children.Add(_ratioLabel);

            rStack.Children.Add(new TextBlock { Text = "Vertical split (X)", FontSize = 11.5, Foreground = TextMuted });
            _ratioXSlider = new Slider { Minimum = 15, Maximum = 85, TickFrequency = 1, IsSnapToTickEnabled = true, Style = GetStyle("Ps5Slider"), Margin = new Thickness(0, 2, 0, 6) };
            _ratioXSlider.ValueChanged += OnRatioSliderChanged;
            rStack.Children.Add(_ratioXSlider);

            _ratioX2Row = new StackPanel();
            _ratioX2Row.Children.Add(new TextBlock { Text = "Second column (X2)", FontSize = 11.5, Foreground = TextMuted });
            _ratioX2Slider = new Slider { Minimum = 30, Maximum = 90, TickFrequency = 1, IsSnapToTickEnabled = true, Style = GetStyle("Ps5Slider"), Margin = new Thickness(0, 2, 0, 6) };
            _ratioX2Slider.ValueChanged += OnRatioSliderChanged;
            _ratioX2Row.Children.Add(_ratioX2Slider);
            rStack.Children.Add(_ratioX2Row);

            _ratioYRow = new StackPanel();
            _ratioYRow.Children.Add(new TextBlock { Text = "Horizontal split (Y)", FontSize = 11.5, Foreground = TextMuted });
            _ratioYSlider = new Slider { Minimum = 15, Maximum = 85, TickFrequency = 1, IsSnapToTickEnabled = true, Style = GetStyle("Ps5Slider"), Margin = new Thickness(0, 2, 0, 2) };
            _ratioYSlider.ValueChanged += OnRatioSliderChanged;
            _ratioYRow.Children.Add(_ratioYSlider);
            rStack.Children.Add(_ratioYRow);

            ratioCard.Child = rStack;
            rightCol.Children.Add(ratioCard);

            Grid.SetColumn(rightCol, 2);
            body.Children.Add(rightCol);

            Grid.SetRow(body, 2);
            root.Children.Add(body);

            // ===== FLOATING FOOTER ACTION BAR =====
            Border footer = MakeGlassCard(20, new Thickness(18, 13, 18, 13));
            footer.Margin = new Thickness(0, 16, 0, 0);
            Grid fGrid = new Grid();
            fGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel fLeft = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            WrapPanel checks = new WrapPanel { Orientation = Orientation.Horizontal };

            _autoLaunchCheck = new CheckBox
            {
                Content = "Auto-launch missing",
                Style = GetStyle("Ps5ToggleSwitch"),
                Margin = new Thickness(0, 0, 18, 4)
            };
            _autoLaunchCheck.Checked += delegate { if (!_suppressUiEvents) _currentPreset.AutoLaunchMissing = true; };
            _autoLaunchCheck.Unchecked += delegate { if (!_suppressUiEvents) _currentPreset.AutoLaunchMissing = false; };

            _showDividersCheck = new CheckBox
            {
                Content = "Live seam dividers",
                Style = GetStyle("Ps5ToggleSwitch"),
                IsChecked = _store.ShowDividersAfterApply,
                Margin = new Thickness(0, 0, 18, 4)
            };
            _showDividersCheck.Checked += delegate
            {
                if (_suppressUiEvents) return;
                _store.ShowDividersAfterApply = true;
                PresetStore.Save(_store);
            };
            _showDividersCheck.Unchecked += delegate
            {
                if (_suppressUiEvents) return;
                _store.ShowDividersAfterApply = false;
                PresetStore.Save(_store);
            };

            _keepTogetherCheck = new CheckBox
            {
                Content = "Keep group on top",
                Style = GetStyle("Ps5ToggleSwitch"),
                IsChecked = _store.KeepGroupTogether,
                Margin = new Thickness(0, 0, 0, 4),
                ToolTip = "When returning from an unrelated app to any split window, lifts all split apps together."
            };
            _keepTogetherCheck.Checked += delegate
            {
                if (_suppressUiEvents) return;
                _store.KeepGroupTogether = true;
                _overlay.SetKeepGroupTogether(true);
                PresetStore.Save(_store);
            };
            _keepTogetherCheck.Unchecked += delegate
            {
                if (_suppressUiEvents) return;
                _store.KeepGroupTogether = false;
                _overlay.SetKeepGroupTogether(false);
                PresetStore.Save(_store);
            };

            checks.Children.Add(_autoLaunchCheck);
            checks.Children.Add(_showDividersCheck);
            checks.Children.Add(_keepTogetherCheck);
            fLeft.Children.Add(checks);

            _statusText = new TextBlock
            {
                Text = "Ready — pick a layout tile and press Apply Layout.",
                FontSize = 11.5,
                Foreground = TextMuted,
                Margin = new Thickness(2, 4, 0, 0)
            };
            fLeft.Children.Add(_statusText);
            Grid.SetColumn(fLeft, 0);
            fGrid.Children.Add(fLeft);

            StackPanel fRight = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            _toggleDividersBtn = new Button
            {
                Content = "Show Seams",
                Style = GetStyle("Ps5GlassButton"),
                Padding = new Thickness(16, 9, 16, 9),
                Margin = new Thickness(0, 0, 10, 0)
            };
            _toggleDividersBtn.Click += delegate { ToggleDividers(); };

            _applyBtn = new Button
            {
                Content = "Apply Layout",
                Style = GetStyle("Ps5PrimaryButton")
            };
            _applyBtn.Click += delegate { ApplyCurrentLayout(); };

            fRight.Children.Add(_toggleDividersBtn);
            fRight.Children.Add(_applyBtn);
            Grid.SetColumn(fRight, 1);
            fGrid.Children.Add(fRight);

            footer.Child = fGrid;
            Grid.SetRow(footer, 3);
            root.Children.Add(footer);

            shellContent.Children.Add(root);
            _shellBorder.Child = shellContent;
            outerWrap.Children.Add(_shellBorder);
            return outerWrap;
        }

        private static Border MakeGlassCard(double radius, Thickness padding)
        {
            Border b = new Border
            {
                Background = MakeBrush("#D6FFFFFF"),
                BorderBrush = MakeBrush("#DCE5F2"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(radius),
                Padding = padding
            };
            b.Effect = new DropShadowEffect
            {
                Color = (Color)ColorConverter.ConvertFromString("#1E3A5F"),
                BlurRadius = 18,
                ShadowDepth = 4,
                Opacity = 0.08
            };
            return b;
        }

        private Border BuildLayoutCard(LayoutMeta meta)
        {
            Border b = new Border
            {
                Background = MakeBrush("#D9FFFFFF"),
                BorderBrush = MakeBrush("#DCE5F2"),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(18),
                Padding = new Thickness(12, 13, 12, 11),
                Margin = new Thickness(5, 0, 5, 0),
                Cursor = Cursors.Hand,
                Tag = meta.Mode,
                ToolTip = meta.DisplayName
            };

            StackPanel sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            Grid iconGrid = new Grid { Width = 78, Height = 50, Margin = new Thickness(0, 0, 0, 9) };
            FillLayoutDiagram(iconGrid, meta.Mode, 0.5, 2.0 / 3.0, 0.5, false, false);
            _layoutCardIcons.Add(meta.Mode, iconGrid);
            sp.Children.Add(iconGrid);

            TextBlock lbl = new TextBlock
            {
                Text = meta.ShortLabel,
                FontWeight = FontWeights.SemiBold,
                FontSize = 12.5,
                Foreground = TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            sp.Children.Add(lbl);
            b.Child = sp;

            b.MouseEnter += delegate
            {
                if (_currentPreset.Mode != meta.Mode)
                {
                    b.BorderBrush = MakeBrush("#93C5FD");
                    b.Background = MakeBrush("#FFFFFF");
                }
            };
            b.MouseLeave += delegate
            {
                if (_currentPreset.Mode != meta.Mode)
                {
                    b.BorderBrush = MakeBrush("#DCE5F2");
                    b.Background = MakeBrush("#D9FFFFFF");
                }
            };
            b.MouseLeftButtonUp += delegate
            {
                _currentPreset.Mode = meta.Mode;
                _currentPreset.ResetRatiosEqual();
                _currentPreset.EnsureSlotCount();
                SyncControlsFromPreset();
                SetStatus("Selected layout: " + meta.DisplayName);
            };
            return b;
        }

        private void FillLayoutDiagram(Grid target, LayoutMode mode, double sx, double sx2, double sy, bool showLabels, bool activeCard)
        {
            target.Children.Clear();
            target.RowDefinitions.Clear();
            target.ColumnDefinitions.Clear();

            double lx = LayoutEngine.Clamp(sx, 0.15, 0.85);
            double ly = LayoutEngine.Clamp(sy, 0.15, 0.85);
            double lx2 = LayoutEngine.Clamp(sx2, lx + 0.12, 0.90);

            string[] names = LayoutMeta.Get(mode).SlotLabels;
            Brush fill = showLabels ? MakeBrush("#FFFFFF") : (activeCard ? MakeBrush("#DBEAFE") : GlassPaneFill);
            Brush stroke = showLabels ? MakeBrush("#CBD5E1") : (activeCard ? MakeBrush("#0070FF") : MakeBrush("#BACCE6"));
            double cr = showLabels ? 9 : 5;
            double mrg = showLabels ? 3 : 2;

            Action<int, int, int, int, int> addCell = delegate(int row, int col, int rowSpan, int colSpan, int slotIdx)
            {
                Border cell = new Border
                {
                    Background = fill,
                    BorderBrush = stroke,
                    BorderThickness = new Thickness(showLabels ? 1 : 0.6),
                    CornerRadius = new CornerRadius(cr),
                    Margin = new Thickness(mrg)
                };
                if (showLabels && slotIdx < names.Length)
                {
                    string proc = (_currentPreset.Slots != null && slotIdx < _currentPreset.Slots.Count) ? _currentPreset.Slots[slotIdx].ProcessName : "";
                    StackPanel info = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
                    info.Children.Add(new TextBlock { Text = names[slotIdx], FontSize = 9.5, Foreground = TextMuted, HorizontalAlignment = HorizontalAlignment.Center });
                    if (!string.IsNullOrWhiteSpace(proc))
                    {
                        info.Children.Add(new TextBlock { Text = proc, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = TextPrimary, HorizontalAlignment = HorizontalAlignment.Center });
                    }
                    cell.Child = info;
                }
                Grid.SetRow(cell, row);
                Grid.SetColumn(cell, col);
                Grid.SetRowSpan(cell, rowSpan);
                Grid.SetColumnSpan(cell, colSpan);
                target.Children.Add(cell);
            };

            switch (mode)
            {
                case LayoutMode.TwoVertical:
                    target.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(lx, GridUnitType.Star) });
                    target.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - lx, GridUnitType.Star) });
                    target.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                    addCell(0, 0, 1, 1, 0);
                    addCell(0, 1, 1, 1, 1);
                    break;

                case LayoutMode.TwoHorizontal:
                    target.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    target.RowDefinitions.Add(new RowDefinition { Height = new GridLength(ly, GridUnitType.Star) });
                    target.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1 - ly, GridUnitType.Star) });
                    addCell(0, 0, 1, 1, 0);
                    addCell(1, 0, 1, 1, 1);
                    break;

                case LayoutMode.ThreeLeftMain:
                    target.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(lx, GridUnitType.Star) });
                    target.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - lx, GridUnitType.Star) });
                    target.RowDefinitions.Add(new RowDefinition { Height = new GridLength(ly, GridUnitType.Star) });
                    target.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1 - ly, GridUnitType.Star) });
                    addCell(0, 0, 2, 1, 0);
                    addCell(0, 1, 1, 1, 1);
                    addCell(1, 1, 1, 1, 2);
                    break;

                case LayoutMode.ThreeTopMain:
                    target.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(lx, GridUnitType.Star) });
                    target.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - lx, GridUnitType.Star) });
                    target.RowDefinitions.Add(new RowDefinition { Height = new GridLength(ly, GridUnitType.Star) });
                    target.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1 - ly, GridUnitType.Star) });
                    addCell(0, 0, 1, 2, 0);
                    addCell(1, 0, 1, 1, 1);
                    addCell(1, 1, 1, 1, 2);
                    break;

                case LayoutMode.ThreeColumns:
                    target.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(lx, GridUnitType.Star) });
                    target.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.1, lx2 - lx), GridUnitType.Star) });
                    target.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.1, 1 - lx2), GridUnitType.Star) });
                    target.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                    addCell(0, 0, 1, 1, 0);
                    addCell(0, 1, 1, 1, 1);
                    addCell(0, 2, 1, 1, 2);
                    break;

                case LayoutMode.FourGrid:
                default:
                    target.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(lx, GridUnitType.Star) });
                    target.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - lx, GridUnitType.Star) });
                    target.RowDefinitions.Add(new RowDefinition { Height = new GridLength(ly, GridUnitType.Star) });
                    target.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1 - ly, GridUnitType.Star) });
                    addCell(0, 0, 1, 1, 0);
                    addCell(0, 1, 1, 1, 1);
                    addCell(1, 0, 1, 1, 2);
                    addCell(1, 1, 1, 1, 3);
                    break;
            }
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            HwndSource src = HwndSource.FromHwnd(hwnd);
            if (src != null)
            {
                src.AddHook(WndProc);
            }
            _overlay.SetOwnerWindow(hwnd);
            _overlay.SetKeepGroupTogether(_store.KeepGroupTogether);
            Win32.RegisterHotKey(hwnd, HOTKEY_TOGGLE_PICKER, Win32.MOD_CONTROL | Win32.MOD_ALT | Win32.MOD_NOREPEAT, VK_L);
            Win32.RegisterHotKey(hwnd, HOTKEY_TOGGLE_DIVIDERS, Win32.MOD_CONTROL | Win32.MOD_ALT | Win32.MOD_NOREPEAT, VK_D);
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == Win32.WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (id == HOTKEY_TOGGLE_PICKER)
                {
                    TogglePickerVisibility();
                    handled = true;
                }
                else if (id == HOTKEY_TOGGLE_DIVIDERS)
                {
                    ToggleDividers();
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        private void SetupTrayIcon()
        {
            _trayIcon = new Forms.NotifyIcon();
            _trayIcon.Text = "Tilex v0.9 — Window Layout Manager (Ctrl+Alt+L)";
            try
            {
                string icoPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\assets\tilex.ico");
                if (!File.Exists(icoPath)) icoPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"assets\tilex.ico");
                if (File.Exists(icoPath)) _trayIcon.Icon = new Drawing.Icon(System.IO.Path.GetFullPath(icoPath));
                else _trayIcon.Icon = Drawing.SystemIcons.Application;
            }
            catch
            {
                _trayIcon.Icon = Drawing.SystemIcons.Application;
            }

            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
            menu.Items.Add("Open Tilex  (Ctrl+Alt+L)", null, delegate { ShowPicker(); });
            menu.Items.Add("Apply Current Layout", null, delegate { Dispatcher.BeginInvoke(new Action(ApplyCurrentLayout)); });
            Forms.ToolStripItem maxItem = menu.Items.Add("Maximize All Split Apps", null, delegate { Dispatcher.BeginInvoke(new Action(MaximizeSplitApps)); });
            menu.Items.Add("Show / Hide Seam Dividers  (Ctrl+Alt+D)", null, delegate { Dispatcher.BeginInvoke(new Action(ToggleDividers)); });
            menu.Items.Add("Reset Equal Splits", null, delegate { Dispatcher.BeginInvoke(new Action(delegate { ResetRatiosEqual(); ApplyCurrentLayout(); })); });
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("Exit Tilex", null, delegate
            {
                _forceExit = true;
                Close();
            });
            menu.Opening += delegate
            {
                List<WindowInfo> targets = ResolveSplitTargets();
                if (targets.Count > 0)
                {
                    List<string> names = new List<string>();
                    for (int i = 0; i < targets.Count; i++)
                    {
                        names.Add(string.IsNullOrWhiteSpace(targets[i].ProcessName) ? "Window" : targets[i].ProcessName);
                    }
                    string joined = string.Join(", ", names.ToArray());
                    if (joined.Length > 48) joined = joined.Substring(0, 45) + "...";
                    maxItem.Text = string.Format("Maximize All Split Apps ({0}): {1}", targets.Count, joined);
                    maxItem.Enabled = true;
                }
                else
                {
                    maxItem.Text = "Maximize All Split Apps (none open)";
                    maxItem.Enabled = false;
                }
            };
            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.DoubleClick += delegate { ShowPicker(); };
            _trayIcon.Visible = true;
        }

        private void ShowPicker()
        {
            RefreshWindowsList(false);
            RebuildSlotControls();
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            Win32.SetForegroundWindow(new WindowInteropHelper(this).Handle);
        }

        private void TogglePickerVisibility()
        {
            if (IsVisible && WindowState != WindowState.Minimized && IsActive)
            {
                Hide();
            }
            else
            {
                ShowPicker();
            }
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_forceExit)
            {
                e.Cancel = true;
                Hide();
                SetStatus("Minimized to system tray. Press Ctrl+Alt+L to reopen.");
                return;
            }
            if (_launchCts != null) _launchCts.Cancel();
            if (_maximizeVerifyTimer != null) _maximizeVerifyTimer.Stop();
            _overlay.Dispose();
        }

        private void OnWindowClosed(object sender, EventArgs e)
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                Win32.UnregisterHotKey(hwnd, HOTKEY_TOGGLE_PICKER);
                Win32.UnregisterHotKey(hwnd, HOTKEY_TOGGLE_DIVIDERS);
            }
            catch { }

            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
        }

        private void PopulatePresetCombo()
        {
            _suppressUiEvents = true;
            _presetCombo.Items.Clear();
            int sel = 0;
            for (int i = 0; i < _store.Presets.Count; i++)
            {
                _presetCombo.Items.Add(_store.Presets[i].Name);
                if (string.Equals(_store.Presets[i].Name, _currentPreset.Name, StringComparison.OrdinalIgnoreCase))
                {
                    sel = i;
                }
            }
            if (_presetCombo.Items.Count > 0) _presetCombo.SelectedIndex = sel;
            _suppressUiEvents = false;
        }

        private void OnPresetSelected(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressUiEvents) return;
            int idx = _presetCombo.SelectedIndex;
            if (idx < 0 || idx >= _store.Presets.Count) return;
            _currentPreset = _store.Presets[idx].Clone();
            _store.LastPresetName = _currentPreset.Name;
            PresetStore.Save(_store);
            SyncControlsFromPreset();
            SetStatus("Loaded preset: " + _currentPreset.Name);
        }

        private void SaveCurrentPreset()
        {
            string name = _presetNameBox.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                SetStatus("Enter a preset name before saving.");
                return;
            }
            _currentPreset.Name = name;
            _currentPreset.EnsureSlotCount();

            int found = -1;
            for (int i = 0; i < _store.Presets.Count; i++)
            {
                if (string.Equals(_store.Presets[i].Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    found = i;
                    break;
                }
            }
            if (found >= 0) _store.Presets[found] = _currentPreset.Clone();
            else _store.Presets.Add(_currentPreset.Clone());

            _store.LastPresetName = name;
            PresetStore.Save(_store);
            PopulatePresetCombo();
            SetStatus("Saved preset '" + name + "' to presets.json.");
        }

        private void DeleteSelectedPreset()
        {
            if (_store.Presets.Count <= 1)
            {
                SetStatus("Keep at least one preset.");
                return;
            }
            int idx = _presetCombo.SelectedIndex;
            if (idx < 0 || idx >= _store.Presets.Count) return;
            string removed = _store.Presets[idx].Name;
            _store.Presets.RemoveAt(idx);
            _currentPreset = _store.Presets[0].Clone();
            _store.LastPresetName = _currentPreset.Name;
            PresetStore.Save(_store);
            PopulatePresetCombo();
            SyncControlsFromPreset();
            SetStatus("Deleted preset '" + removed + "'.");
        }

        private void RefreshWindowsList(bool rebuildSlots)
        {
            int selfPid = Process.GetCurrentProcess().Id;
            _openWindows = Win32.GetOpenWindows(selfPid);
            if (rebuildSlots)
            {
                RebuildSlotControls();
                SetStatus(string.Format("Found {0} open window(s).", _openWindows.Count));
            }
        }

        private void SyncControlsFromPreset()
        {
            _suppressUiEvents = true;
            _currentPreset.EnsureSlotCount();
            _presetNameBox.Text = _currentPreset.Name;
            _autoLaunchCheck.IsChecked = _currentPreset.AutoLaunchMissing;

            // Signature PS5 luminous PlayStation-Blue focus halo on light pearl selected tile
            foreach (KeyValuePair<LayoutMode, Border> kv in _layoutCards)
            {
                bool active = (kv.Key == _currentPreset.Mode);
                if (active)
                {
                    kv.Value.BorderBrush = AccentBlue;
                    kv.Value.BorderThickness = new Thickness(2.2);
                    kv.Value.Background = WhiteBrush;
                    kv.Value.Effect = new DropShadowEffect
                    {
                        Color = (Color)ColorConverter.ConvertFromString("#38BDF8"),
                        BlurRadius = 18,
                        ShadowDepth = 4,
                        Opacity = 0.34
                    };
                }
                else
                {
                    kv.Value.BorderBrush = MakeBrush("#DCE5F2");
                    kv.Value.BorderThickness = new Thickness(1.5);
                    kv.Value.Background = MakeBrush("#D9FFFFFF");
                    kv.Value.Effect = null;
                }
                if (_layoutCardIcons.ContainsKey(kv.Key))
                {
                    FillLayoutDiagram(_layoutCardIcons[kv.Key], kv.Key, 0.5, 2.0 / 3.0, 0.5, false, active);
                }
            }

            _ratioXSlider.Value = Math.Round(_currentPreset.SplitX * 100.0);
            _ratioX2Slider.Value = Math.Round(_currentPreset.SplitX2 * 100.0);
            _ratioYSlider.Value = Math.Round(_currentPreset.SplitY * 100.0);

            _ratioXSlider.IsEnabled = (_currentPreset.Mode != LayoutMode.TwoHorizontal);
            _ratioX2Row.Visibility = (_currentPreset.Mode == LayoutMode.ThreeColumns) ? Visibility.Visible : Visibility.Collapsed;
            _ratioYRow.Visibility = (_currentPreset.Mode == LayoutMode.TwoVertical || _currentPreset.Mode == LayoutMode.ThreeColumns)
                ? Visibility.Collapsed : Visibility.Visible;

            _suppressUiEvents = false;
            RebuildSlotControls();
            UpdateMiniPreview();
        }

        private void RebuildSlotControls()
        {
            _slotsPanel.Children.Clear();
            LayoutMeta meta = LayoutMeta.Get(_currentPreset.Mode);
            _currentPreset.EnsureSlotCount();
            HashSet<IntPtr> used = new HashSet<IntPtr>();

            for (int i = 0; i < meta.SlotCount; i++)
            {
                int slotIndex = i;
                SlotConfig sc = _currentPreset.Slots[slotIndex];
                WindowInfo matched = LayoutEngine.FindMatchingWindow(sc, _openWindows, used);
                if (matched != null) used.Add(matched.Handle);

                Border card = new Border
                {
                    Background = MakeBrush("#F2FFFFFF"),
                    BorderBrush = MakeBrush("#DCE5F2"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(16),
                    Padding = new Thickness(14, 12, 14, 12),
                    Margin = new Thickness(0, 0, 0, 10)
                };
                StackPanel sp = new StackPanel();

                // Row 1: Slot label + modern glowing status dot pill
                Grid topRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                topRow.Children.Add(new TextBlock
                {
                    Text = string.Format("Zone {0}   •   {1}", slotIndex + 1, meta.SlotLabels[slotIndex]),
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 13,
                    Foreground = TextPrimary,
                    VerticalAlignment = VerticalAlignment.Center
                });

                Border badge = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(9, 3, 9, 3), BorderThickness = new Thickness(1) };
                StackPanel badgeSp = new StackPanel { Orientation = Orientation.Horizontal };
                Ellipse dot = new Ellipse { Width = 6, Height = 6, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
                TextBlock badgeTxt = new TextBlock { FontSize = 10, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
                badgeSp.Children.Add(dot);
                badgeSp.Children.Add(badgeTxt);
                badge.Child = badgeSp;

                if (matched != null)
                {
                    badge.Background = BadgeRunningTint;
                    badge.BorderBrush = MakeBrush("#A7F3D0");
                    dot.Fill = BadgeRunning;
                    badgeTxt.Foreground = MakeBrush("#047857");
                    badgeTxt.Text = "RUNNING";
                }
                else if (!string.IsNullOrWhiteSpace(sc.ProcessName))
                {
                    badge.Background = BadgeClosedTint;
                    badge.BorderBrush = MakeBrush("#FDE68A");
                    dot.Fill = BadgeClosed;
                    badgeTxt.Foreground = MakeBrush("#B45309");
                    badgeTxt.Text = File.Exists(sc.ExecutablePath) ? "READY" : "CLOSED";
                }
                else
                {
                    badge.Background = BadgeEmptyTint;
                    badge.BorderBrush = MakeBrush("#CBD5E1");
                    dot.Fill = BadgeEmpty;
                    badgeTxt.Foreground = TextMuted;
                    badgeTxt.Text = "EMPTY";
                }
                Grid.SetColumn(badge, 1);
                topRow.Children.Add(badge);
                sp.Children.Add(topRow);

                // Row 2: PS5 Dark Glass ComboBox
                ComboBox cb = new ComboBox { Style = GetStyle("Ps5ComboBox"), Margin = new Thickness(0, 0, 0, 8) };
                WindowDropdownItem noneItem = new WindowDropdownItem { Info = null, Label = "(None)", IsPlaceholder = true };
                cb.Items.Add(noneItem);

                int selectedIdx = 0;
                if (matched == null && !string.IsNullOrWhiteSpace(sc.ProcessName))
                {
                    WindowDropdownItem savedItem = new WindowDropdownItem
                    {
                        Info = null,
                        Label = string.Format("[Saved] {0} (not open)", sc.ProcessName),
                        IsPlaceholder = true
                    };
                    cb.Items.Add(savedItem);
                    selectedIdx = 1;
                }

                for (int w = 0; w < _openWindows.Count; w++)
                {
                    WindowInfo wi = _openWindows[w];
                    WindowDropdownItem item = new WindowDropdownItem { Info = wi, Label = wi.DisplayText, IsPlaceholder = false };
                    cb.Items.Add(item);
                    if (matched != null && wi.Handle == matched.Handle)
                    {
                        selectedIdx = cb.Items.Count - 1;
                    }
                }
                cb.SelectedIndex = selectedIdx;

                // Row 3: Optional exe path pill + Browse pill
                Grid exeRow = new Grid();
                exeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                exeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                TextBox exeBox = new TextBox
                {
                    Text = sc.ExecutablePath ?? "",
                    Height = 32,
                    Style = GetStyle("Ps5TextBox"),
                    FontSize = 11.2,
                    Foreground = TextMuted,
                    ToolTip = "Optional executable path for Auto-Launch if this app isn't open"
                };
                exeBox.TextChanged += delegate
                {
                    _currentPreset.Slots[slotIndex].ExecutablePath = exeBox.Text.Trim();
                    if (string.IsNullOrWhiteSpace(_currentPreset.Slots[slotIndex].ProcessName) && File.Exists(exeBox.Text.Trim()))
                    {
                        _currentPreset.Slots[slotIndex].ProcessName = System.IO.Path.GetFileNameWithoutExtension(exeBox.Text.Trim());
                    }
                };
                Button browseBtn = new Button
                {
                    Content = "Browse",
                    Style = GetStyle("Ps5GlassButton"),
                    Padding = new Thickness(13, 5, 13, 5),
                    Margin = new Thickness(8, 0, 0, 0),
                    FontSize = 11.2
                };
                browseBtn.Click += delegate
                {
                    Forms.OpenFileDialog dlg = new Forms.OpenFileDialog();
                    dlg.Filter = "Programs (*.exe)|*.exe|All files (*.*)|*.*";
                    if (dlg.ShowDialog() == Forms.DialogResult.OK)
                    {
                        exeBox.Text = dlg.FileName;
                        _currentPreset.Slots[slotIndex].ExecutablePath = dlg.FileName;
                        _currentPreset.Slots[slotIndex].ProcessName = System.IO.Path.GetFileNameWithoutExtension(dlg.FileName);
                        RebuildSlotControls();
                        UpdateMiniPreview();
                    }
                };
                Grid.SetColumn(exeBox, 0);
                Grid.SetColumn(browseBtn, 1);
                exeRow.Children.Add(exeBox);
                exeRow.Children.Add(browseBtn);

                cb.SelectionChanged += delegate
                {
                    WindowDropdownItem picked = cb.SelectedItem as WindowDropdownItem;
                    if (picked == null) return;
                    if (picked.Info != null)
                    {
                        _currentPreset.Slots[slotIndex].ProcessName = picked.Info.ProcessName;
                        if (!string.IsNullOrWhiteSpace(picked.Info.ExecutablePath))
                        {
                            _currentPreset.Slots[slotIndex].ExecutablePath = picked.Info.ExecutablePath;
                            exeBox.Text = picked.Info.ExecutablePath;
                        }
                        badge.Background = BadgeRunningTint;
                        badge.BorderBrush = MakeBrush("#A7F3D0");
                        dot.Fill = BadgeRunning;
                        badgeTxt.Foreground = MakeBrush("#047857");
                        badgeTxt.Text = "RUNNING";
                    }
                    else if (picked.Label == "(None)")
                    {
                        _currentPreset.Slots[slotIndex].ProcessName = "";
                        _currentPreset.Slots[slotIndex].ExecutablePath = "";
                        exeBox.Text = "";
                        badge.Background = BadgeEmptyTint;
                        badge.BorderBrush = MakeBrush("#CBD5E1");
                        dot.Fill = BadgeEmpty;
                        badgeTxt.Foreground = TextMuted;
                        badgeTxt.Text = "EMPTY";
                    }
                    UpdateMiniPreview();
                };

                sp.Children.Add(cb);
                sp.Children.Add(exeRow);
                card.Child = sp;
                _slotsPanel.Children.Add(card);
            }
        }

        private void OnRatioSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_suppressUiEvents) return;
            _currentPreset.SplitX = LayoutEngine.Clamp(_ratioXSlider.Value / 100.0, LayoutEngine.MinRatio, LayoutEngine.MaxRatio);
            double x2 = LayoutEngine.Clamp(_ratioX2Slider.Value / 100.0, _currentPreset.SplitX + 0.12, 0.90);
            _currentPreset.SplitX2 = x2;
            _currentPreset.SplitY = LayoutEngine.Clamp(_ratioYSlider.Value / 100.0, LayoutEngine.MinRatio, LayoutEngine.MaxRatio);

            UpdateMiniPreview();

            if (_overlay.IsVisible)
            {
                _overlay.UpdateRatiosOnly(_currentPreset.SplitX, _currentPreset.SplitX2, _currentPreset.SplitY);
                ApplyHandlesOnlyFast();
            }
        }

        private void ResetRatiosEqual()
        {
            _currentPreset.ResetRatiosEqual();
            _suppressUiEvents = true;
            _ratioXSlider.Value = Math.Round(_currentPreset.SplitX * 100.0);
            _ratioX2Slider.Value = Math.Round(_currentPreset.SplitX2 * 100.0);
            _ratioYSlider.Value = Math.Round(_currentPreset.SplitY * 100.0);
            _suppressUiEvents = false;
            UpdateMiniPreview();

            if (_overlay.IsVisible)
            {
                _overlay.UpdateRatiosOnly(_currentPreset.SplitX, _currentPreset.SplitX2, _currentPreset.SplitY);
                ApplyHandlesOnlyFast();
            }
            SetStatus("Reset split ratios to equal.");
        }

        private void UpdateMiniPreview()
        {
            FillLayoutDiagram(_miniPreviewGrid, _currentPreset.Mode, _currentPreset.SplitX, _currentPreset.SplitX2, _currentPreset.SplitY, true, false);
            int px = (int)Math.Round(_currentPreset.SplitX * 100);
            int py = (int)Math.Round(_currentPreset.SplitY * 100);
            if (_currentPreset.Mode == LayoutMode.ThreeColumns)
            {
                int px2 = (int)Math.Round(_currentPreset.SplitX2 * 100);
                _ratioLabel.Text = string.Format("Cols: {0}%  |  {1}%  |  {2}%", px, px2 - px, 100 - px2);
            }
            else if (_currentPreset.Mode == LayoutMode.TwoVertical)
            {
                _ratioLabel.Text = string.Format("Left {0}%   •   Right {1}%", px, 100 - px);
            }
            else if (_currentPreset.Mode == LayoutMode.TwoHorizontal)
            {
                _ratioLabel.Text = string.Format("Top {0}%   •   Bottom {1}%", py, 100 - py);
            }
            else
            {
                _ratioLabel.Text = string.Format("X  {0}% / {1}%     •     Y  {2}% / {3}%", px, 100 - px, py, 100 - py);
            }
        }

        private void OnOverlayRatiosChanged(double sx, double sx2, double sy)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                _suppressUiEvents = true;
                _currentPreset.SplitX = sx;
                _currentPreset.SplitX2 = sx2;
                _currentPreset.SplitY = sy;
                _ratioXSlider.Value = Math.Round(sx * 100.0);
                _ratioX2Slider.Value = Math.Round(sx2 * 100.0);
                _ratioYSlider.Value = Math.Round(sy * 100.0);
                _suppressUiEvents = false;
                UpdateMiniPreview();
            }));
        }

        private void OnOverlayDragEnded()
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                SetStatus(string.Format("Resized live — {0}  (click Save / Update to persist)", _ratioLabel.Text));
            }));
        }

        private void ApplyHandlesOnlyFast()
        {
            PixelRect wa = LayoutEngine.GetWorkingArea(_store.MonitorIndex);
            List<PixelRect> rects = LayoutEngine.ComputeSlotRects(_currentPreset.Mode, wa, _currentPreset.SplitX, _currentPreset.SplitX2, _currentPreset.SplitY, _currentPreset.GapPixels);
            for (int i = 0; i < _activeManagedSlots.Count; i++)
            {
                ManagedSlot ms = _activeManagedSlots[i];
                if (ms.Index >= 0 && ms.Index < rects.Count && Win32.IsWindow(ms.Handle))
                {
                    Win32.PlaceWindowFast(ms.Handle, rects[ms.Index], ms.PadLeft, ms.PadTop, ms.PadRight, ms.PadBottom);
                }
            }
        }

        private List<WindowInfo> ResolveSplitTargets()
        {
            List<WindowInfo> result = new List<WindowInfo>();
            HashSet<IntPtr> seen = new HashSet<IntPtr>();
            int selfPid = Process.GetCurrentProcess().Id;
            List<WindowInfo> live = Win32.GetOpenWindows(selfPid);

            for (int i = 0; i < _activeManagedSlots.Count; i++)
            {
                ManagedSlot ms = _activeManagedSlots[i];
                if (ms.Handle != IntPtr.Zero && Win32.IsWindow(ms.Handle) && seen.Add(ms.Handle))
                {
                    WindowInfo exact = null;
                    for (int k = 0; k < live.Count; k++)
                    {
                        if (live[k].Handle == ms.Handle) { exact = live[k]; break; }
                    }
                    if (exact == null)
                    {
                        exact = new WindowInfo { Handle = ms.Handle, ProcessName = ms.ProcessName ?? "", Title = ms.Label ?? "" };
                    }
                    result.Add(exact);
                }
                else if (!string.IsNullOrWhiteSpace(ms.ProcessName))
                {
                    SlotConfig tmp = new SlotConfig { ProcessName = ms.ProcessName };
                    WindowInfo wi = LayoutEngine.FindMatchingWindow(tmp, live, seen);
                    if (wi != null && seen.Add(wi.Handle))
                    {
                        ms.Handle = wi.Handle;
                        result.Add(wi);
                    }
                }
            }

            if (result.Count == 0 && _store.LastAppliedSlots != null && _store.LastAppliedSlots.Count > 0)
            {
                for (int i = 0; i < _store.LastAppliedSlots.Count; i++)
                {
                    WindowInfo wi = LayoutEngine.FindMatchingWindow(_store.LastAppliedSlots[i], live, seen);
                    if (wi != null && seen.Add(wi.Handle))
                    {
                        result.Add(wi);
                    }
                }
            }

            if (result.Count == 0)
            {
                LayoutMeta meta = LayoutMeta.Get(_currentPreset.Mode);
                _currentPreset.EnsureSlotCount();
                for (int i = 0; i < meta.SlotCount; i++)
                {
                    WindowInfo wi = LayoutEngine.FindMatchingWindow(_currentPreset.Slots[i], live, seen);
                    if (wi != null && seen.Add(wi.Handle))
                    {
                        result.Add(wi);
                    }
                }
            }

            return result;
        }

        private void MaximizeSplitApps()
        {
            if (_maximizeVerifyTimer != null)
            {
                _maximizeVerifyTimer.Stop();
                _maximizeVerifyTimer = null;
            }

            List<WindowInfo> targets = ResolveSplitTargets();
            if (targets.Count == 0)
            {
                SetStatus("No open split apps found to maximize.");
                if (_trayIcon != null) _trayIcon.ShowBalloonTip(2500, "Tilex", "No open split apps found to maximize.", Forms.ToolTipIcon.Warning);
                return;
            }

            if (_overlay.IsVisible)
            {
                _overlay.Hide();
                _toggleDividersBtn.Content = "Show Seams";
            }

            List<IntPtr> initialMaxHandles = new List<IntPtr>();
            for (int i = 0; i < targets.Count; i++)
            {
                WindowInfo w = targets[i];
                if (Win32.MaximizeWindow(w.Handle))
                {
                    initialMaxHandles.Add(w.Handle);
                }
            }
            if (initialMaxHandles.Count > 0)
            {
                Win32.BringGroupToFront(initialMaxHandles);
            }

            _pendingMaximizeTargets = targets;
            _maximizeVerifyTimer = new System.Windows.Threading.DispatcherTimer();
            _maximizeVerifyTimer.Interval = TimeSpan.FromMilliseconds(100);
            _maximizeVerifyTimer.Tick += delegate
            {
                if (_maximizeVerifyTimer != null)
                {
                    _maximizeVerifyTimer.Stop();
                    _maximizeVerifyTimer = null;
                }
                VerifyAndRetryMaximize();
            };
            _maximizeVerifyTimer.Start();
            SetStatus(string.Format("Maximizing {0} split app(s)... verifying in 100 ms.", targets.Count));
        }

        private void VerifyAndRetryMaximize()
        {
            List<WindowInfo> targets = _pendingMaximizeTargets;
            _pendingMaximizeTargets = null;
            if (targets == null || targets.Count == 0) return;

            int selfPid = Process.GetCurrentProcess().Id;
            List<WindowInfo> live = Win32.GetOpenWindows(selfPid);
            HashSet<IntPtr> usedHandles = new HashSet<IntPtr>();

            List<string> okNames = new List<string>();
            List<string> retriedNames = new List<string>();
            List<string> failNames = new List<string>();
            List<IntPtr> finalHandles = new List<IntPtr>();

            for (int i = 0; i < targets.Count; i++)
            {
                WindowInfo w = targets[i];
                IntPtr h = w.Handle;
                if (h == IntPtr.Zero || !Win32.IsWindow(h))
                {
                    SlotConfig tmp = new SlotConfig { ProcessName = w.ProcessName, TitleContains = "" };
                    WindowInfo rematch = LayoutEngine.FindMatchingWindow(tmp, live, usedHandles);
                    if (rematch != null)
                    {
                        h = rematch.Handle;
                        w = rematch;
                    }
                    else
                    {
                        failNames.Add(string.IsNullOrWhiteSpace(w.ProcessName) ? "Window" : w.ProcessName);
                        continue;
                    }
                }
                usedHandles.Add(h);
                string label = string.IsNullOrWhiteSpace(w.ProcessName) ? "Window" : w.ProcessName;

                bool isMax = !Win32.IsIconic(h) && Win32.IsZoomed(h);
                if (!isMax)
                {
                    isMax = Win32.MaximizeWindow(h) && !Win32.IsIconic(h) && Win32.IsZoomed(h);
                    if (isMax) retriedNames.Add(label);
                }

                if (isMax)
                {
                    okNames.Add(label);
                    finalHandles.Add(h);
                }
                else
                {
                    failNames.Add(label);
                }
            }

            if (finalHandles.Count > 0)
            {
                Win32.BringGroupToFront(finalHandles);
            }

            string summary;
            if (failNames.Count == 0)
            {
                string retryNote = retriedNames.Count > 0
                    ? string.Format(" (retried: {0})", string.Join(", ", retriedNames.ToArray()))
                    : "";
                summary = string.Format("Maximized {0} split app(s): {1}{2}.",
                    okNames.Count, string.Join(", ", okNames.ToArray()), retryNote);
                SetStatus(summary + " Use Apply Layout to re-tile.");
                if (_trayIcon != null) _trayIcon.ShowBalloonTip(2500, "Tilex", summary, Forms.ToolTipIcon.Info);
            }
            else
            {
                summary = string.Format("Maximized: {0}. Could not maximize after retry: {1}.",
                    okNames.Count > 0 ? string.Join(", ", okNames.ToArray()) : "none",
                    string.Join(", ", failNames.ToArray()));
                SetStatus(summary);
                if (_trayIcon != null) _trayIcon.ShowBalloonTip(3500, "Tilex", summary, Forms.ToolTipIcon.Warning);
            }
        }

        private void ToggleDividers()
        {
            if (_overlay.IsVisible)
            {
                _overlay.Hide();
                _toggleDividersBtn.Content = "Show Seams";
                SetStatus("Live seam dividers hidden.");
            }
            else
            {
                PixelRect wa = LayoutEngine.GetWorkingArea(_store.MonitorIndex);
                _overlay.Configure(_currentPreset.Mode, wa, _currentPreset.SplitX, _currentPreset.SplitX2, _currentPreset.SplitY, _currentPreset.GapPixels, _activeManagedSlots);
                _overlay.Show();
                _toggleDividersBtn.Content = "Hide Seams";
                SetStatus("Live seams enabled — visible only when focused on your split windows or Tilex.");
            }
        }

        private void ApplyCurrentLayout()
        {
            if (_launchCts != null)
            {
                _launchCts.Cancel();
                _launchCts = null;
            }

            RefreshWindowsList(false);
            LayoutMeta meta = LayoutMeta.Get(_currentPreset.Mode);
            _currentPreset.EnsureSlotCount();
            PixelRect wa = LayoutEngine.GetWorkingArea(_store.MonitorIndex);
            List<PixelRect> rects = LayoutEngine.ComputeSlotRects(_currentPreset.Mode, wa, _currentPreset.SplitX, _currentPreset.SplitX2, _currentPreset.SplitY, _currentPreset.GapPixels);

            _activeManagedSlots = new List<ManagedSlot>();
            HashSet<IntPtr> used = new HashSet<IntPtr>();
            List<KeyValuePair<int, SlotConfig>> missingToLaunch = new List<KeyValuePair<int, SlotConfig>>();

            int tiledCount = 0;
            for (int i = 0; i < meta.SlotCount; i++)
            {
                SlotConfig sc = _currentPreset.Slots[i];
                if (string.IsNullOrWhiteSpace(sc.ProcessName)) continue;

                WindowInfo wi = LayoutEngine.FindMatchingWindow(sc, _openWindows, used);
                if (wi != null)
                {
                    used.Add(wi.Handle);
                    Win32.PlaceWindowExact(wi.Handle, rects[i], true);
                    int l, t, r, b;
                    Win32.GetFramePadding(wi.Handle, out l, out t, out r, out b);
                    ManagedSlot ms = new ManagedSlot
                    {
                        Index = i,
                        Handle = wi.Handle,
                        Label = sc.Label,
                        ProcessName = wi.ProcessName,
                        PadLeft = l, PadTop = t, PadRight = r, PadBottom = b
                    };
                    _activeManagedSlots.Add(ms);
                    tiledCount++;
                }
                else if (_currentPreset.AutoLaunchMissing && !string.IsNullOrWhiteSpace(sc.ExecutablePath))
                {
                    missingToLaunch.Add(new KeyValuePair<int, SlotConfig>(i, sc.Clone()));
                }
            }

            IntPtr selfHwnd = new WindowInteropHelper(this).Handle;
            Win32.SendWindowToBack(selfHwnd);
            List<IntPtr> tiledHandles = new List<IntPtr>();
            for (int i = 0; i < _activeManagedSlots.Count; i++)
            {
                tiledHandles.Add(_activeManagedSlots[i].Handle);
            }
            Win32.BringGroupToFront(tiledHandles);
            _overlay.NotifyGroupJustRaised();

            if (_showDividersCheck.IsChecked == true)
            {
                _overlay.Configure(_currentPreset.Mode, wa, _currentPreset.SplitX, _currentPreset.SplitX2, _currentPreset.SplitY, _currentPreset.GapPixels, _activeManagedSlots);
                _overlay.Show();
                _toggleDividersBtn.Content = "Hide Seams";
            }

            _store.LastAppliedSlots = new List<SlotConfig>();
            for (int i = 0; i < meta.SlotCount; i++)
            {
                if (!string.IsNullOrWhiteSpace(_currentPreset.Slots[i].ProcessName))
                {
                    _store.LastAppliedSlots.Add(_currentPreset.Slots[i].Clone());
                }
            }
            PresetStore.Save(_store);

            if (missingToLaunch.Count > 0)
            {
                _launchCts = new CancellationTokenSource();
                CancellationToken token = _launchCts.Token;
                SetStatus(string.Format("Tiled {0} open window(s). Launching {1} missing app(s)...", tiledCount, missingToLaunch.Count));
                LaunchAndTileMissingAsync(missingToLaunch, wa, token);
            }
            else
            {
                RebuildSlotControls();
                SetStatus(string.Format("Tiled {0} window(s) into {1}.", tiledCount, meta.DisplayName));
            }
        }

        private void LaunchAndTileMissingAsync(List<KeyValuePair<int, SlotConfig>> missing, PixelRect wa, CancellationToken token)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<KeyValuePair<int, SlotConfig>> pending = new List<KeyValuePair<int, SlotConfig>>();
                for (int i = 0; i < missing.Count; i++)
                {
                    string err;
                    bool ok = Win32.LaunchExecutable(missing[i].Value.ExecutablePath, missing[i].Value.Arguments, out err);
                    if (ok) pending.Add(missing[i]);
                }

                int selfPid = Process.GetCurrentProcess().Id;
                DateTime deadline = DateTime.UtcNow.AddSeconds(60);
                while (pending.Count > 0 && DateTime.UtcNow < deadline && !token.IsCancellationRequested)
                {
                    Thread.Sleep(700);
                    List<WindowInfo> wins = Win32.GetOpenWindows(selfPid);
                    HashSet<IntPtr> used = new HashSet<IntPtr>();
                    for (int m = 0; m < _activeManagedSlots.Count; m++) used.Add(_activeManagedSlots[m].Handle);

                    List<KeyValuePair<int, SlotConfig>> stillPending = new List<KeyValuePair<int, SlotConfig>>();
                    for (int i = 0; i < pending.Count; i++)
                    {
                        KeyValuePair<int, SlotConfig> pair = pending[i];
                        WindowInfo wi = LayoutEngine.FindMatchingWindow(pair.Value, wins, used);
                        if (wi != null)
                        {
                            used.Add(wi.Handle);
                            int slotIdx = pair.Key;
                            WindowInfo capturedWin = wi;
                            Dispatcher.BeginInvoke(new Action(delegate
                            {
                                List<PixelRect> rects = LayoutEngine.ComputeSlotRects(_currentPreset.Mode, wa, _currentPreset.SplitX, _currentPreset.SplitX2, _currentPreset.SplitY, _currentPreset.GapPixels);
                                if (slotIdx < rects.Count)
                                {
                                    Win32.PlaceWindowExact(capturedWin.Handle, rects[slotIdx], true);
                                    Win32.BringWindowToFront(capturedWin.Handle, false);
                                    int l, t, r, b;
                                    Win32.GetFramePadding(capturedWin.Handle, out l, out t, out r, out b);
                                    _activeManagedSlots.Add(new ManagedSlot
                                    {
                                        Index = slotIdx,
                                        Handle = capturedWin.Handle,
                                        Label = pair.Value.Label,
                                        ProcessName = capturedWin.ProcessName,
                                        PadLeft = l, PadTop = t, PadRight = r, PadBottom = b
                                    });
                                    _overlay.Configure(_currentPreset.Mode, wa, _currentPreset.SplitX, _currentPreset.SplitX2, _currentPreset.SplitY, _currentPreset.GapPixels, _activeManagedSlots);
                                }
                                RefreshWindowsList(true);
                                SetStatus(string.Format("Auto-launched & tiled {0} into Zone {1}.", capturedWin.ProcessName, slotIdx + 1));
                            }));
                        }
                        else
                        {
                            stillPending.Add(pair);
                        }
                    }
                    pending = stillPending;
                }

                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (!token.IsCancellationRequested && pending.Count > 0)
                    {
                        SetStatus(string.Format("Timed out waiting for {0} launched app(s) — click Apply Layout once open.", pending.Count));
                    }
                }));
            });
        }

        private void SetStatus(string msg)
        {
            if (_statusText != null) _statusText.Text = msg;
        }
    }
}
