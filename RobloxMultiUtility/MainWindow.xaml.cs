using System;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;

namespace RobloxMultiUtility
{
    public partial class MainWindow : Window
    {
        private readonly IConfigService _configService;
        private readonly IInputSimulator _inputSimulator;
        private readonly SptsCalculator _calculator;
        private readonly AntiAfkService _antiAfkService;
        private readonly OrchestraPlayerService _orchestraService;
        private readonly SessionGuardService _sessionGuard;
        private readonly MediaPlayer _mediaPlayer;
        private readonly UiBuilder _uiBuilder;

        private AppSettings _settings;
        private CancellationTokenSource? _timerCts;
        private CancellationTokenSource? _rgbCts;
        private CancellationTokenSource? _beepLoopCts;
        private bool _isTimerRunning = false;
        private bool _isTestPlaying = false;
        private bool _isLoadingProfile = false;
        private int _selectedPlace = 0;

        private bool _isMiniHud = false;
        private double _savedWidth = 640;
        private double _savedHeight = 470;

        private Grid _hubScreen = null!;
        private Grid _workspaceScreen = null!;
        private Grid _miniHudScreen = null!;

        private Button _btnHubLang = null!;
        private TextBlock _lblHubPrompt = null!;
        private TextBlock _lblSptsDesc = null!;
        private TextBlock _lblOrchDesc = null!;

        private TextBlock _txtHudTime = null!;
        private TextBlock _txtHudStat = null!;
        private TextBlock _txtHudGuard = null!;

        private Button _btnBackHub = null!;
        private Button _btnNavCalc = null!;
        private Button _btnNavStats = null!;
        private Button _btnNavOrch = null!;
        private Button _btnNavAfk = null!;
        private Button _btnNavSet = null!;
        private TextBlock _txtMiniGuard = null!;
        private TextBlock _txtMiniAfk = null!;
        private TextBlock _txtMiniOrch = null!;

        private StackPanel _panelCalc = null!;
        private StackPanel _panelStats = null!;
        private StackPanel _panelOrchestra = null!;
        private StackPanel _panelAfk = null!;
        private StackPanel _panelSettings = null!;

        private TextBlock _lblCurrent = null!;
        private TextBlock _lblTarget = null!;
        private TextBlock _lblGain = null!;
        private TextBlock _lblFixedTick = null!;
        private TextBox _txtCurrent = null!;
        private TextBox _txtTarget = null!;
        private TextBox _txtGain = null!;
        private TextBlock _txtFixedTick = null!;
        private Button _btnStartCalc = null!;
        private Button _btnStopCalc = null!;
        private TextBlock _txtTimerDisplay = null!;
        private TextBlock _txtSessionFarmed = null!;
        private TextBlock _txtCalcStatus = null!;
        private ProgressBar _progTimer = null!;

        private TextBlock _txtTotalFarmedTime = null!;
        private TextBlock _txtTotalTokens = null!;
        private TextBox[] _txtAllStatValues = new TextBox[5];
        private TextBlock[] _lblAllStatFarmed = new TextBlock[5];
        private Button _btnSaveAllStats = null!;
        private Button _btnResetTotalStats = null!;

        private TextBlock _txtOrchNotesHit = null!;
        private TextBlock _txtOrchCoords = null!;
        private TextBlock _lblOrchOffset = null!;
        private Slider _sliderOrchOffset = null!;
        private TextBlock _lblOrchHumanize = null!;
        private Slider _sliderOrchHumanize = null!;
        private Button _btnCalibrateOrch = null!;
        private Button _btnToggleOrch = null!;
        private TextBlock _txtOrchStatus = null!;

        private TextBlock _txtAfkTimer = null!;
        private TextBlock _txtAfkCount = null!;
        private TextBlock _lblAfkSec = null!;
        private TextBox _txtAfkSec = null!;
        private Button _btnAfkMode = null!;
        private Button _btnToggleAfk = null!;
        private TextBlock _lblAfkInfo = null!;

        private Button _btnLang = null!;
        private Button _btnTheme = null!;
        private Button _btnRgbMode = null!;
        private TextBlock _lblColorTitle = null!;
        private Border _paletteBox = null!;
        private Button _btnResetColor = null!;
        private TextBlock _lblOpacity = null!;
        private Slider _sliderOpacity = null!;
        private Button _btnTopmost = null!;
        private Button _btnAutoStat = null!;
        private Button _btnSelectSound = null!;
        private Button _btnTestSound = null!;

        private const int HotkeyAfkId = 9001;
        private const int HotkeyOrchId = 9002;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public MainWindow()
        {
            InitializeComponent();

            _configService = new JsonConfigService();
            _inputSimulator = new WinApiInputSimulator();
            _calculator = new SptsCalculator();
            _antiAfkService = new AntiAfkService(_inputSimulator);
            _orchestraService = new OrchestraPlayerService(_inputSimulator);
            _sessionGuard = new SessionGuardService();
            _mediaPlayer = new MediaPlayer();
            _uiBuilder = new UiBuilder(Resources);

            _settings = _configService.Load();

            BuildUserInterface();
            BindServiceEvents();
            ApplyThemeAndAccent();

            LoadStatProfileToUi(_settings.ActiveStat);
            RefreshTotalStatsUi();
            _sliderOrchOffset.Value = _settings.ScanOffsetY;
            _sliderOrchHumanize.Value = _settings.HumanizeMs;
            _txtAfkSec.Text = _settings.AfkIntervalSec.ToString();
            _sliderOpacity.Value = _settings.AlphaPercent;
            Topmost = _settings.IsTopMost;

            if (_settings.IsRgbMode) StartRgbLoop();
            OpenPlaceHub();
            UpdateLocalizedText();

            StateChanged += (s, e) =>
            {
                if (WindowState == WindowState.Normal)
                {
                    DoubleAnimation fadeIn = new DoubleAnimation(0.0, _settings.AlphaPercent / 100.0, TimeSpan.FromMilliseconds(260));
                    BeginAnimation(UIElement.OpacityProperty, fadeIn);
                }
            };
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            IntPtr handle = new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(handle)?.AddHook(HwndHook);

            RegisterHotKey(handle, HotkeyAfkId, 0, 0x75);
            RegisterHotKey(handle, HotkeyOrchId, 0, 0x76);
        }

        protected override void OnClosed(EventArgs e)
        {
            IntPtr handle = new WindowInteropHelper(this).Handle;
            UnregisterHotKey(handle, HotkeyAfkId);
            UnregisterHotKey(handle, HotkeyOrchId);

            _timerCts?.Cancel();
            _rgbCts?.Cancel();
            _antiAfkService.Stop();
            _orchestraService.Stop();
            _sessionGuard.Stop();
            StopAlarmSound();
            SaveUiToSettings();

            base.OnClosed(e);
        }

        private void BuildUserInterface()
        {
            Style btnStyle = _uiBuilder.CreateButtonStyle();

            Border rootBorder = new Border
            {
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(10)
            };
            rootBorder.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
            rootBorder.SetResourceReference(Border.BackgroundProperty, "BgBrush");

            Grid masterGrid = new Grid();

            Border topBar = new Border
            {
                Height = 3,
                VerticalAlignment = VerticalAlignment.Top,
                CornerRadius = new CornerRadius(10, 10, 0, 0)
            };
            topBar.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
            masterGrid.Children.Add(topBar);

            BuildHubScreen(masterGrid, btnStyle);
            BuildWorkspaceScreen(masterGrid, btnStyle);
            BuildMiniHudScreen(masterGrid, btnStyle);

            rootBorder.Child = masterGrid;
            Content = rootBorder;
        }

        private void BuildHubScreen(Grid master, Style btnStyle)
        {
            _hubScreen = new Grid { Margin = new Thickness(22, 14, 22, 20) };
            _hubScreen.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
            _hubScreen.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            DockPanel topHeader = new DockPanel();
            StackPanel titleStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            TextBlock t1 = new TextBlock { Text = "RMU", FontSize = 20, FontWeight = FontWeights.Heavy };
            t1.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            TextBlock t2 = new TextBlock { Text = "", FontSize = 20, FontWeight = FontWeights.Heavy, Margin = new Thickness(6, 0, 0, 0) };
            t2.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
            TextBlock tVer = new TextBlock { Text = "alpha v1.1", FontSize = 12, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10, 0, 0, 3) };
            tVer.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            titleStack.Children.Add(t1);
            titleStack.Children.Add(t2);
            titleStack.Children.Add(tVer);
            StackPanel winBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            _btnHubLang = new Button { Content = "EN", Width = 38, Height = 24, Style = btnStyle, Padding = new Thickness(0), Margin = new Thickness(0, 0, 8, 0), FontSize = 11 };
            Button btnMin = new Button { Content = "—", Width = 30, Height = 24, Style = btnStyle, Padding = new Thickness(0), Margin = new Thickness(0, 0, 6, 0) };
            Button btnCls = new Button { Content = "✕", Width = 30, Height = 24, Style = btnStyle, Padding = new Thickness(0) };
            _btnHubLang.Click += (s, e) => { _settings.Lang = _settings.Lang == 0 ? 1 : 0; SaveUiToSettings(); UpdateLocalizedText(); };
            btnMin.Click += (s, e) => UiAnimator.AnimateMinimize(this, _settings.AlphaPercent / 100.0);
            btnCls.Click += (s, e) => Close();
            winBtns.Children.Add(_btnHubLang);
            winBtns.Children.Add(btnMin);
            winBtns.Children.Add(btnCls);
            DockPanel.SetDock(winBtns, Dock.Right);
            topHeader.Children.Add(winBtns);
            topHeader.Children.Add(titleStack);
            Grid.SetRow(topHeader, 0);
            _hubScreen.Children.Add(topHeader);
            StackPanel centerHub = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _lblHubPrompt = new TextBlock
            {
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 14)
            };
            _lblHubPrompt.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            UniformGrid cardsGrid = new UniformGrid { Columns = 2 };
            Border cardSpts = _uiBuilder.CreatePlaceCard(
            "Super Power Training Simulator",
            "",
            "pack://application:,,,/Assets/spts.png",
            Color.FromRgb(109, 12, 173),
            Color.FromRgb(220, 38, 85),
            () => SelectPlace(1),
            out _lblSptsDesc
            );
            Border cardOrch = _uiBuilder.CreatePlaceCard(
            "Symphony Orchestra Simulator",
            "",
            "pack://application:,,,/Assets/orchestra.png",
            Color.FromRgb(14, 165, 233),
            Color.FromRgb(109, 12, 173),
            () => SelectPlace(2),
            out _lblOrchDesc
            );
            cardsGrid.Children.Add(cardSpts);
            cardsGrid.Children.Add(cardOrch);
            centerHub.Children.Add(_lblHubPrompt);
            centerHub.Children.Add(cardsGrid);
            Grid.SetRow(centerHub, 1);
            _hubScreen.Children.Add(centerHub);
            master.Children.Add(_hubScreen);
        }
        private void BuildWorkspaceScreen(Grid master, Style btnStyle)
        {
            _workspaceScreen = new Grid { Visibility = Visibility.Collapsed };
            _workspaceScreen.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(165) });
            _workspaceScreen.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Border sidebar = new Border
            {
                CornerRadius = new CornerRadius(10, 0, 0, 10),
                BorderBrush = new SolidColorBrush(Color.FromArgb(40, 109, 12, 173)),
                BorderThickness = new Thickness(0, 0, 1, 0)
            };
            sidebar.SetResourceReference(Border.BackgroundProperty, "SidebarBrush");
            DockPanel sideDock = new DockPanel { Margin = new Thickness(12, 16, 12, 14) };
            StackPanel navStack = new StackPanel();
            DockPanel.SetDock(navStack, Dock.Top);
            StackPanel logoPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(4, 0, 0, 2) };
            TextBlock logo1 = new TextBlock { Text = "RMU", FontSize = 18, FontWeight = FontWeights.Heavy };
            logo1.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            TextBlock logo2 = new TextBlock { Text = "", FontSize = 18, FontWeight = FontWeights.Heavy, Margin = new Thickness(5, 0, 0, 0) };
            logo2.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
            logoPanel.Children.Add(logo1);
            logoPanel.Children.Add(logo2);
            TextBlock subLogo = new TextBlock { Text = "alpha v1.0", FontSize = 11, Margin = new Thickness(4, 0, 0, 14) };
            subLogo.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            _btnBackHub = new Button { Style = btnStyle, Margin = new Thickness(0, 0, 0, 10) };
            _btnNavCalc = new Button { Style = btnStyle, Margin = new Thickness(0, 0, 0, 7) };
            _btnNavStats = new Button { Style = btnStyle, Margin = new Thickness(0, 0, 0, 7) };
            _btnNavOrch = new Button { Style = btnStyle, Margin = new Thickness(0, 0, 0, 7) };
            _btnNavAfk = new Button { Style = btnStyle, Margin = new Thickness(0, 0, 0, 7) };
            _btnNavSet = new Button { Style = btnStyle, Margin = new Thickness(0, 0, 0, 7) };
            _btnBackHub.Click += (s, e) => OpenPlaceHub();
            _btnNavCalc.Click += (s, e) => SwitchTab(0);
            _btnNavStats.Click += (s, e) => { RefreshTotalStatsUi(); SwitchTab(1); };
            _btnNavOrch.Click += (s, e) => SwitchTab(2);
            _btnNavAfk.Click += (s, e) => SwitchTab(3);
            _btnNavSet.Click += (s, e) => SwitchTab(4);
            navStack.Children.Add(logoPanel);
            navStack.Children.Add(subLogo);
            navStack.Children.Add(_btnBackHub);
            navStack.Children.Add(_btnNavCalc);
            navStack.Children.Add(_btnNavStats);
            navStack.Children.Add(_btnNavOrch);
            navStack.Children.Add(_btnNavAfk);
            navStack.Children.Add(_btnNavSet);
            StackPanel statusMiniStack = new StackPanel();
            _txtMiniGuard = new TextBlock { Text = "GUARD: IDLE", FontSize = 11, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
            _txtMiniGuard.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            _txtMiniAfk = new TextBlock { Text = "AFK: OFF [F6]", FontSize = 11, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 3, 0, 0) };
            _txtMiniAfk.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            _txtMiniOrch = new TextBlock { Text = "ORCH: IDLE [F7]", FontSize = 11, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 3, 0, 0) };
            _txtMiniOrch.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            statusMiniStack.Children.Add(_txtMiniGuard);
            statusMiniStack.Children.Add(_txtMiniAfk);
            statusMiniStack.Children.Add(_txtMiniOrch);
            Border miniCard = _uiBuilder.CreateCard(statusMiniStack, new Thickness(0), new Thickness(8));
            miniCard.VerticalAlignment = VerticalAlignment.Bottom;
            DockPanel.SetDock(miniCard, Dock.Bottom);
            sideDock.Children.Add(navStack);
            sideDock.Children.Add(miniCard);
            sidebar.Child = sideDock;
            Grid.SetColumn(sidebar, 0);
            _workspaceScreen.Children.Add(sidebar);
            Grid contentGrid = new Grid { Margin = new Thickness(18, 12, 18, 14) };
            contentGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(28) });
            contentGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            StackPanel winBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button btnMiniHud = new Button { Content = _uiBuilder.CreateVectorIcon("M 1,1 H 11 V 11 H 1 Z M 6,6 H 11 V 11 H 6 Z", 11), Width = 30, Height = 24, Style = btnStyle, Padding = new Thickness(0), Margin = new Thickness(0, 0, 6, 0), ToolTip = "Mini HUD" };
            Button btnMin = new Button { Content = _uiBuilder.CreateVectorIcon("M 1,6 H 11", 10), Width = 30, Height = 24, Style = btnStyle, Padding = new Thickness(0), Margin = new Thickness(0, 0, 6, 0) };
            Button btnCls = new Button { Content = _uiBuilder.CreateVectorIcon("M 1,1 L 11,11 M 11,1 L 1,11", 10), Width = 30, Height = 24, Style = btnStyle, Padding = new Thickness(0) };
            btnMiniHud.Click += (s, e) => ToggleMiniHud(true);
            btnMin.Click += (s, e) => UiAnimator.AnimateMinimize(this, _settings.AlphaPercent / 100.0);
            btnCls.Click += (s, e) => Close();
            winBtns.Children.Add(btnMiniHud);
            winBtns.Children.Add(btnMin);
            winBtns.Children.Add(btnCls);
            Grid.SetRow(winBtns, 0);
            contentGrid.Children.Add(winBtns);
            BuildCalcPanel(contentGrid, btnStyle);
            BuildTotalStatsPanel(contentGrid, btnStyle);
            BuildOrchestraPanel(contentGrid, btnStyle);
            BuildAfkPanel(contentGrid, btnStyle);
            BuildSettingsPanel(contentGrid, btnStyle);
            Grid.SetColumn(contentGrid, 1);
            _workspaceScreen.Children.Add(contentGrid);
            master.Children.Add(_workspaceScreen);
        }
        private void BuildMiniHudScreen(Grid master, Style btnStyle)
        {
            _miniHudScreen = new Grid
            {
                Visibility = Visibility.Collapsed,
                Margin = new Thickness(10, 6, 10, 6)
            };
            _miniHudScreen.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _miniHudScreen.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
            StackPanel infoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            StackPanel topLine = new StackPanel { Orientation = Orientation.Horizontal };
            _txtHudTime = new TextBlock { Text = "00h 00m 00s", FontSize = 15, FontWeight = FontWeights.Bold };
            _txtHudTime.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            _txtHudStat = new TextBlock { Text = "30B", FontSize = 13, FontWeight = FontWeights.SemiBold, Margin = new Thickness(8, 2, 0, 0) };
            _txtHudStat.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
            topLine.Children.Add(_txtHudTime);
            topLine.Children.Add(_txtHudStat);
            _txtHudGuard = new TextBlock { Text = "GUARD: IDLE | AFK: OFF", FontSize = 10, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 2, 0, 0) };
            _txtHudGuard.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            infoStack.Children.Add(topLine);
            infoStack.Children.Add(_txtHudGuard);
            Grid.SetColumn(infoStack, 0);
            Button btnExpand = new Button {
                Content = _uiBuilder.CreateVectorIcon("M 3,1 H 11 V 9 H 9 M 1,3 H 9 V 11 H 1 Z", 11),
                Width = 28, Height = 28, Style = btnStyle, Padding = new Thickness(0), VerticalAlignment = VerticalAlignment.Center };
            btnExpand.Click += (s, e) => ToggleMiniHud(false);
            Grid.SetColumn(btnExpand, 1);
            _miniHudScreen.Children.Add(infoStack);
            _miniHudScreen.Children.Add(btnExpand);
            master.Children.Add(_miniHudScreen);
        }
        private void ToggleMiniHud(bool enable)
        {
            _isMiniHud = enable;
            if (enable)
            {
                _savedWidth = ActualWidth > 300 ? ActualWidth : 640;
                _savedHeight = ActualHeight > 100 ? ActualHeight : 470;
                UIElement currentScreen = _selectedPlace == 0 ? _hubScreen : _workspaceScreen;
                DoubleAnimation fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(130));
                fadeOut.Completed += (s, e) =>
                {
                    currentScreen.Visibility = Visibility.Collapsed;
                    currentScreen.Opacity = 1;
                    _miniHudScreen.Visibility = Visibility.Visible;
                    _miniHudScreen.Opacity = 0;
                    Topmost = true;
                    SyncMiniHudData();
                    UiAnimator.AnimateWindowSize(this, 265, 56, 340, () =>
                    {
                        UiAnimator.AnimateViewEnter(_miniHudScreen, 6, 220);
                    });
                };
                currentScreen.BeginAnimation(UIElement.OpacityProperty, fadeOut);
            }
            else
            {
                UIElement targetScreen = _selectedPlace == 0 ? _hubScreen : _workspaceScreen;
                DoubleAnimation fadeOutHud = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(120));
                fadeOutHud.Completed += (s, e) =>
                {
                    _miniHudScreen.Visibility = Visibility.Collapsed;
                    _miniHudScreen.Opacity = 1;
                    targetScreen.Visibility = Visibility.Visible;
                    targetScreen.Opacity = 0;
                    Topmost = _settings.IsTopMost;
                    UiAnimator.AnimateWindowSize(this, _savedWidth, _savedHeight, 340, () =>
                    {
                        UiAnimator.AnimateViewEnter(targetScreen, 10, 240);
                    });
                };
                _miniHudScreen.BeginAnimation(UIElement.OpacityProperty, fadeOutHud);
            }
        }
        private void SyncMiniHudData()
        {
            if (_txtHudTime == null) return;
            _txtHudTime.Text = _txtTimerDisplay.Text;
            _txtHudStat.Text = _txtCurrent.Text;
            _txtHudGuard.Text = $"{_txtMiniGuard.Text} | {_txtMiniAfk.Text}";
        }
        private void BuildCalcPanel(Grid parent, Style btnStyle)
        {
            _panelCalc = new StackPanel { Visibility = Visibility.Visible };
            UniformGrid statsGrid = new UniformGrid { Columns = 5, Margin = new Thickness(0, 2, 0, 12) };
            string[] names = new string[] { "Fist", "Body", "Psychic", "Speed", "Jump" };
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                Button b = new Button { Content = names[i], Style = btnStyle, Margin = new Thickness(2, 0, 2, 0), FontSize = 11 };
                b.Click += (s, e) =>
                {
                    if (_isTimerRunning) return;
                    SaveUiToSettings();
                    LoadStatProfileToUi(idx);
                    _configService.Save(_settings);
                };
                statsGrid.Children.Add(b);
            }
            _panelCalc.Children.Add(statsGrid);
            UniformGrid row1 = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, 0, 8) };
            StackPanel spCur = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            _lblCurrent = _uiBuilder.CreateLabel("");
            _txtCurrent = _uiBuilder.CreateInput();
            _txtCurrent.TextChanged += (s, e) => OnCalcInputChanged();
            spCur.Children.Add(_lblCurrent);
            spCur.Children.Add(_txtCurrent);
            StackPanel spTrg = new StackPanel { Margin = new Thickness(6, 0, 0, 0) };
            _lblTarget = _uiBuilder.CreateLabel("");
            _txtTarget = _uiBuilder.CreateInput();
            _txtTarget.TextChanged += (s, e) => OnCalcInputChanged();
            spTrg.Children.Add(_lblTarget);
            spTrg.Children.Add(_txtTarget);
            row1.Children.Add(spCur);
            row1.Children.Add(spTrg);
            _panelCalc.Children.Add(row1);
            UniformGrid row2 = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, 0, 12) };
            StackPanel spGain = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            _lblGain = _uiBuilder.CreateLabel("");
            _txtGain = _uiBuilder.CreateInput();
            _txtGain.TextChanged += (s, e) => OnCalcInputChanged();
            spGain.Children.Add(_lblGain);
            spGain.Children.Add(_txtGain);
            StackPanel spTick = new StackPanel { Margin = new Thickness(6, 0, 0, 0) };
            _lblFixedTick = _uiBuilder.CreateLabel("");
            _txtFixedTick = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _txtFixedTick.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            Border tickBox = new Border { CornerRadius = new CornerRadius(5), Height = 30, Child = _txtFixedTick };
            tickBox.SetResourceReference(Border.BackgroundProperty, "CardBrush");
            spTick.Children.Add(_lblFixedTick);
            spTick.Children.Add(tickBox);
            row2.Children.Add(spGain);
            row2.Children.Add(spTick);
            _panelCalc.Children.Add(row2);
            Grid btnRow = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _btnStartCalc = new Button { Height = 36, Style = btnStyle };
            _btnStopCalc = new Button { Height = 36, Style = btnStyle };
            _btnStartCalc.Click += BtnStartCalc_Click;
            _btnStopCalc.Click += BtnStopCalc_Click;
            Grid.SetColumn(_btnStartCalc, 0);
            Grid.SetColumn(_btnStopCalc, 2);
            btnRow.Children.Add(_btnStartCalc);
            btnRow.Children.Add(_btnStopCalc);
            _panelCalc.Children.Add(btnRow);
            StackPanel timerStack = new StackPanel();
            _txtTimerDisplay = new TextBlock { Text = "00h 00m 00s", FontSize = 30, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
            _txtTimerDisplay.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            _txtSessionFarmed = new TextBlock { Text = "+0 | +0 Tokens", FontSize = 12, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 2) };
            _txtSessionFarmed.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            _txtCalcStatus = new TextBlock { Text = "Ready to train", FontSize = 12, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 8) };
            _txtCalcStatus.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
            _progTimer = new ProgressBar { Height = 6, Minimum = 0, Maximum = 100, Value = 0, BorderThickness = new Thickness(0) };
            _progTimer.SetResourceReference(Control.BackgroundProperty, "InputBrush");
            _progTimer.SetResourceReference(Control.ForegroundProperty, "AccentBrush");
            timerStack.Children.Add(_txtTimerDisplay);
            timerStack.Children.Add(_txtSessionFarmed);
            timerStack.Children.Add(_txtCalcStatus);
            timerStack.Children.Add(_progTimer);
            _panelCalc.Children.Add(_uiBuilder.CreateCard(timerStack, new Thickness(0), new Thickness(12)));
            Grid.SetRow(_panelCalc, 1);
            parent.Children.Add(_panelCalc);
        }
        private void BuildTotalStatsPanel(Grid parent, Style btnStyle)
        {
            _panelStats = new StackPanel { Visibility = Visibility.Collapsed };
            UniformGrid summaryGrid = new UniformGrid { Columns = 2, Margin = new Thickness(0, 2, 0, 10) };
            StackPanel timeBox = new StackPanel();
            TextBlock lblT = new TextBlock { Text = "TOTAL FARM TIME", FontSize = 10, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
            lblT.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            _txtTotalFarmedTime = new TextBlock { Text = "00h 00m 00s", FontSize = 18, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) };
            _txtTotalFarmedTime.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            timeBox.Children.Add(lblT);
            timeBox.Children.Add(_txtTotalFarmedTime);
            StackPanel tokBox = new StackPanel();
            TextBlock lblTok = new TextBlock { Text = "TOKENS FARMED (500/m)", FontSize = 10, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
            lblTok.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            _txtTotalTokens = new TextBlock { Text = "0", FontSize = 18, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) };
            _txtTotalTokens.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
            tokBox.Children.Add(lblTok);
            tokBox.Children.Add(_txtTotalTokens);
            summaryGrid.Children.Add(_uiBuilder.CreateCard(timeBox, new Thickness(0, 0, 5, 0), new Thickness(8)));
            summaryGrid.Children.Add(_uiBuilder.CreateCard(tokBox, new Thickness(5, 0, 0, 0), new Thickness(8)));
            _panelStats.Children.Add(summaryGrid);
            string[] statLabels = new string[] { "Fist:", "Body:", "Psychic:", "Speed:", "Jump:" };
            for (int i = 0; i < 5; i++)
            {
                Grid row = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(85) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                TextBlock nameLbl = new TextBlock { Text = statLabels[i], FontSize = 13, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
                nameLbl.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
                _txtAllStatValues[i] = _uiBuilder.CreateInput();
                _txtAllStatValues[i].Padding = new Thickness(6, 3, 6, 3);
                _lblAllStatFarmed[i] = new TextBlock { Text = "+0", FontSize = 12, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
                _lblAllStatFarmed[i].SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
                Grid.SetColumn(nameLbl, 0);
                Grid.SetColumn(_txtAllStatValues[i], 1);
                Grid.SetColumn(_lblAllStatFarmed[i], 2);
                row.Children.Add(nameLbl);
                row.Children.Add(_txtAllStatValues[i]);
                row.Children.Add(_lblAllStatFarmed[i]);
                _panelStats.Children.Add(row);
            }
            Grid actionRow = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            actionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            actionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            actionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _btnSaveAllStats = new Button { Height = 34, Style = btnStyle };
            _btnResetTotalStats = new Button { Height = 34, Style = btnStyle };
            _btnSaveAllStats.Click += (s, e) =>
            {
                for (int i = 0; i < 5; i++)
                {
                    _settings.Profiles[i].Current = _txtAllStatValues[i].Text;
                }
                LoadStatProfileToUi(_settings.ActiveStat);
                _configService.Save(_settings);
            };
            _btnResetTotalStats.Click += (s, e) =>
            {
                _settings.TotalFarmedSeconds = 0;
                _settings.TotalFarmedTokens = 0;
                for (int i = 0; i < 5; i++) _settings.Profiles[i].TotalFarmedAmount = 0;
                _configService.Save(_settings);
                RefreshTotalStatsUi();
            };
            Grid.SetColumn(_btnSaveAllStats, 0);
            Grid.SetColumn(_btnResetTotalStats, 2);
            actionRow.Children.Add(_btnSaveAllStats);
            actionRow.Children.Add(_btnResetTotalStats);
            _panelStats.Children.Add(actionRow);
            Grid.SetRow(_panelStats, 1);
            parent.Children.Add(_panelStats);
        }
        private void BuildOrchestraPanel(Grid parent, Style btnStyle)
        {
            _panelOrchestra = new StackPanel { Visibility = Visibility.Collapsed };
            StackPanel topSt = new StackPanel();
            _txtOrchNotesHit = new TextBlock { Text = "0", FontSize = 30, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
            _txtOrchNotesHit.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            _txtOrchStatus = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) };
            _txtOrchStatus.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
            topSt.Children.Add(_txtOrchNotesHit);
            topSt.Children.Add(_txtOrchStatus);
            UniformGrid slidersGrid = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, 0, 8) };
            StackPanel spOff = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            _lblOrchOffset = _uiBuilder.CreateLabel("");
            _sliderOrchOffset = new Slider { Minimum = 0, Maximum = 120, Value = 35 };
            _sliderOrchOffset.ValueChanged += (s, e) =>
            {
                if (_settings == null) return;
                _settings.ScanOffsetY = (int)_sliderOrchOffset.Value;
                SaveUiToSettings();
                UpdateLocalizedText();
            };
            spOff.Children.Add(_lblOrchOffset);
            spOff.Children.Add(_sliderOrchOffset);
            StackPanel spHum = new StackPanel { Margin = new Thickness(6, 0, 0, 0) };
            _lblOrchHumanize = _uiBuilder.CreateLabel("");
            _sliderOrchHumanize = new Slider { Minimum = 0, Maximum = 45, Value = 15 };
            _sliderOrchHumanize.ValueChanged += (s, e) =>
            {
                if (_settings == null) return;
                _settings.HumanizeMs = (int)_sliderOrchHumanize.Value;
                SaveUiToSettings();
                UpdateLocalizedText();
            };
            spHum.Children.Add(_lblOrchHumanize);
            spHum.Children.Add(_sliderOrchHumanize);
            slidersGrid.Children.Add(spOff);
            slidersGrid.Children.Add(spHum);
            _btnCalibrateOrch = new Button { Height = 34, Style = btnStyle, Margin = new Thickness(0, 0, 0, 7) };
            _btnCalibrateOrch.Click += (s, e) => StartCalibration();
            _btnToggleOrch = new Button { Height = 36, Style = btnStyle, Margin = new Thickness(0, 0, 0, 8) };
            _btnToggleOrch.Click += (s, e) => ToggleOrchestraBot();
            _txtOrchCoords = new TextBlock { FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center };
            _txtOrchCoords.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            _panelOrchestra.Children.Add(_uiBuilder.CreateCard(topSt, new Thickness(0, 2, 0, 8), new Thickness(10)));
            _panelOrchestra.Children.Add(slidersGrid);
            _panelOrchestra.Children.Add(_btnCalibrateOrch);
            _panelOrchestra.Children.Add(_btnToggleOrch);
            _panelOrchestra.Children.Add(_uiBuilder.CreateCard(_txtOrchCoords, new Thickness(0), new Thickness(7)));
            Grid.SetRow(_panelOrchestra, 1);
            parent.Children.Add(_panelOrchestra);
        }
        private void BuildAfkPanel(Grid parent, Style btnStyle)
        {
            _panelAfk = new StackPanel { Visibility = Visibility.Collapsed };
            StackPanel topSt = new StackPanel();
            _txtAfkTimer = new TextBlock { Text = "OFF", FontSize = 34, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
            _txtAfkTimer.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            _txtAfkCount = new TextBlock { Text = "Total anti-AFK actions: 0", FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
            _txtAfkCount.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
            topSt.Children.Add(_txtAfkTimer);
            topSt.Children.Add(_txtAfkCount);
            UniformGrid row = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, 0, 12) };
            StackPanel spSec = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            _lblAfkSec = _uiBuilder.CreateLabel("");
            _txtAfkSec = _uiBuilder.CreateInput();
            spSec.Children.Add(_lblAfkSec);
            spSec.Children.Add(_txtAfkSec);
            _btnAfkMode = new Button { Height = 32, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Bottom, Style = btnStyle };
            _btnAfkMode.Click += (s, e) =>
            {
                _settings.AfkMode = _settings.AfkMode == 0 ? 1 : 0;
                SaveUiToSettings();
                UpdateLocalizedText();
            };
            row.Children.Add(spSec);
            row.Children.Add(_btnAfkMode);
            _btnToggleAfk = new Button { Height = 38, Style = btnStyle, Margin = new Thickness(0, 0, 0, 12) };
            _btnToggleAfk.Click += (s, e) => ToggleAntiAfk();
            _lblAfkInfo = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12 };
            _lblAfkInfo.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            _panelAfk.Children.Add(_uiBuilder.CreateCard(topSt, new Thickness(0, 4, 0, 12), new Thickness(14)));
            _panelAfk.Children.Add(row);
            _panelAfk.Children.Add(_btnToggleAfk);
            _panelAfk.Children.Add(_uiBuilder.CreateCard(_lblAfkInfo, new Thickness(0), new Thickness(12)));
            Grid.SetRow(_panelAfk, 1);
            parent.Children.Add(_panelAfk);
        }
        private void BuildSettingsPanel(Grid parent, Style btnStyle)
        {
            _panelSettings = new StackPanel { Visibility = Visibility.Collapsed };
            UniformGrid topRow = new UniformGrid { Columns = 3, Margin = new Thickness(0, 4, 0, 10) };
            _btnLang = new Button { Height = 32, Style = btnStyle, Margin = new Thickness(0, 0, 4, 0), FontSize = 11 };
            _btnTheme = new Button { Height = 32, Style = btnStyle, Margin = new Thickness(2, 0, 2, 0), FontSize = 11 };
            _btnRgbMode = new Button { Height = 32, Style = btnStyle, Margin = new Thickness(4, 0, 0, 0), FontSize = 11 };
            _btnLang.Click += (s, e) => { _settings.Lang = _settings.Lang == 0 ? 1 : 0; SaveUiToSettings(); UpdateLocalizedText(); };
            _btnTheme.Click += (s, e) => { _settings.ThemeMode = (_settings.ThemeMode + 1) % 3; ApplyThemeAndAccent(); SaveUiToSettings(); UpdateLocalizedText(); };
            _btnRgbMode.Click += (s, e) =>
            {
                _settings.IsRgbMode = !_settings.IsRgbMode;
                if (_settings.IsRgbMode) StartRgbLoop();
                else { _rgbCts?.Cancel(); ApplyThemeAndAccent(); }
                SaveUiToSettings();
                UpdateLocalizedText();
            };
            topRow.Children.Add(_btnLang);
            topRow.Children.Add(_btnTheme);
            topRow.Children.Add(_btnRgbMode);
            _lblColorTitle = _uiBuilder.CreateLabel("");
            Grid palRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            palRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            palRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(95) });
            LinearGradientBrush grad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            grad.GradientStops.Add(new GradientStop(Color.FromRgb(255, 0, 0), 0.0));
            grad.GradientStops.Add(new GradientStop(Color.FromRgb(255, 255, 0), 0.17));
            grad.GradientStops.Add(new GradientStop(Color.FromRgb(0, 255, 0), 0.33));
            grad.GradientStops.Add(new GradientStop(Color.FromRgb(0, 255, 255), 0.50));
            grad.GradientStops.Add(new GradientStop(Color.FromRgb(0, 0, 255), 0.67));
            grad.GradientStops.Add(new GradientStop(Color.FromRgb(109, 12, 173), 0.80));
            grad.GradientStops.Add(new GradientStop(Color.FromRgb(255, 0, 255), 0.90));
            grad.GradientStops.Add(new GradientStop(Color.FromRgb(255, 0, 0), 1.0));
            _paletteBox = new Border { Height = 36, CornerRadius = new CornerRadius(6), Cursor = Cursors.Hand, Background = grad };
            _paletteBox.MouseLeftButtonDown += (s, e) => { e.Handled = true; _paletteBox.CaptureMouse(); PickPaletteColor(e.GetPosition(_paletteBox)); };
            _paletteBox.MouseMove += (s, e) => { if (_paletteBox.IsMouseCaptured) PickPaletteColor(e.GetPosition(_paletteBox)); };
            _paletteBox.MouseLeftButtonUp += (s, e) => { if (_paletteBox.IsMouseCaptured) _paletteBox.ReleaseMouseCapture(); };
            _btnResetColor = new Button { Height = 36, Margin = new Thickness(8, 0, 0, 0), Style = btnStyle };
            _btnResetColor.Click += BtnResetColor_Click;
            Grid.SetColumn(_paletteBox, 0);
            Grid.SetColumn(_btnResetColor, 1);
            palRow.Children.Add(_paletteBox);
            palRow.Children.Add(_btnResetColor);
            _lblOpacity = _uiBuilder.CreateLabel("");
            _sliderOpacity = new Slider { Minimum = 10, Maximum = 100, Value = 100, Margin = new Thickness(0, 0, 0, 10) };
            _sliderOpacity.ValueChanged += SliderOpacity_ValueChanged;
            UniformGrid toggleRow = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, 0, 10) };
            _btnTopmost = new Button { Height = 34, Style = btnStyle, Margin = new Thickness(0, 0, 6, 0) };
            _btnAutoStat = new Button { Height = 34, Style = btnStyle, Margin = new Thickness(6, 0, 0, 0) };
            _btnTopmost.Click += (s, e) => { _settings.IsTopMost = !_settings.IsTopMost; Topmost = _settings.IsTopMost; SaveUiToSettings(); UpdateLocalizedText(); };
            _btnAutoStat.Click += (s, e) => { _settings.AutoUpdateStat = !_settings.AutoUpdateStat; SaveUiToSettings(); UpdateLocalizedText(); };
            toggleRow.Children.Add(_btnTopmost);
            toggleRow.Children.Add(_btnAutoStat);
            Grid sndRow = new Grid();
            sndRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            sndRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            sndRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _btnSelectSound = new Button { Height = 34, Style = btnStyle };
            _btnTestSound = new Button { Height = 34, Style = btnStyle };
            _btnSelectSound.Click += BtnSelectSound_Click;
            _btnTestSound.Click += BtnTestSound_Click;
            Grid.SetColumn(_btnSelectSound, 0);
            Grid.SetColumn(_btnTestSound, 2);
            sndRow.Children.Add(_btnSelectSound);
            sndRow.Children.Add(_btnTestSound);
            _panelSettings.Children.Add(topRow);
            _panelSettings.Children.Add(_lblColorTitle);
            _panelSettings.Children.Add(palRow);
            _panelSettings.Children.Add(_lblOpacity);
            _panelSettings.Children.Add(_sliderOpacity);
            _panelSettings.Children.Add(toggleRow);
            _panelSettings.Children.Add(sndRow);
            Grid.SetRow(_panelSettings, 1);
            parent.Children.Add(_panelSettings);
        }
        private void StartRgbLoop()
        {
            _rgbCts?.Cancel();
            _rgbCts = new CancellationTokenSource();
            CancellationToken token = _rgbCts.Token;
            Task.Run(async () =>
            {
                double hue = 0;
                while (!token.IsCancellationRequested)
                {
                    hue = (hue + 3.0) % 360.0;
                    Color c = HsvToRgb(hue, 0.9, 0.95);
                    Dispatcher.BeginInvoke(() =>
                    {
                        Resources["AccentBrush"] = new SolidColorBrush(c);
                    });
                    await Task.Delay(35, token);
                }
            }, token);
        }
        private void OpenPlaceHub()
        {
            _selectedPlace = 0;
            _hubScreen.Visibility = Visibility.Visible;
            _workspaceScreen.Visibility = Visibility.Collapsed;
            UiAnimator.AnimateViewEnter(_hubScreen, 10, 240);
        }
        private void SelectPlace(int placeId)
        {
            _selectedPlace = placeId;
            _hubScreen.Visibility = Visibility.Collapsed;
            _workspaceScreen.Visibility = Visibility.Visible;
            UiAnimator.AnimateViewEnter(_workspaceScreen, 10, 240);
            if (placeId == 1)
            {
                _btnNavCalc.Visibility = Visibility.Visible;
                _btnNavStats.Visibility = Visibility.Visible;
                _btnNavOrch.Visibility = Visibility.Collapsed;
                SwitchTab(0);
            }
            else
            {
                _btnNavCalc.Visibility = Visibility.Collapsed;
                _btnNavStats.Visibility = Visibility.Collapsed;
                _btnNavOrch.Visibility = Visibility.Visible;
                SwitchTab(2);
            }
        }
        private void SwitchTab(int tab)
        {
            StopAlarmSound();
            _panelCalc.Visibility = tab == 0 ? Visibility.Visible : Visibility.Collapsed;
            _panelStats.Visibility = tab == 1 ? Visibility.Visible : Visibility.Collapsed;
            _panelOrchestra.Visibility = tab == 2 ? Visibility.Visible : Visibility.Collapsed;
            _panelAfk.Visibility = tab == 3 ? Visibility.Visible : Visibility.Collapsed;
            _panelSettings.Visibility = tab == 4 ? Visibility.Visible : Visibility.Collapsed;
            UIElement activePanel = tab switch
            {
                0 => _panelCalc,
                1 => _panelStats,
                2 => _panelOrchestra,
                3 => _panelAfk,
                _ => _panelSettings
            };
            UiAnimator.AnimateViewEnter(activePanel, 10, 200);
        }
        private void RefreshTotalStatsUi()
        {
            _txtTotalFarmedTime.Text = SptsCalculator.FormatTime(_settings.TotalFarmedSeconds);
            _txtTotalTokens.Text = SptsCalculator.FormatShortNumber(_settings.TotalFarmedTokens);
            for (int i = 0; i < 5; i++)
            {
                _txtAllStatValues[i].Text = _settings.Profiles[i].Current;
                _lblAllStatFarmed[i].Text = "+" + SptsCalculator.FormatShortNumber(_settings.Profiles[i].TotalFarmedAmount);
            }
        }
        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == 0x0312)
            {
                int id = wParam.ToInt32();
                if (id == HotkeyAfkId) { ToggleAntiAfk(); handled = true; }
                else if (id == HotkeyOrchId) { ToggleOrchestraBot(); handled = true; }
            }
            return IntPtr.Zero;
        }
        private void BindServiceEvents()
        {
            _sessionGuard.OnTakingDamage += (isCriticalLowHp) =>
            {
                Dispatcher.BeginInvoke(() =>
                {
                    if (isCriticalLowHp)
                    {
                        SystemSounds.Hand.Play();
                        Topmost = true;
                        _txtCalcStatus.Text = Tr(" ОЧЕНЬ МАЛО ХП", " TOO LOW HP");
                    }
                    else
                    {
                        SystemSounds.Beep.Play();
                        _txtCalcStatus.Text = Tr("Вы получаете урон!", "Taking damage!");
                    }
                    SyncMiniHudData();
                });
            };
            _sessionGuard.OnHpRecovered += () =>
            {
                Dispatcher.BeginInvoke(() =>
                {
                    if (_isTimerRunning)
                    {
                        _txtCalcStatus.Text = Tr("Тренировка... (Защита активна)", "Training... (Guard active)");
                        SyncMiniHudData();
                    }
                });
            };
            _sessionGuard.OnAlertTriggered += (reason) =>
            {
                Dispatcher.BeginInvoke(() =>
                {
                    _timerCts?.Cancel();
                    _isTimerRunning = false;
                    _txtMiniGuard.Text = "GUARD: ALERT!";
                    Topmost = true;
                    if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
                    _txtCalcStatus.Text = reason == "DEATH"
                    ? Tr("💀 ВАС УБИЛИ! Фарм остановлен.", "💀 YOU DIED! Farm stopped.")
                    : Tr("🔌 ВЫКИНУЛО С СЕРВЕРА! Фарм остановлен.", "🔌 DISCONNECTED! Farm stopped.");
                    SaveUiToSettings();
                    SyncMiniHudData();
                    PlayAlarmSound(false);
                });
            };
            _antiAfkService.OnTickUpdated += (secLeft, totalClicks) =>
            {
                Dispatcher.BeginInvoke(() =>
                {
                    _txtAfkTimer.Text = $"{secLeft}s";
                    _txtAfkCount.Text = Tr($"Выполнено кликов: {totalClicks}", $"Total anti-AFK actions: {totalClicks}");
                    _txtMiniAfk.Text = $"AFK: ON ({secLeft}s) [F6]";
                    SyncMiniHudData();
                });
            };
            _orchestraService.OnNoteHit += (hits) =>
            {
                Dispatcher.BeginInvoke(() => { _txtOrchNotesHit.Text = hits.ToString(); });
            };
            _orchestraService.OnStopped += () =>
            {
                Dispatcher.BeginInvoke(() =>
                {
                    _txtMiniOrch.Text = "ORCH: IDLE [F7]";
                    UpdateLocalizedText();
                });
            };
            _mediaPlayer.MediaEnded += (s, e) =>
            {
                if (_isTestPlaying) StopAlarmSound();
                else { _mediaPlayer.Position = TimeSpan.Zero; _mediaPlayer.Play(); }
            };
        }
        private string Tr(string ru, string en) => _settings.Lang == 0 ? ru : en;
        private void ApplyThemeAndAccent()
        {
            if (!_settings.IsRgbMode)
            {
                Color accent = Color.FromRgb(_settings.AccentR, _settings.AccentG, _settings.AccentB);
                Resources["AccentBrush"] = new SolidColorBrush(accent);
            }
            if (_settings.ThemeMode == 1)
            {
                Resources["BgBrush"] = new SolidColorBrush(Color.FromRgb(6, 6, 8));
                Resources["SidebarBrush"] = new SolidColorBrush(Color.FromRgb(10, 10, 13));
                Resources["CardBrush"] = new SolidColorBrush(Color.FromRgb(14, 14, 18));
                Resources["InputBrush"] = new SolidColorBrush(Color.FromRgb(18, 18, 24));
                Resources["TextBrush"] = new SolidColorBrush(Color.FromRgb(245, 245, 250));
                Resources["SubTextBrush"] = new SolidColorBrush(Color.FromRgb(140, 140, 155));
            }
            else if (_settings.ThemeMode == 2)
            {
                Resources["BgBrush"] = new SolidColorBrush(Color.FromRgb(242, 243, 247));
                Resources["SidebarBrush"] = new SolidColorBrush(Color.FromRgb(230, 232, 238));
                Resources["CardBrush"] = new SolidColorBrush(Color.FromRgb(255, 255, 255));
                Resources["InputBrush"] = new SolidColorBrush(Color.FromRgb(235, 237, 242));
                Resources["TextBrush"] = new SolidColorBrush(Color.FromRgb(24, 24, 30));
                Resources["SubTextBrush"] = new SolidColorBrush(Color.FromRgb(105, 110, 125));
            }
            else
            {
                Resources["BgBrush"] = new SolidColorBrush(Color.FromRgb(15, 15, 19));
                Resources["SidebarBrush"] = new SolidColorBrush(Color.FromRgb(11, 11, 14));
                Resources["CardBrush"] = new SolidColorBrush(Color.FromRgb(22, 22, 28));
                Resources["InputBrush"] = new SolidColorBrush(Color.FromRgb(28, 28, 36));
                Resources["TextBrush"] = new SolidColorBrush(Color.FromRgb(242, 242, 247));
                Resources["SubTextBrush"] = new SolidColorBrush(Color.FromRgb(150, 150, 165));
            }
        }
        private void UpdateLocalizedText()
        {
            if (_lblHubPrompt != null)
            {
                _btnHubLang.Content = _settings.Lang == 0 ? "RU" : "EN";
                _lblHubPrompt.Text = Tr("Выберите плейс Roblox для запуска утилит:", "Select a Roblox Place to launch utilities:");
                _lblSptsDesc.Text = Tr(
                "Калькулятор, трекер фарма и токенов, 5 статов, защита сессии (HP / Кик)",
                "Calculator, Real-Time Farm & Tokens, 5 Stats, Session Guard (HP / Kick)"
                );
                _lblOrchDesc.Text = Tr(
                "Визуальный авто-плеер (D F J K), режим SOLO, Humanize, Анти-АФК",
                "Visual Screen Auto-Player (D F J K), SOLO Mode, Humanize, Anti-AFK"
                );
            }
            _btnBackHub.Content = Tr("← К плейсам", "← Places");
            _btnNavCalc.Content = Tr("Калькулятор", "Calculator");
            _btnNavStats.Content = Tr("Нафармлено", "Total Farmed");
            _btnNavOrch.Content = Tr("Оркестр [F7]", "Orchestra [F7]");
            _btnNavAfk.Content = Tr("Анти-АФК [F6]", "Anti-AFK [F6]");
            _btnNavSet.Content = Tr("Настройки", "Settings");
            _lblCurrent.Text = Tr("Введите текущий стат (напр. 30B):", "Enter current stat (e.g. 30B):");
            _lblTarget.Text = Tr("Введите цель (напр. 100B):", "Enter target goal (e.g. 100B):");
            _lblGain.Text = Tr("Введите прирост за тик (напр. 8.335M):", "Enter gain per tick (e.g. 8.335M):");
            _lblFixedTick.Text = Tr("Тик режима (фиксированный):", "Mode tick rate (fixed):");
            _btnStartCalc.Content = Tr("СТАРТ ТАЙМЕРА", "START TIMER");
            _btnStopCalc.Content = Tr("СТОП / СБРОС", "STOP / RESET");
            _btnSaveAllStats.Content = Tr("Сохранить все статы", "Save All Stats");
            _btnResetTotalStats.Content = Tr("Сброс", "Reset");
            _lblOrchOffset.Text = Tr($"Упреждение: {_settings.ScanOffsetY} px", $"Hit Offset Y: {_settings.ScanOffsetY} px");
            _lblOrchHumanize.Text = Tr($"Человечность: {_settings.HumanizeMs} мс", $"Humanize: {_settings.HumanizeMs} ms");
            _btnCalibrateOrch.Content = Tr("Калибровка кнопок D F J K", "Calibrate D F J K Lanes");
            _btnToggleOrch.Content = _orchestraService.IsPlaying ? Tr("ОСТАНОВИТЬ БОТА (F7)", "STOP AUTO-PLAY (F7)") : Tr("ЗАПУСТИТЬ БОТА (F7)", "START AUTO-PLAY (F7)");
            _txtOrchCoords.Text = $"D:{_settings.LaneX[0]}  F:{_settings.LaneX[1]}  J:{_settings.LaneX[2]}  K:{_settings.LaneX[3]}  |  Y:{_settings.HitLineY}";
            _txtOrchStatus.Text = _orchestraService.IsPlaying
            ? Tr("Сканирую дорожки D F J K...", "Scanning D F J K lanes...")
            : Tr("Нажмите F7 в игре для старта", "Press F7 in-game to start");
            _lblAfkSec.Text = Tr("Введите интервал в секундах (5-900):", "Enter interval in seconds (5-900):");
            _btnAfkMode.Content = _settings.AfkMode == 0 ? Tr("Действие: Фон (Без кликов)", "Action: Silent Background") : Tr("Действие: Прыжок (Фон)", "Action: Jump (Background)");
            _btnToggleAfk.Content = _antiAfkService.IsRunning ? Tr("ОСТАНОВИТЬ АНТИ-АФК (F6)", "STOP ANTI-AFK (F6)") : Tr("ЗАПУСТИТЬ АНТИ-АФК (F6)", "START ANTI-AFK (F6)");
            _lblAfkInfo.Text = Tr("Предотвращает выход из сервера Roblox через 20 минут бездействия. Нажмите F6 в игре.", "Prevents Roblox from disconnecting or server-hopping you after 20 minutes of inactivity. Press F6 anytime in-game.");
            _btnLang.Content = _settings.Lang == 0 ? "Язык: RU" : "Lang: EN";
            _btnTheme.Content = _settings.ThemeMode == 0 ? Tr("Тема: Dark", "Theme: Dark") :
            _settings.ThemeMode == 1 ? Tr("Тема: OLED", "Theme: OLED") : Tr("Тема: Light", "Theme: Light");
            _btnRgbMode.Content = _settings.IsRgbMode ? "RGB: ON" : "RGB: OFF";
            _lblColorTitle.Text = Tr($"Палитра акцента (RGB: {_settings.AccentR}, {_settings.AccentG}, {_settings.AccentB}):",
            $"Accent Color Palette (RGB: {_settings.AccentR}, {_settings.AccentG}, {_settings.AccentB}):");
            _btnResetColor.Content = Tr("Сброс", "Reset");
            _lblOpacity.Text = Tr($"Прозрачность окна: {_settings.AlphaPercent}%", $"Window Opacity: {_settings.AlphaPercent}%");
            _btnTopmost.Content = _settings.IsTopMost ? Tr("Поверх окон: ВКЛ", "Always on Top: ON") : Tr("Поверх окон: ВЫКЛ", "Always on Top: OFF");
            _btnAutoStat.Content = _settings.AutoUpdateStat ? Tr("Авто-запись: ВКЛ", "Auto-Save Stat: ON") : Tr("Авто-запись: ВЫКЛ", "Auto-Save Stat: OFF");
            _btnSelectSound.Content = Tr("Выбрать MP3 / WAV будильник", "Select MP3 / WAV Alarm");
            _btnTestSound.Content = _isTestPlaying ? Tr("Стоп тест", "Stop Test") : Tr("Тест звука", "Test Sound");
        }
        private void LoadStatProfileToUi(int index)
        {
            _isLoadingProfile = true;
            _settings.ActiveStat = index;
            StatProfile profile = _settings.Profiles[index];
            _txtCurrent.Text = profile.Current;
            _txtTarget.Text = profile.Target;
            _txtGain.Text = profile.Gain;
            _txtFixedTick.Text = $"{profile.FixedInterval:F2} sec";
            _isLoadingProfile = false;
            UpdateCalcPreview();
        }
        private void SaveUiToSettings()
        {
            if (_isLoadingProfile || _txtCurrent == null) return;
            StatProfile profile = _settings.Profiles[_settings.ActiveStat];
            profile.Current = _txtCurrent.Text;
            profile.Target = _txtTarget.Text;
            profile.Gain = _txtGain.Text;
            if (int.TryParse(_txtAfkSec.Text, out int afkSec)) _settings.AfkIntervalSec = Math.Clamp(afkSec, 5, 900);
            _configService.Save(_settings);
        }
        private void PlayAlarmSound(bool isTest)
        {
            StopAlarmSound();
            if (!string.IsNullOrEmpty(_settings.CustomSoundPath) && File.Exists(_settings.CustomSoundPath))
            {
                _mediaPlayer.Open(new Uri(_settings.CustomSoundPath));
                _mediaPlayer.Volume = 1.0;
                _mediaPlayer.Play();
                if (isTest) { _isTestPlaying = true; UpdateLocalizedText(); }
            }
            else
            {
                _beepLoopCts = new CancellationTokenSource();
                CancellationToken token = _beepLoopCts.Token;
                Task.Run(async () =>
                {
                    while (!token.IsCancellationRequested)
                    {
                        SystemSounds.Hand.Play();
                        try { await Task.Delay(700, token); } catch { break; }
                    }
                }, token);
            }
        }
        private void StopAlarmSound()
        {
            _beepLoopCts?.Cancel();
            _mediaPlayer.Stop();
            _mediaPlayer.Close();
            if (_isTestPlaying) { _isTestPlaying = false; UpdateLocalizedText(); }
        }
        private void ToggleAntiAfk()
        {
            SaveUiToSettings();
            if (_antiAfkService.IsRunning)
            {
                _antiAfkService.Stop();
                _txtAfkTimer.Text = "OFF";
                _txtMiniAfk.Text = "AFK: OFF [F6]";
                SyncMiniHudData();
            }
            else
            {
                _antiAfkService.Start(_settings.AfkIntervalSec, _settings.AfkMode);
            }
            UpdateLocalizedText();
        }
        private void StartCalibration()
        {
            if (_orchestraService.IsPlaying) _orchestraService.Stop();
            Color accent = Color.FromRgb(_settings.AccentR, _settings.AccentG, _settings.AccentB);
            CalibrationOverlayWindow overlay = new CalibrationOverlayWindow(
            _settings.LaneX,
            _settings.HitLineY,
            _settings.ScanOffsetY,
            accent,
            _settings.Lang,
            (newLaneX, exactScanY) =>
            {
                _settings.LaneX = newLaneX;
                _settings.HitLineY = exactScanY;
                SaveUiToSettings();
                _txtOrchStatus.Text = Tr("Позиции D F J K сохранены! Нажмите F7", "D F J K positions saved! Press F7");
                UpdateLocalizedText();
            }
            );
            overlay.Show();
        }
        private void ToggleOrchestraBot()
        {
            if (_orchestraService.IsPlaying)
            {
                _orchestraService.Stop();
                _txtMiniOrch.Text = "ORCH: IDLE [F7]";
            }
            else
            {
                if (_settings.LaneX == null || _settings.LaneX.Length < 4 || _settings.LaneX[0] >= _settings.LaneX[3])
                {
                    _txtOrchStatus.Text = Tr("Сначала выполните калибровку D F J K!", "Please calibrate D F J K first!");
                    return;
                }
                _txtMiniOrch.Text = "ORCH: ON [F7]";
                _orchestraService.StartBot(_settings.LaneX, _settings.HitLineY, _settings.ScanOffsetY, _settings.HumanizeMs);
            }
            UpdateLocalizedText();
        }
        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left) DragMove();
        }
        private void OnCalcInputChanged()
        {
            if (_isLoadingProfile) return;
            SaveUiToSettings();
            UpdateCalcPreview();
        }
        private void UpdateCalcPreview()
        {
            if (_isTimerRunning || _txtCurrent == null) return;
            double cur = SptsCalculator.ParseNumber(_txtCurrent.Text);
            double trg = SptsCalculator.ParseNumber(_txtTarget.Text);
            double gain = SptsCalculator.ParseNumber(_txtGain.Text);
            double interval = _settings.Profiles[_settings.ActiveStat].FixedInterval;
            if (gain <= 0)
            {
                _txtTimerDisplay.Text = "00h 00m 00s";
                _txtSessionFarmed.Text = "+0 | +0 Tokens";
                _txtCalcStatus.Text = Tr("Укажите прирост за тик > 0", "Enter gain per tick > 0");
                SyncMiniHudData();
                return;
            }
            if (cur >= trg)
            {
                _txtTimerDisplay.Text = "00h 00m 00s";
                _txtSessionFarmed.Text = "+0 | +0 Tokens";
                _txtCalcStatus.Text = Tr("Цель уже достигнута!", "Target already reached!");
                SyncMiniHudData();
                return;
            }
            long totalSec = _calculator.CalculateSeconds(cur, trg, gain, interval, out long ticks);
            double neededStat = trg - cur;
            double expectedTokens = (totalSec / 60.0) * 500.0;
            _txtTimerDisplay.Text = SptsCalculator.FormatTime(totalSec);
            _txtSessionFarmed.Text = Tr(
            $"Нужно: +{SptsCalculator.FormatShortNumber(neededStat)} | ~{Math.Floor(expectedTokens)} токенов",
            $"Need: +{SptsCalculator.FormatShortNumber(neededStat)} | ~{Math.Floor(expectedTokens)} Tokens"
            );
            _txtCalcStatus.Text = Tr(
            $"Предпросмотр: {ticks} тиков (нажмите СТАРТ)",
            $"Preview: {ticks} ticks (press START)"
            );
            SyncMiniHudData();
        }
        private void BtnStartCalc_Click(object sender, RoutedEventArgs e)
        {
            StopAlarmSound();
            SaveUiToSettings();
            int statIdx = _settings.ActiveStat;
            StatProfile profile = _settings.Profiles[statIdx];
            double startStat = SptsCalculator.ParseNumber(_txtCurrent.Text);
            double trg = SptsCalculator.ParseNumber(_txtTarget.Text);
            double gain = SptsCalculator.ParseNumber(_txtGain.Text);
            double interval = profile.FixedInterval;
            if (gain <= 0) { _txtCalcStatus.Text = Tr("Ошибка: укажите прирост > 0", "Error: enter gain > 0"); return; }
            if (startStat >= trg) { _txtCalcStatus.Text = Tr("Цель уже достигнута!", "Target already reached!"); return; }
            long totalSec = _calculator.CalculateSeconds(startStat, trg, gain, interval, out long ticks);
            _timerCts?.Cancel();
            _timerCts = new CancellationTokenSource();
            CancellationToken token = _timerCts.Token;
            _isTimerRunning = true;
            _sessionGuard.Start(statIdx);
            _txtMiniGuard.Text = "GUARD: ON";
            SyncMiniHudData();
            _txtCalcStatus.Text = Tr("Тренировка... (тиков: ticks)", "Training... (ticks: {ticks})");
            Task.Run(async () =>
            {
                long rem = totalSec;
                long elapsedSec = 0;
                double prevSavedFarmed = 0.0;
                double prevSavedTokens = 0.0;
                try
                {
                    while (rem > 0 && !token.IsCancellationRequested)
                    {
                        await Task.Delay(1000, token);
                        rem--;
                        elapsedSec++;
                        double ticksDone = elapsedSec / interval;
                        double farmedThisSession = ticksDone * gain;
                        double newCurrentStat = startStat + farmedThisSession;
                        double tokensThisSession = (elapsedSec / 60.0) * 500.0;
                        profile.TotalFarmedAmount += (farmedThisSession - prevSavedFarmed);
                        _settings.TotalFarmedSeconds += 1;
                        _settings.TotalFarmedTokens += (tokensThisSession - prevSavedTokens);
                        prevSavedFarmed = farmedThisSession;
                        prevSavedTokens = tokensThisSession;
                        Dispatcher.Invoke(() =>
                        {
                            _txtTimerDisplay.Text = SptsCalculator.FormatTime(rem);
                            UiAnimator.AnimateProgress(_progTimer, (1.0 - (double)rem / totalSec) * 100.0);
                            _txtSessionFarmed.Text = $"+{SptsCalculator.FormatShortNumber(farmedThisSession)} | +{Math.Floor(tokensThisSession)} Tokens";
                            if (_settings.AutoUpdateStat)
                            {
                                _isLoadingProfile = true;
                                string formattedNow = SptsCalculator.FormatShortNumber(newCurrentStat);
                                _txtCurrent.Text = formattedNow;
                                profile.Current = formattedNow;
                                _isLoadingProfile = false;
                            }
                            SyncMiniHudData();
                        });
                        if (elapsedSec % 5 == 0) _configService.Save(_settings);
                    }
                    if (!token.IsCancellationRequested)
                    {
                        Dispatcher.Invoke(() =>
                        {
                            _isTimerRunning = false;
                            _sessionGuard.Stop();
                            _txtMiniGuard.Text = "GUARD: IDLE";
                            _txtTimerDisplay.Text = "00h 00m 00s";
                            UiAnimator.AnimateProgress(_progTimer, 100);
                            _txtCalcStatus.Text = Tr("ЦЕЛЬ ДОСТИГНУТА! (Нажмите СТОП)", "TARGET REACHED! (Press STOP)");
                            if (_settings.AutoUpdateStat)
                            {
                                _isLoadingProfile = true;
                                _txtCurrent.Text = profile.Target;
                                profile.Current = profile.Target;
                                _isLoadingProfile = false;
                            }
                            _configService.Save(_settings);
                            SyncMiniHudData();
                            PlayAlarmSound(false);
                        });
                    }
                }
                catch (TaskCanceledException)
                {
                }
            }, token);
        }
        private void BtnStopCalc_Click(object sender, RoutedEventArgs e)
        {
            StopAlarmSound();
            _timerCts?.Cancel();
            _sessionGuard.Stop();
            _txtMiniGuard.Text = "GUARD: IDLE";
            _isTimerRunning = false;
            UiAnimator.AnimateProgress(_progTimer, 0, 250);
            SaveUiToSettings();
            UpdateCalcPreview();
            _txtCalcStatus.Text = Tr("Остановлено. Стат сохранен.", "Stopped. Current stat saved.");
            SyncMiniHudData();
        }
        private void PickPaletteColor(Point pt)
        {
            if (_settings.IsRgbMode)
            {
                _settings.IsRgbMode = false;
                _rgbCts?.Cancel();
            }
            double ratio = Math.Clamp(pt.X / _paletteBox.ActualWidth, 0.0, 1.0);
            Color c = HsvToRgb(ratio * 360.0, 0.9, 0.95);
            _settings.AccentR = c.R;
            _settings.AccentG = c.G;
            _settings.AccentB = c.B;
            ApplyThemeAndAccent();
            SaveUiToSettings();
            UpdateLocalizedText();
        }
        private Color HsvToRgb(double h, double s, double v)
        {
            double c = v * s;
            double x = c * (1 - Math.Abs((h / 60.0) % 2 - 1));
            double m = v - c;
            double r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; }
            else if (h < 120) { r = x; g = c; }
            else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; }
            else if (h < 300) { r = x; b = c; }
            else { r = c; b = x; }
            return Color.FromRgb((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255));
        }
        private void BtnResetColor_Click(object sender, RoutedEventArgs e)
        {
            _settings.IsRgbMode = false;
            _rgbCts?.Cancel();
            _settings.AccentR = 109;
            _settings.AccentG = 12;
            _settings.AccentB = 173;
            ApplyThemeAndAccent();
            SaveUiToSettings();
            UpdateLocalizedText();
        }
        private void SliderOpacity_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_settings == null) return;
            _settings.AlphaPercent = (int)_sliderOpacity.Value;
            Opacity = _settings.AlphaPercent / 100.0;
            SaveUiToSettings();
            UpdateLocalizedText();
        }
        private void BtnSelectSound_Click(object sender, RoutedEventArgs e)
        {
            StopAlarmSound();
            OpenFileDialog dlg = new OpenFileDialog { Filter = "Audio Files (.mp3;.wav)|.mp3;.wav|All Files (.)|." };
            if (dlg.ShowDialog() == true) { _settings.CustomSoundPath = dlg.FileName; SaveUiToSettings(); }
        }
        private void BtnTestSound_Click(object sender, RoutedEventArgs e)
        {
            if (_isTestPlaying) StopAlarmSound();
            else PlayAlarmSound(true);
        }
    }
}
