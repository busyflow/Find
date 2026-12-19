using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace FindBrowser
{
    public class DownloadRecord
    {
        public string FileName { get; set; }
        public string Id { get; set; }
        public string ResultPath { get; set; }
        public string SourceUrl { get; set; }
        public string Host { get; set; }
        public string State { get; set; }
        public string InterruptReason { get; set; }
        public long ReceivedBytes { get; set; }
        public long TotalBytes { get; set; }
        public long TimestampTicks { get; set; }
        [System.Web.Script.Serialization.ScriptIgnore]
        public CoreWebView2DownloadOperation Operation { get; set; }
        [System.Web.Script.Serialization.ScriptIgnore]
        public double SpeedBps { get; set; }
        [System.Web.Script.Serialization.ScriptIgnore]
        public long LastSampleBytes { get; set; }
        [System.Web.Script.Serialization.ScriptIgnore]
        public long LastSampleTicks { get; set; }
        [System.Web.Script.Serialization.ScriptIgnore]
        public int EtaSeconds { get; set; }
        [System.Web.Script.Serialization.ScriptIgnore]
        public bool CanResume { get; set; }
        [System.Web.Script.Serialization.ScriptIgnore]
        public bool IsCanceled { get; set; }
    }

    internal class DownloadRowRef
    {
        public DownloadRecord Record;
        public Border Track;
        public Border ClipHost;
        public Border Fill;
        public System.Windows.Shapes.Path WavePath;
        public TranslateTransform WaveTx;
        public ScaleTransform WaveScale;
        public Border IndetWaveHost;
        public TranslateTransform IndetWaveTx;
        public System.Windows.Shapes.Path IndetWavePath;
        public TranslateTransform IndetWaveCruiseTx;
        public TextBlock PercentText;
        public TextBlock MetaText;
        public bool WaveRunning;
        public bool IndeterminateRunning;
    }

    public class MainWindow : Window
    {
        public static List<DownloadRecord> Downloads = new List<DownloadRecord>();
        public static event Action DownloadsUpdated;
        public static event Action<string> DownloadToastRequested;
        private static bool _downloadsLoaded = false;
        private static DateTime _lastDownloadNotifyUtc = DateTime.MinValue;
        private bool _isDownloadsDrawerOpen = false;
        private ScrollViewer _drawerScroll;
        private DispatcherTimer _downloadPollTimer;
        private string _lastDownloadsStructureSig = "";
        private readonly Dictionary<string, DownloadRowRef> _activeDlRowRefs = new Dictionary<string, DownloadRowRef>();

        private Border _downloadLiveCard;
        private TranslateTransform _downloadLiveTranslate;
        private ScaleTransform _downloadLiveScale;
        private Border _downloadLiveIconBadge;
        private ContentControl _downloadLiveIconHost;
        private TextBlock _downloadLiveName;
        private Border _downloadLiveCountBadge;
        private TextBlock _downloadLiveCountText;
        private TextBlock _downloadLiveMeta;
        private TextBlock _downloadLiveSpeed;
        private Border _downloadLiveTrack;
        private Border _downloadLiveClipHost;
        private Border _downloadLiveFill;
        private System.Windows.Shapes.Path _downloadLiveWavePath;
        private TranslateTransform _downloadLiveWaveTx;
        private ScaleTransform _downloadLiveWaveScale;
        private Border _downloadLiveIndetHost;
        private TranslateTransform _downloadLiveIndetTx;
        private System.Windows.Shapes.Path _downloadLiveIndetPath;
        private TranslateTransform _downloadLiveIndetCruiseTx;
        private Border _downloadLivePauseBtn;
        private Border _downloadLiveActionBtn;
        private string _downloadLiveLastIconKey = "";
        private string _downloadLiveTargetId = "";
        private bool _downloadLiveWaveActive = false;
        private bool _downloadLiveIndeterminateActive = false;
        private bool _downloadLiveHovered = false;
        private bool _downloadLiveCardShown = false;
        private double _downloadLiveVisualFrac = 0.0;
        private DispatcherTimer _downloadLiveHideTimer;
        private Border _pinsDividerLine;
        private Border _foldersDivider;
        private Border _foldersDividerLine;
        private StackPanel _foldersPanel;
        private List<SidebarFolder> _sidebarFolders = new List<SidebarFolder>();
        private bool _foldersLoaded = false;

        public class SidebarFolder
        {
            public string Id { get; set; }
            public string Name { get; set; }
            public string Icon { get; set; }
            public string ColorHex { get; set; }
            public string SpaceId { get; set; }
            public bool Pinned { get; set; }
            public bool Expanded { get; set; }
            public List<SidebarFolderLink> Links { get; set; }
        }

        public class SidebarFolderLink
        {
            public string Title { get; set; }
            public string Url { get; set; }
        }

        private static string DownloadsHistoryPath
        {
            get { return Path.Combine(Path.GetDirectoryName(Store.WebViewDataDir), "downloads.json"); }
        }

        public static void LoadDownloadsHistory()
        {
            if (_downloadsLoaded) return;
            _downloadsLoaded = true;
            try
            {
                if (!File.Exists(DownloadsHistoryPath)) return;
                string json = File.ReadAllText(DownloadsHistoryPath);
                var ser = new System.Web.Script.Serialization.JavaScriptSerializer();
                var list = ser.Deserialize<List<DownloadRecord>>(json);
                if (list != null)
                {
                    foreach (var item in list)
                    {
                        if (string.IsNullOrEmpty(item.Id)) item.Id = Guid.NewGuid().ToString("N");
                        if (string.Equals(item.State, "InProgress", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(item.State, "Downloading...", StringComparison.OrdinalIgnoreCase))
                            item.State = "Interrupted";
                        Downloads.Add(item);
                    }
                }
            }
            catch { }
        }

        public static void SaveDownloadsHistory()
        {
            try
            {
                var toSave = Downloads.Take(100).ToList();
                var ser = new System.Web.Script.Serialization.JavaScriptSerializer();
                File.WriteAllText(DownloadsHistoryPath, ser.Serialize(toSave));
            }
            catch { }
        }

        private static string FriendlyInterruptReason(CoreWebView2DownloadInterruptReason reason)
        {
            switch (reason)
            {
                case CoreWebView2DownloadInterruptReason.None: return "";
                case CoreWebView2DownloadInterruptReason.UserCanceled: return "Canceled";
                case CoreWebView2DownloadInterruptReason.UserPaused: return "Paused";
                case CoreWebView2DownloadInterruptReason.NetworkFailed:
                case CoreWebView2DownloadInterruptReason.NetworkDisconnected:
                case CoreWebView2DownloadInterruptReason.NetworkTimeout: return "Network dropped";
                case CoreWebView2DownloadInterruptReason.FileNoSpace: return "Disk full";
                case CoreWebView2DownloadInterruptReason.FileAccessDenied:
                case CoreWebView2DownloadInterruptReason.FileSecurityCheckFailed: return "Blocked by Windows";
                case CoreWebView2DownloadInterruptReason.FileBlockedByPolicy: return "Blocked by policy";
                case CoreWebView2DownloadInterruptReason.NetworkServerDown:
                case CoreWebView2DownloadInterruptReason.ServerFailed: return "Server unavailable";
                case CoreWebView2DownloadInterruptReason.ServerUnauthorized:
                case CoreWebView2DownloadInterruptReason.ServerForbidden: return "Access denied";
                default: return "Interrupted";
            }
        }

        private static void UpdateDownloadMetrics(DownloadRecord rec, long newBytes, long totalBytes)
        {
            long nowTicks = DateTime.UtcNow.Ticks;
            if (totalBytes > 0) rec.TotalBytes = totalBytes;
            if (newBytes < 0) newBytes = 0;

            if (rec.LastSampleTicks > 0)
            {
                double dtSec = (nowTicks - rec.LastSampleTicks) / (double)TimeSpan.TicksPerSecond;
                if (dtSec >= 0.14)
                {
                    long delta = newBytes - rec.LastSampleBytes;
                    if (delta >= 0)
                    {
                        double instantBps = delta / dtSec;
                        rec.SpeedBps = rec.SpeedBps <= 0.01
                            ? instantBps
                            : (rec.SpeedBps * 0.62 + instantBps * 0.38);
                    }
                    rec.LastSampleBytes = newBytes;
                    rec.LastSampleTicks = nowTicks;
                }
            }
            else
            {
                rec.LastSampleBytes = newBytes;
                rec.LastSampleTicks = nowTicks;
            }

            rec.ReceivedBytes = newBytes;
            if (rec.TotalBytes > 0 && rec.SpeedBps > 512)
            {
                long rem = Math.Max(0, rec.TotalBytes - rec.ReceivedBytes);
                double eta = rem / rec.SpeedBps;
                rec.EtaSeconds = eta > 86400 ? -1 : (int)Math.Ceiling(eta);
            }
            else
            {
                rec.EtaSeconds = -1;
            }
        }

        private static void SyncDownloadRecordState(DownloadRecord rec, bool emitNotify)
        {
            if (rec == null || rec.Operation == null) return;
            CoreWebView2DownloadOperation op = rec.Operation;
            string prevState = rec.State;
            long prevBytes = rec.ReceivedBytes;
            long prevTotal = rec.TotalBytes;
            try
            {
                string rp = op.ResultFilePath;
                if (!string.IsNullOrEmpty(rp))
                {
                    rec.ResultPath = rp;
                    rec.FileName = Path.GetFileName(rp);
                }
            }
            catch { }

            long received = rec.ReceivedBytes;
            long total = rec.TotalBytes;
            CoreWebView2DownloadState st = CoreWebView2DownloadState.InProgress;
            bool canResume = false;
            CoreWebView2DownloadInterruptReason reason = CoreWebView2DownloadInterruptReason.None;
            try
            {
                received = op.BytesReceived;
                total = (long)(op.TotalBytesToReceive ?? 0);
                st = op.State;
                canResume = op.CanResume;
                reason = op.InterruptReason;
            }
            catch { }

            rec.CanResume = canResume;
            UpdateDownloadMetrics(rec, received, total);

            if (st == CoreWebView2DownloadState.Completed)
            {
                if (rec.State != "Completed")
                {
                    rec.State = "Completed";
                    rec.InterruptReason = "";
                    rec.SpeedBps = 0;
                    rec.EtaSeconds = 0;
                    if (rec.TotalBytes > 0) rec.ReceivedBytes = rec.TotalBytes;
                    rec.TimestampTicks = DateTime.UtcNow.Ticks;
                    rec.Operation = null;
                    SaveDownloadsHistory();
                    if (DownloadToastRequested != null) DownloadToastRequested("Saved " + rec.FileName);
                    emitNotify = true;
                }
            }
            else if (st == CoreWebView2DownloadState.Interrupted)
            {
                if (reason == CoreWebView2DownloadInterruptReason.UserPaused || canResume && rec.State == "Paused")
                {
                    rec.State = "Paused";
                    rec.SpeedBps = 0;
                    rec.EtaSeconds = -1;
                    rec.InterruptReason = "Paused";
                }
                else if (rec.IsCanceled || reason == CoreWebView2DownloadInterruptReason.UserCanceled)
                {
                    rec.State = "Canceled";
                    rec.SpeedBps = 0;
                    rec.EtaSeconds = -1;
                    rec.InterruptReason = "Canceled";
                    rec.TimestampTicks = DateTime.UtcNow.Ticks;
                    rec.Operation = null;
                    SaveDownloadsHistory();
                }
                else
                {
                    rec.State = "Interrupted";
                    rec.SpeedBps = 0;
                    rec.EtaSeconds = -1;
                    rec.InterruptReason = FriendlyInterruptReason(reason);
                    rec.TimestampTicks = DateTime.UtcNow.Ticks;
                    if (!canResume) rec.Operation = null;
                    SaveDownloadsHistory();
                }
                if (prevState != rec.State) emitNotify = true;
            }
            else
            {
                rec.State = "Downloading...";
                rec.InterruptReason = "";
                if (prevState != rec.State) emitNotify = true;
            }

            if (emitNotify || prevBytes != rec.ReceivedBytes || prevTotal != rec.TotalBytes)
            {
                if (DownloadsUpdated != null) DownloadsUpdated();
            }
        }

        public static void RecordDownload(CoreWebView2DownloadOperation op)
        {
            LoadDownloadsHistory();
            string srcUrl = "";
            string host = "";
            string filePath = "";
            long initBytes = 0;
            long initTotal = 0;
            try
            {
                srcUrl = op.Uri ?? "";
                filePath = op.ResultFilePath ?? "";
                initBytes = op.BytesReceived;
                initTotal = (long)(op.TotalBytesToReceive ?? 0);
                Uri u;
                if (Uri.TryCreate(srcUrl, UriKind.Absolute, out u) && !string.IsNullOrEmpty(u.Host))
                {
                    host = u.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? u.Host.Substring(4) : u.Host;
                }
            }
            catch { }

            var rec = new DownloadRecord
            {
                Id = Guid.NewGuid().ToString("N"),
                FileName = Path.GetFileName(filePath),
                ResultPath = filePath,
                SourceUrl = srcUrl,
                Host = host,
                State = "Downloading...",
                InterruptReason = "",
                ReceivedBytes = initBytes,
                TotalBytes = initTotal,
                LastSampleBytes = initBytes,
                LastSampleTicks = DateTime.UtcNow.Ticks,
                EtaSeconds = -1,
                TimestampTicks = DateTime.UtcNow.Ticks,
                Operation = op
            };
            Downloads.Insert(0, rec);

            op.BytesReceivedChanged += (s, e) =>
            {
                var now = DateTime.UtcNow;
                bool throttled = (now - _lastDownloadNotifyUtc).TotalMilliseconds < 95;
                if (!throttled) _lastDownloadNotifyUtc = now;
                SyncDownloadRecordState(rec, !throttled);
            };
            op.StateChanged += (s, e) =>
            {
                SyncDownloadRecordState(rec, true);
            };
            SyncDownloadRecordState(rec, false);
            if (rec.State != "Completed" && DownloadToastRequested != null)
                DownloadToastRequested("Downloading " + rec.FileName);
            if (DownloadsUpdated != null) DownloadsUpdated();
        }

        private CoreWebView2Environment _sharedEnv;
        private Task<CoreWebView2Environment> _sharedEnvTask;
        private Grid _nativeBlankStage;
        private Border _blankBgBorder;
        private Image _blankBgImage;
        private Border _blankBgVeil;
        private Border _blankBreathHalo;
        private ScaleTransform _blankBreathScale;
        private Border _blankFieldCard;
        private TextBlock _blankGreetingText;
        private static readonly Random _greetingRng = new Random();
        private TextBlock _blankPlaceholder;
        private TextBox _blankInput;
        private Border _blankOffersBorder;
        private StackPanel _blankOffersStack;
        private WrapPanel _blankHomeGrid;
        private readonly List<Action> _blankOfferActions = new List<Action>();
        private int _blankSelectedOffer = -1;
        private readonly List<BrowserTab> _allTabs = new List<BrowserTab>();
        private readonly List<BrowserTab> _mruTabs = new List<BrowserTab>();
        private readonly Stack<SavedTabState> _closedTabs = new Stack<SavedTabState>();

        private BrowserTab _activeTab;
        private BrowserTab _splitLeftTab;
        private BrowserTab _splitRightTab;
        private bool _isSplitView;
        private BrowserTab _draggedTab;
        private bool _isFullScreen;
        private WindowState _preFullScreenState = WindowState.Normal;
        private DateTime _lastFullScreenEscUtc = DateTime.MinValue;
        private bool _isCtrlHeld;

        // Root layout elements
        private Grid _rootGrid;
        private Border _sidebarBorder;
        private Border _sidebarResizeGrip;
        private bool _isResizingSidebar;
        private Point _resizeStartScreen;
        private double _resizeStartWidth;
        private Border _sidebarHoverHotzone;
        private Border _floatingSidebarBorder;
        private Border _topTabBarBorder;
        private StackPanel _topRightBtns;
        private Border _pageCardBorder;
        private Border _loadingLine;
        private Grid _stageGrid;
        private Border _leftPaneHost;
        private Border _rightPaneHost;
        private GridSplitter _splitDivider;
        private System.Windows.Controls.Primitives.Popup _splitClosePopup;

        // Sidebar / Tab bar elements
        private WrapPanel _pinsPanel;
        private DockPanel _pinsDivider;
        private BrowserTab _carryTab;
        private UIElement _carrySource;
        private Point _carryStartScreen;
        private bool _isCarrying;
        private bool _carryOverPins;
        private bool _carryOverTabs;
        private bool _carryOverStage;
        private int _carryDropIndex = -1;
        private System.Windows.Controls.Primitives.Popup _carryPopup;
        private Border _carryVisual;
        private Border _pinGhost;
        private Border _rowGhost;
        private string _justPinnedTabId;
        private Grid _tabsContainerGrid;
        private Border _glidingTabPill;
        private TranslateTransform _glidingPillTransform;
        private StackPanel _tabsStack;
        private StackPanel _topTabsStack;
        private Border _sidebarFoldBtn;
        private Border _backBtn;
        private Border _forwardBtn;
        private Border _reloadBtn;
        private Border _homeBtn;
        private Image _blankWordmarkImage;
        private byte[] _wordmarkOrigPixels;
        private int _wordmarkW;
        private int _wordmarkH;
        private int _wordmarkStride;
        private Border _topExtDoor;
        private Border _topDlDoor;
        private Border _bmDoor;
        private Border _minBtn;
        private Border _maxBtn;
        private Border _closeBtn;
        private StackPanel _trafficLightsPanel;
        private Border _tlClose;
        private Border _tlMin;
        private Border _tlMax;
        private UIElement _tlCloseGlyph;
        private UIElement _tlMinGlyph;
        private UIElement _tlMaxGlyph;
        private bool _tlHovered;
        private Border _bookmarksBar;
        private StackPanel _bookmarksBarStack;
        private Border _alwaysAddressBar;
        private TextBox _alwaysAddressInput;
        private Border _alwaysAddressSiteBtn;
        private string _editingTabId;
        private System.Windows.Controls.Primitives.Popup _siteCardPopup;
        private TextBlock _spaceTitleText;
        private StackPanel _spaceDotsPanel;
        private Border _spaceFooterBtn;
        private StackPanel _spaceButtonsPanel;
        private StackPanel _footerDoorsWrap;
        private Border _bmFooterBtn;
        private Border _extFooterBtn;
        private Border _dlFooterBtn;
        private Border _dlFooterDot;
        private Border _spaceSwitcherPill;
        private TextBlock _spaceSwitcherLabel;
        private UIElement _spaceSwitcherChevron;
        private Border _updateBanner;
        private TextBlock _updateBannerText;
        private Border _updateRestartBtn;
        private string _pendingUpdateSetupUrl;
        private string _pendingUpdateVersion;
        private Border _settingsFooterBtn;
        private Border _sidebarGripPill;
        private Border _mediaPlayerCard;
        private System.Windows.Controls.Primitives.Popup _spaceToastPopup;
        private Border _spaceToast;
        private TextBlock _spaceToastText;
        private DispatcherTimer _spaceToastTimer;
        private Border _veilBanner;
        private TextBlock _veilBannerText;

        // Link Peek modal card (Peek.swift — Shift+Click on any link or external click from a pinned tab)
        private System.Windows.Controls.Primitives.Popup _peekPopup;
        private Grid _peekOverlay;
        private Border _peekCard;
        private TextBlock _peekTitleText;
        private Border _peekWebHost;
        private BrowserTab _peekTab;

        // Extension Popup / Page Style floating card
        private System.Windows.Controls.Primitives.Popup _extPopup;
        private Grid _extPopupOverlay;
        private TextBlock _extPopupTitle;
        private Border _extPopupHost;
        private WebView2 _extPopupWebView;

        // Floating Omnibox / Tab Switcher (Ctrl+L / Ctrl+K / Ctrl+T)
        private System.Windows.Controls.Primitives.Popup _omniboxPopup;
        private Grid _omniboxOverlay;
        private Border _omniboxScrim;
        private StackPanel _omniboxContainer;
        private Border _omniboxBreathHalo;
        private ScaleTransform _omniboxBreathScale;
        private Border _omniboxCard;
        private Border _siteChipBorder;
        private TextBlock _siteChipText;
        private TextBlock _omniboxPlaceholder;
        private TextBox _omniboxInput;
        private string _activeSiteSearchName;
        private string _activeSiteSearchTemplate;
        private string _pendingSiteSearchName;
        private string _pendingSiteSearchTemplate;
        private StackPanel _omniboxOffersStack;
        private Border _omniboxOffersBorder;
        private bool _omniboxIsTabSwitcherMode;
        private bool _omniboxIsNewTabMode;
        private int _selectedOfferIndex = -1;
        private readonly List<Action> _currentOfferActions = new List<Action>();

        // Ctrl+Tab MRU Visual Switcher
        private System.Windows.Controls.Primitives.Popup _switcherPopup;
        private Border _switcherCard;
        private StackPanel _switcherStack;
        private List<BrowserTab> _switcherList = new List<BrowserTab>();
        private int _switcherIndex = 0;

        // Modal drawer for Settings / History / Bookmarks / Vault / Hidden / Extensions / Downloads / Site Styles / AI
        private System.Windows.Controls.Primitives.Popup _drawerPopup;
        private Grid _drawerOverlay;
        private Border _drawerCard;
        private TextBlock _drawerTitle;
        private StackPanel _drawerContent;

        // Floating Find bar (Ctrl+F) — layered Popup so WebView2 never clips it
        private System.Windows.Controls.Primitives.Popup _findPopup;
        private Border _findBar;
        private TextBox _findInput;

        // Password save prompt banner
        private Border _passwordOfferBanner;
        private TextBlock _passwordOfferText;
        private string _pendingSaveHost;
        private string _pendingSaveUser;
        private string _pendingSavePass;

        private DispatcherTimer _sleepTimer;

        public MainWindow()
        {
            Store.Initialize();
            BrowserTab.CleanupStalePrivateSessions();
            Palette.ResolveTheme();

            Title = "Find";
            Width = 1280;
            Height = 820;
            MinWidth = 680;
            MinHeight = 460;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Plus Jakarta Sans, Segoe UI Variable Text, Segoe UI");
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;

            try
            {
                string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "find.ico");
                if (File.Exists(icoPath))
                    Icon = new BitmapImage(new Uri(icoPath));
            }
            catch { }

            WindowChrome.SetWindowChrome(this, new WindowChrome
            {
                CaptionHeight = 0,
                ResizeBorderThickness = new Thickness(6),
                GlassFrameThickness = new Thickness(0),
                CornerRadius = new CornerRadius(0),
                UseAeroCaptionButtons = false
            });

            BuildUserInterface();
            Loaded += OnWindowLoaded;
            Closing += OnWindowClosing;
            StateChanged += OnWindowStateChanged;
            Activated += (s, e) => UpdateTrafficLightsVisual();
            Deactivated += (s, e) => { UpdateTrafficLightsVisual(); if (_isCarrying) CancelCarry(); };
            PreviewMouseLeftButtonUp += (s, e) => { if (_isCarrying) Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => { if (_isCarrying && Mouse.LeftButton != MouseButtonState.Pressed) CancelCarry(); })); };
            PreviewKeyDown += OnWindowPreviewKeyDown;
            PreviewKeyUp += OnWindowPreviewKeyUp;
            System.Windows.Interop.ComponentDispatcher.ThreadPreprocessMessage += OnThreadPreprocessMessage;
            LocationChanged += (s, e) => { RepositionFindPopup(); RepositionSplitClosePopup(); };
            SizeChanged += (s, e) => { RepositionFindPopup(); RepositionSplitClosePopup(); };
            LoadDownloadsHistory();
            DownloadToastRequested += (msg) => Dispatcher.InvokeAsync(() => ShowSpaceToast(msg));
            DownloadsUpdated += () => Dispatcher.InvokeAsync(() =>
            {
                EnsureDownloadPollTimer();
                UpdateFooterButtons();
                UpdateDownloadLiveCard();
                if (_isDownloadsDrawerOpen && _drawerPopup != null && _drawerPopup.IsOpen)
                {
                    SyncDownloadsDrawerLive();
                }
            });

            _sleepTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
            _sleepTimer.Tick += (s, e) => CheckTabAutoSleep();
            _sleepTimer.Start();

            if (Store.Prefs.BenchServerEnabled)
            {
                BenchServer.Start(this);
            }

            DefaultBrowserRegistrar.RegisterInWindowsRegistry();
            FolderSync.InitializeWatcher(() => Dispatcher.InvokeAsync(() =>
            {
                RefreshSpaceHeader();
                RefreshTabRows();
            }));
        }

        private void BuildUserInterface()
        {
            Background = Palette.Frame;

            _rootGrid = new Grid();
            _rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(GetTopBarHeight()) }); // Dynamic quiet top strip (36px Notch default clears Windhawk Dynamic Island)
            _rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            _rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // 1. QUIET TOP FRAME STRIP (macOS Traffic Lights + < > ↻ on left; calm empty notch space in center; optional Windows buttons on right)
            _topTabBarBorder = new Border
            {
                Background = Palette.Frame,
                Padding = new Thickness(10, 0, 10, 0)
            };
            var topBarGrid = new Grid();
            topBarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topBarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topBarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Top-left helm: [● ● ●] [Sidebar] <  >  ↻  (+ optional top doors when ButtonsAtTop is on)
            var helmStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            // Authentic macOS Traffic Lights (12x12 circles, 8px gap, resting grey when unfocused, glyphs on hover)
            _trafficLightsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 14, 0),
                Background = Brushes.Transparent
            };
            WindowChrome.SetIsHitTestVisibleInChrome(_trafficLightsPanel, true);
            _tlCloseGlyph = VectorIcons.Draw("M 4.5,4.5 L 11.5,11.5 M 11.5,4.5 L 4.5,11.5", Palette.TrafficGlyph, 7, 1.85);
            _tlMinGlyph = VectorIcons.Draw("M 3.8,8 L 12.2,8", Palette.TrafficGlyph, 7, 1.85);
            _tlMaxGlyph = VectorIcons.Draw("M 4.5,11.5 L 11.5,4.5 M 7.2,4.5 L 11.5,4.5 L 11.5,8.8 M 8.8,11.5 L 4.5,11.5 L 4.5,7.2", Palette.TrafficGlyph, 7, 1.65);
            _tlCloseGlyph.Visibility = Visibility.Collapsed;
            _tlMinGlyph.Visibility = Visibility.Collapsed;
            _tlMaxGlyph.Visibility = Visibility.Collapsed;
            _tlClose = CreateTrafficLightDot("Close", _tlCloseGlyph, () => Close());
            _tlMin = CreateTrafficLightDot("Minimize", _tlMinGlyph, () => WindowState = WindowState.Minimized);
            _tlMax = CreateTrafficLightDot("Maximize / Restore", _tlMaxGlyph, () =>
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized);
            _tlMin.Margin = new Thickness(8, 0, 8, 0);
            _trafficLightsPanel.Children.Add(_tlClose);
            _trafficLightsPanel.Children.Add(_tlMin);
            _trafficLightsPanel.Children.Add(_tlMax);
            _trafficLightsPanel.MouseEnter += (s, e) => { _tlHovered = true; UpdateTrafficLightsVisual(); };
            _trafficLightsPanel.MouseLeave += (s, e) => { _tlHovered = false; UpdateTrafficLightsVisual(); };

            _sidebarFoldBtn = CreateVectorIconButton(VectorIcons.SidebarPath, "Hide Sidebar (Ctrl+S)", () => ToggleSidebarFold());
            _backBtn = CreateVectorIconButton(VectorIcons.BackPath, "Back (Alt+Left / Ctrl+[)", () =>
            {
                if (_activeTab != null && _activeTab.WebView != null && _activeTab.WebView.CanGoBack) _activeTab.WebView.GoBack();
            });
            _forwardBtn = CreateVectorIconButton(VectorIcons.ForwardPath, "Forward (Alt+Right / Ctrl+])", () =>
            {
                if (_activeTab != null && _activeTab.WebView != null && _activeTab.WebView.CanGoForward) _activeTab.WebView.GoForward();
            });
            _reloadBtn = CreateVectorIconButton(VectorIcons.ReloadPath, "Reload (Ctrl+R)", () =>
            {
                if (_activeTab != null && _activeTab.IsWebViewInitialized && _activeTab.WebView != null)
                {
                    if (_activeTab.IsLoading) _activeTab.WebView.Stop();
                    else if (_activeTab.Url == "about:blank") _activeTab.RenderBlankWall();
                    else if (_activeTab.Url != null && _activeTab.Url.StartsWith("find://settings")) _activeTab.RenderSettingsTab();
                    else if (_activeTab.Url != null && _activeTab.Url.StartsWith("find://history")) _activeTab.RenderHistoryTab();
                    else _activeTab.WebView.CoreWebView2.Reload();
                }
            });
            _homeBtn = CreateVectorIconButton(VectorIcons.HomePath, "Home (Alt+Home)", () =>
            {
                if (_activeTab != null)
                {
                    _activeTab.Navigate("about:blank");
                    RefreshNativeBlankStageVisuals(true);
                }
            });
            _topExtDoor = CreateVectorIconButton(VectorIcons.ExtensionPath, "Extensions", () => ShowExtensionsDrawer());
            _topDlDoor = CreateVectorIconButton(VectorIcons.DownloadsPath, "Downloads (Ctrl+J)", () => ShowDownloadsDrawer());
            helmStack.Children.Add(_trafficLightsPanel);
            helmStack.Children.Add(_sidebarFoldBtn);
            helmStack.Children.Add(_backBtn);
            helmStack.Children.Add(_forwardBtn);
            helmStack.Children.Add(_reloadBtn);
            helmStack.Children.Add(_homeBtn);
            helmStack.Children.Add(_topExtDoor);
            helmStack.Children.Add(_topDlDoor);
            topBarGrid.Children.Add(helmStack);

            // Top-center horizontal tab strip (only visible when TabLayout == "Top", otherwise empty drag region)
            var topTabsScroll = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(14, 0, 14, 0),
                Background = Brushes.Transparent
            };
            _topTabsStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            topTabsScroll.Content = _topTabsStack;
            Grid.SetColumn(topTabsScroll, 1);
            topBarGrid.Children.Add(topTabsScroll);

            // Top-right: Bookmark ribbon door (12px gap before window buttons) + Window Caption Buttons (— □ ✕)
            _topRightBtns = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            _bmDoor = CreateVectorIconButton(VectorIcons.BookmarkPath, "Bookmarks (Ctrl+Shift+B to bookmark)", () => ShowBookmarksPopover(_bmDoor));
            _bmDoor.Margin = new Thickness(0, 0, 12, 0);
            _topRightBtns.Children.Add(_bmDoor);

            _minBtn = CreateCaptionButton(VectorIcons.WinMinimizePath, "Minimize", false, () => WindowState = WindowState.Minimized);
            _maxBtn = CreateCaptionButton(VectorIcons.WinMaximizePath, "Maximize / Restore", false, () =>
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized);
            _closeBtn = CreateCaptionButton(VectorIcons.WinClosePath, "Close", true, () => Close());
            _topRightBtns.Children.Add(_minBtn);
            _topRightBtns.Children.Add(_maxBtn);
            _topRightBtns.Children.Add(_closeBtn);
            Grid.SetColumn(_topRightBtns, 2);
            topBarGrid.Children.Add(_topRightBtns);

            _topTabBarBorder.Child = topBarGrid;
            _topTabBarBorder.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ClickCount == 2)
                    WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                else
                    try { DragMove(); } catch { }
            };
            Grid.SetRow(_topTabBarBorder, 0);
            Grid.SetColumnSpan(_topTabBarBorder, 3);
            _rootGrid.Children.Add(_topTabBarBorder);

            // 2. ULTRA-CLEAN SIDEBAR (Oriel's 232px column, symmetric 10px padding, resizable 176..440px)
            _sidebarBorder = new Border
            {
                Width = Store.Prefs.SidebarWidth > 100 ? Store.Prefs.SidebarWidth : 232,
                Background = Palette.Frame,
                Padding = new Thickness(0)
            };

            var sidebarOuterGrid = new Grid();
            var sidebarContentBorder = new Border
            {
                Padding = new Thickness(10, 0, 10, 10),
                Background = Brushes.Transparent
            };
            var sidebarDock = new DockPanel { LastChildFill = true };

            // Hidden legacy references so existing helpers never null-ref
            _spaceTitleText = new TextBlock();
            _spaceDotsPanel = new StackPanel();

            // Sleek rounded-pill search bar at top of sidebar column (matches reference glass pill)
            _alwaysAddressBar = new Border
            {
                Height = 34,
                CornerRadius = new CornerRadius(10),
                Background = Palette.SearchPillBg,
                BorderBrush = Palette.SearchPillBorder,
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 2, 0, 10),
                Padding = new Thickness(10, 0, 6, 0),
                Visibility = Visibility.Collapsed
            };
            var addrLineGrid = new Grid();
            addrLineGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            addrLineGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            addrLineGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var addrSearchIcon = new Border
            {
                Width = 14,
                Height = 14,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
                Opacity = 0.72,
                Child = VectorIcons.Draw(VectorIcons.SearchPath, Palette.FrameMuted, 13, 1.55)
            };
            Grid.SetColumn(addrSearchIcon, 0);
            addrLineGrid.Children.Add(addrSearchIcon);
            _alwaysAddressInput = new TextBox
            {
                FontSize = 12.5,
                Background = Brushes.Transparent,
                Foreground = Palette.FrameMuted,
                CaretBrush = Palette.Ink,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _alwaysAddressInput.GotKeyboardFocus += (s, e) =>
            {
                _alwaysAddressInput.Foreground = Palette.Ink;
                if (_activeTab != null) _alwaysAddressInput.Text = Address.EditableAddress(_activeTab.Url);
                Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => _alwaysAddressInput.SelectAll()));
            };
            _alwaysAddressInput.LostKeyboardFocus += (s, e) =>
            {
                _alwaysAddressInput.Foreground = Palette.FrameMuted;
                UpdateAlwaysAddressLine();
            };
            _alwaysAddressInput.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter && _activeTab != null && !string.IsNullOrWhiteSpace(_alwaysAddressInput.Text))
                {
                    _activeTab.Navigate(_alwaysAddressInput.Text.Trim());
                    Keyboard.ClearFocus();
                    e.Handled = true;
                }
                else if (e.Key == Key.Escape)
                {
                    UpdateAlwaysAddressLine();
                    Keyboard.ClearFocus();
                    e.Handled = true;
                }
            };
            Grid.SetColumn(_alwaysAddressInput, 1);
            addrLineGrid.Children.Add(_alwaysAddressInput);

            _alwaysAddressSiteBtn = new Border
            {
                Width = 26,
                Height = 26,
                CornerRadius = new CornerRadius(8),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                ToolTip = "Site Settings",
                VerticalAlignment = VerticalAlignment.Center,
                Child = VectorIcons.Draw(VectorIcons.SlidersPath, Palette.FrameMuted, 13, 1.55)
            };
            _alwaysAddressSiteBtn.MouseEnter += (s, e) => _alwaysAddressSiteBtn.Background = Palette.FrameWash;
            _alwaysAddressSiteBtn.MouseLeave += (s, e) => _alwaysAddressSiteBtn.Background = Brushes.Transparent;
            _alwaysAddressSiteBtn.MouseLeftButtonDown += (s, e) => { e.Handled = true; };
            _alwaysAddressSiteBtn.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (_activeTab != null)
                {
                    if (_siteCardPopup != null && _siteCardPopup.IsOpen) CloseSiteCard();
                    else ShowSiteCard(_activeTab, _alwaysAddressBar, false);
                }
            };
            Grid.SetColumn(_alwaysAddressSiteBtn, 2);
            addrLineGrid.Children.Add(_alwaysAddressSiteBtn);
            _alwaysAddressBar.Child = addrLineGrid;
            DockPanel.SetDock(_alwaysAddressBar, Dock.Top);
            sidebarDock.Children.Add(_alwaysAddressBar);

            // Pinned tabs grid (dynamic 3/4-column squares at top of column)
            _pinsPanel = new WrapPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 6),
                MinHeight = 6,
                Background = Brushes.Transparent,
                AllowDrop = true
            };
            _pinsPanel.DragOver += (s, e) =>
            {
                if (_draggedTab != null && !_draggedTab.IsPrivate) { e.Effects = DragDropEffects.Move; e.Handled = true; }
            };
            _pinsPanel.Drop += (s, e) =>
            {
                if (_draggedTab != null && !_draggedTab.IsPrivate)
                {
                    _draggedTab.Pinned = true;
                    _draggedTab.HomeUrl = _draggedTab.Url;
                    _draggedTab = null;
                    RefreshTabRows();
                    SaveCurrentSession();
                    e.Handled = true;
                }
            };
            DockPanel.SetDock(_pinsPanel, Dock.Top);
            sidebarDock.Children.Add(_pinsPanel);

            // KeepLine divider (Oriel Lines.tsx — only shown when PinnedRows is ON, with quiet Clear button on hover)
            _pinsDivider = new DockPanel
            {
                Margin = new Thickness(4, 4, 4, 6),
                Visibility = Visibility.Collapsed
            };
            _pinsDividerLine = new Border
            {
                Height = 1,
                Background = Palette.Hairline,
                VerticalAlignment = VerticalAlignment.Center
            };
            _pinsDivider.Children.Add(_pinsDividerLine);
            DockPanel.SetDock(_pinsDivider, Dock.Top);
            sidebarDock.Children.Add(_pinsDivider);

            // Optional Expandable Colored & Iconed Tab Folders
            _foldersPanel = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 2) };
            DockPanel.SetDock(_foldersPanel, Dock.Top);
            sidebarDock.Children.Add(_foldersPanel);

            // Second divider: subtle hairline separating Folders from regular Tabs, with clean vector "Tidy" button
            var tidyIcon = VectorIcons.Draw(VectorIcons.TidyPath, Palette.FrameMuted, 11.5, 1.45);
            var tidyLabel = new TextBlock
            {
                Text = "Tidy",
                FontSize = 11.5,
                Foreground = Palette.FrameMuted,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 0, 0)
            };
            var tidyRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                Margin = new Thickness(8, 0, 2, 0),
                Background = Brushes.Transparent,
                ToolTip = "Close unpinned, ungrouped tabs"
            };
            tidyRow.Children.Add(tidyIcon);
            tidyRow.Children.Add(tidyLabel);
            tidyRow.MouseEnter += (s, e) =>
            {
                tidyLabel.Foreground = Palette.Ink;
                tidyRow.Opacity = 1.0;
            };
            tidyRow.MouseLeave += (s, e) =>
            {
                tidyLabel.Foreground = Palette.FrameMuted;
                tidyRow.Opacity = 0.85;
            };
            tidyRow.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                var toClose = GetTabsForActiveSpace().Where(t => !t.Pinned && string.IsNullOrEmpty(t.GroupId)).ToList();
                CreateAndSelectTab("about:blank", false, false);
                var blankTab = _activeTab;
                foreach (var tc in toClose)
                {
                    if (tc != blankTab) CloseTab(tc);
                }
            };
            tidyRow.Opacity = 0.85;
            var foldersDivDock = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(tidyRow, Dock.Right);
            foldersDivDock.Children.Add(tidyRow);
            _foldersDividerLine = new Border { Height = 1, Background = Palette.Hairline, VerticalAlignment = VerticalAlignment.Center, Opacity = 0.65 };
            foldersDivDock.Children.Add(_foldersDividerLine);
            _foldersDivider = new Border { Margin = new Thickness(2, 6, 0, 6), Child = foldersDivDock };
            DockPanel.SetDock(_foldersDivider, Dock.Top);
            sidebarDock.Children.Add(_foldersDivider);

            // Bottom footer (Oriel Foot.tsx: 26x26 r=8 SpaceDot + Bookmarks + Extensions + Downloads + Media Player + Space toast)
            var footerStack = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 4, 0, 0) };

            _mediaPlayerCard = new Border
            {
                CornerRadius = new CornerRadius(9),
                Background = Palette.FrameTile,
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 0, 0, 6),
                Visibility = Visibility.Collapsed
            };
            footerStack.Children.Add(_mediaPlayerCard);

            // Overhauled Live Download Card — glass-layered, smoothly animated card pinned above the sidebar footer
            _downloadLiveTranslate = new TranslateTransform(0, 18);
            _downloadLiveScale = new ScaleTransform(0.97, 0.97);
            var dlCardTxGroup = new TransformGroup();
            dlCardTxGroup.Children.Add(_downloadLiveScale);
            dlCardTxGroup.Children.Add(_downloadLiveTranslate);

            _downloadLiveIconHost = new ContentControl
            {
                Width = 14,
                Height = 14,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _downloadLiveIconBadge = new Border
            {
                Width = 26,
                Height = 26,
                CornerRadius = new CornerRadius(7),
                Background = Palette.FrameWash,
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = _downloadLiveIconHost
            };

            _downloadLiveName = new TextBlock
            {
                FontSize = 11.8,
                FontWeight = FontWeights.SemiBold,
                Foreground = Palette.Ink,
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center
            };
            _downloadLiveCountText = new TextBlock
            {
                FontSize = 9.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Palette.Ink,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            _downloadLiveCountBadge = new Border
            {
                CornerRadius = new CornerRadius(6),
                Background = Palette.FrameWash,
                Padding = new Thickness(4.5, 1, 4.5, 1),
                Margin = new Thickness(5, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed,
                Child = _downloadLiveCountText
            };

            _downloadLiveMeta = new TextBlock
            {
                FontSize = 10.2,
                Foreground = Palette.Muted,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            _downloadLiveSpeed = new TextBlock
            {
                FontSize = 10.2,
                FontWeight = FontWeights.Medium,
                Foreground = Palette.Ink,
                Opacity = 0.85,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 0, 0)
            };

            var dlNameRow = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(_downloadLiveCountBadge, Dock.Right);
            dlNameRow.Children.Add(_downloadLiveCountBadge);
            dlNameRow.Children.Add(_downloadLiveName);

            var dlSubRow = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 1, 0, 0) };
            DockPanel.SetDock(_downloadLiveSpeed, Dock.Right);
            dlSubRow.Children.Add(_downloadLiveSpeed);
            dlSubRow.Children.Add(_downloadLiveMeta);

            var dlTextStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            dlTextStack.Children.Add(dlNameRow);
            dlTextStack.Children.Add(dlSubRow);

            _downloadLivePauseBtn = CreateMiniDownloadIconBtn(VectorIcons.PausePath, "Pause download", () =>
            {
                var rec = Downloads.FirstOrDefault(d => d.Id == _downloadLiveTargetId);
                if (rec == null || rec.Operation == null) return;
                ToggleDownloadPause(rec);
            });
            _downloadLivePauseBtn.Margin = new Thickness(4, 0, 0, 0);

            _downloadLiveActionBtn = CreateMiniDownloadIconBtn(VectorIcons.CloseSmallPath, "Cancel download", () =>
            {
                var rec = Downloads.FirstOrDefault(d => d.Id == _downloadLiveTargetId);
                if (rec == null) return;
                if (rec.State == "Completed")
                {
                    if (!string.IsNullOrEmpty(rec.ResultPath) && File.Exists(rec.ResultPath))
                        try { Process.Start("explorer.exe", "/select,\"" + rec.ResultPath + "\""); } catch { }
                    else
                        try { Process.Start("explorer.exe", GetEffectiveDownloadsFolder()); } catch { }
                }
                else
                {
                    CancelDownloadRecord(rec);
                }
            });
            _downloadLiveActionBtn.Margin = new Thickness(2, 0, 0, 0);

            var dlBtnsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            dlBtnsPanel.Children.Add(_downloadLivePauseBtn);
            dlBtnsPanel.Children.Add(_downloadLiveActionBtn);

            var dlTopDock = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(_downloadLiveIconBadge, Dock.Left);
            DockPanel.SetDock(dlBtnsPanel, Dock.Right);
            dlTopDock.Children.Add(_downloadLiveIconBadge);
            dlTopDock.Children.Add(dlBtnsPanel);
            dlTopDock.Children.Add(dlTextStack);

            _downloadLiveWaveTx = new TranslateTransform(0, 0);
            _downloadLiveWaveScale = new ScaleTransform(1.0, 1.0, 0, 6.0);
            var dlWaveTxGroup = new TransformGroup();
            dlWaveTxGroup.Children.Add(_downloadLiveWaveTx);
            dlWaveTxGroup.Children.Add(_downloadLiveWaveScale);

            _downloadLiveWavePath = new System.Windows.Shapes.Path
            {
                Data = GetSquigglyWaveGeometry(),
                Stroke = GetUiAccentBrush(),
                StrokeThickness = 2.6,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                IsHitTestVisible = false,
                RenderTransform = dlWaveTxGroup
            };

            _downloadLiveFill = new Border
            {
                Height = 2.8,
                CornerRadius = new CornerRadius(1.4),
                Background = GetUiAccentBrush(),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Visibility = Visibility.Collapsed
            };

            var dlClipGrid = new Grid { Height = 12, VerticalAlignment = VerticalAlignment.Center, ClipToBounds = true };
            dlClipGrid.Children.Add(_downloadLiveFill);
            dlClipGrid.Children.Add(new Canvas { Height = 12, ClipToBounds = false, Children = { _downloadLiveWavePath } });

            _downloadLiveClipHost = new Border
            {
                Height = 12,
                Width = 0,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                ClipToBounds = true,
                Child = dlClipGrid
            };

            _downloadLiveIndetCruiseTx = new TranslateTransform(0, 0);
            _downloadLiveIndetTx = new TranslateTransform(0, 0);
            _downloadLiveIndetPath = new System.Windows.Shapes.Path
            {
                Data = GetSquigglyWaveGeometry(),
                Stroke = GetUiAccentBrush(),
                StrokeThickness = 2.6,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                IsHitTestVisible = false,
                RenderTransform = _downloadLiveIndetCruiseTx
            };
            _downloadLiveIndetHost = new Border
            {
                Width = 86,
                Height = 12,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                ClipToBounds = true,
                Visibility = Visibility.Collapsed,
                RenderTransform = _downloadLiveIndetTx,
                Child = new Canvas { Height = 12, Children = { _downloadLiveIndetPath } }
            };

            var dlTrackBg = new Border
            {
                Height = 2.4,
                CornerRadius = new CornerRadius(1.2),
                Background = Palette.Hairline,
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = 0.72
            };

            var dlTrackGrid = new Grid { Height = 12, ClipToBounds = true };
            dlTrackGrid.Children.Add(dlTrackBg);
            dlTrackGrid.Children.Add(_downloadLiveClipHost);
            dlTrackGrid.Children.Add(_downloadLiveIndetHost);

            _downloadLiveTrack = new Border
            {
                Height = 12,
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 6, 0, 0),
                ClipToBounds = true,
                Child = dlTrackGrid
            };

            var dlCardStack = new StackPanel { Orientation = Orientation.Vertical };
            dlCardStack.Children.Add(dlTopDock);
            dlCardStack.Children.Add(_downloadLiveTrack);

            _downloadLiveCard = new Border
            {
                CornerRadius = new CornerRadius(12),
                Background = Palette.Ground,
                BorderBrush = Palette.CardEdge,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 9, 10, 9),
                Margin = new Thickness(0, 0, 0, 6),
                Cursor = Cursors.Hand,
                Opacity = 0,
                RenderTransformOrigin = new Point(0.5, 1.0),
                RenderTransform = dlCardTxGroup,
                Visibility = Visibility.Collapsed,
                ToolTip = "Click to open Downloads (Ctrl+J)",
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 14,
                    ShadowDepth = 3,
                    Opacity = 0.22
                },
                Child = dlCardStack
            };
            _downloadLiveCard.MouseEnter += (s, e) =>
            {
                _downloadLiveHovered = true;
                if (_downloadLiveHideTimer != null) _downloadLiveHideTimer.Stop();
                _downloadLiveCard.BorderBrush = Palette.InkGhostEdge;
            };
            _downloadLiveCard.MouseLeave += (s, e) =>
            {
                _downloadLiveHovered = false;
                _downloadLiveCard.BorderBrush = Palette.CardEdge;
                var cur = Downloads.FirstOrDefault(d => d.Id == _downloadLiveTargetId);
                if (cur != null && cur.State == "Completed")
                    ScheduleDownloadLiveCardHide();
            };
            _downloadLiveCard.MouseLeftButtonUp += (s, e) => { e.Handled = true; ShowDownloadsDrawer(); };
            footerStack.Children.Add(_downloadLiveCard);

            // Floating Capsule Space Toast (Spaces.swift:954-970 & 540-543) — floats above SpaceDot or bottom-center of page
            _spaceToastText = new TextBlock
            {
                FontSize = 11.5,
                FontWeight = FontWeights.Medium,
                Foreground = Palette.Ink,
                VerticalAlignment = VerticalAlignment.Center
            };
            _spaceToast = new Border
            {
                CornerRadius = new CornerRadius(999),
                Background = Palette.Ground,
                BorderBrush = Palette.Hairline,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 5, 12, 5),
                Margin = new Thickness(8, 4, 8, 8),
                IsHitTestVisible = false,
                Effect = new DropShadowEffect { BlurRadius = 14, ShadowDepth = 3, Opacity = 0.22, Color = Colors.Black },
                Child = _spaceToastText
            };
            _spaceToastPopup = new System.Windows.Controls.Primitives.Popup
            {
                Child = _spaceToast,
                AllowsTransparency = true,
                StaysOpen = true,
                PopupAnimation = System.Windows.Controls.Primitives.PopupAnimation.Fade
            };

            // Clean Update Ready pill banner (only visible when a newer release is found)
            var updIcon = new Border
            {
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = VectorIcons.Draw(VectorIcons.DownloadsPath, Palette.FrameMuted, 12.5, 1.5)
            };
            _updateBannerText = new TextBlock
            {
                Text = "Update ready",
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                Foreground = Palette.Ink,
                VerticalAlignment = VerticalAlignment.Center
            };
            _updateRestartBtn = new Border
            {
                CornerRadius = new CornerRadius(999),
                Background = Palette.Ink,
                Padding = new Thickness(11, 4, 11, 4),
                Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = "Restart",
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Palette.Ground
                }
            };
            _updateRestartBtn.MouseEnter += (s, e) => _updateRestartBtn.Opacity = 0.88;
            _updateRestartBtn.MouseLeave += (s, e) => _updateRestartBtn.Opacity = 1.0;
            _updateRestartBtn.MouseLeftButtonUp += async (s, e) =>
            {
                e.Handled = true;
                if (!string.IsNullOrEmpty(_pendingUpdateSetupUrl) && !string.IsNullOrEmpty(_pendingUpdateVersion))
                {
                    await DownloadAndRunUpdateAsync(_pendingUpdateSetupUrl, _pendingUpdateVersion);
                }
            };
            var updDock = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(updIcon, Dock.Left);
            DockPanel.SetDock(_updateRestartBtn, Dock.Right);
            updDock.Children.Add(updIcon);
            updDock.Children.Add(_updateRestartBtn);
            updDock.Children.Add(_updateBannerText);
            _updateBanner = new Border
            {
                CornerRadius = new CornerRadius(999),
                Background = Palette.FolderCardBg,
                BorderBrush = Palette.FolderCardBorder,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 5, 5, 5),
                Margin = new Thickness(0, 0, 0, 6),
                Visibility = Visibility.Collapsed,
                Child = updDock
            };
            footerStack.Children.Add(_updateBanner);

            // Refined sidebar footer: [Downloads+dot] [Extensions] [Bookmarks] on left | centered [Workspace ^] | quiet [Settings] on right
            var footerRow = new Grid { Height = 30, Margin = new Thickness(0, 2, 0, 0) };
            _footerDoorsWrap = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            _spaceFooterBtn = new Border
            {
                Width = 26,
                Height = 26,
                CornerRadius = new CornerRadius(8),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 2, 0),
                Cursor = Cursors.Hand,
                Visibility = Visibility.Collapsed,
                ToolTip = "Spaces (Alt+1..9)",
                Child = VectorIcons.Draw(VectorIcons.HomePath, Palette.FrameMuted, 13, 1.5)
            };
            _spaceFooterBtn.MouseEnter += (s, e) => _spaceFooterBtn.Background = Palette.FrameHover;
            _spaceFooterBtn.MouseLeave += (s, e) => _spaceFooterBtn.Background = Brushes.Transparent;
            _spaceFooterBtn.MouseLeftButtonUp += (s, e) => ShowSpacesMenu(_spaceFooterBtn);

            _dlFooterBtn = CreateVectorIconButton(VectorIcons.DownloadsPath, "Downloads (Ctrl+J)", () => ShowDownloadsDrawer());
            _dlFooterBtn.Margin = new Thickness(0, 0, 1, 0);
            _dlFooterDot = new Border
            {
                Width = 6,
                Height = 6,
                CornerRadius = new CornerRadius(3),
                Background = Palette.UpdateDot,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 3, 3, 0),
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };
            var dlHost = new Grid { VerticalAlignment = VerticalAlignment.Center };
            dlHost.Children.Add(_dlFooterBtn);
            dlHost.Children.Add(_dlFooterDot);

            _extFooterBtn = CreateVectorIconButton(VectorIcons.ExtensionPath, "Extensions", () => ShowExtensionsDrawer());
            _extFooterBtn.Margin = new Thickness(0, 0, 1, 0);
            _bmFooterBtn = CreateVectorIconButton(VectorIcons.BookmarkPath, "Bookmarks (Ctrl+Shift+B)", () => ShowBookmarksPopover(_bmFooterBtn));
            _bmFooterBtn.Margin = new Thickness(0, 0, 1, 0);
            _spaceButtonsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };

            _footerDoorsWrap.Children.Add(dlHost);
            _footerDoorsWrap.Children.Add(_spaceFooterBtn);
            _footerDoorsWrap.Children.Add(_extFooterBtn);
            _footerDoorsWrap.Children.Add(_bmFooterBtn);
            _footerDoorsWrap.Children.Add(_spaceButtonsPanel);
            footerRow.Children.Add(_footerDoorsWrap);

            // Centered Workspace Switcher pill ("Personal ⌃" / "Work ⌃") matching the reference mockup
            _spaceSwitcherLabel = new TextBlock
            {
                Text = "Personal",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = Palette.Ink,
                VerticalAlignment = VerticalAlignment.Center
            };
            _spaceSwitcherChevron = VectorIcons.Draw(VectorIcons.ChevronUpPath, Palette.FrameMuted, 9.5, 1.7);
            var swStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            swStack.Children.Add(_spaceSwitcherLabel);
            var swChevWrap = new Border { Margin = new Thickness(5, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center, Child = _spaceSwitcherChevron };
            swStack.Children.Add(swChevWrap);
            _spaceSwitcherPill = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 4, 8, 4),
                Background = Brushes.Transparent,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                ToolTip = "Switch Workspace (Alt+1..9)",
                Child = swStack
            };
            _spaceSwitcherPill.MouseEnter += (s, e) => _spaceSwitcherPill.Background = Palette.FrameHover;
            _spaceSwitcherPill.MouseLeave += (s, e) => _spaceSwitcherPill.Background = Brushes.Transparent;
            _spaceSwitcherPill.MouseLeftButtonUp += (s, e) => { e.Handled = true; ShowSpacesMenu(_spaceSwitcherPill); };
            footerRow.Children.Add(_spaceSwitcherPill);

            _settingsFooterBtn = CreateVectorIconButton(VectorIcons.SlidersPath, "Settings (Ctrl+,)", () => OpenOrSelectSettingsTab());
            _settingsFooterBtn.Margin = new Thickness(0);
            _settingsFooterBtn.HorizontalAlignment = HorizontalAlignment.Right;
            _settingsFooterBtn.VerticalAlignment = VerticalAlignment.Center;
            _settingsFooterBtn.Opacity = 0.72;
            _settingsFooterBtn.MouseEnter += (s, e) => _settingsFooterBtn.Opacity = 1.0;
            _settingsFooterBtn.MouseLeave += (s, e) => _settingsFooterBtn.Opacity = 0.72;
            footerRow.Children.Add(_settingsFooterBtn);
            footerStack.Children.Add(footerRow);

            DockPanel.SetDock(footerStack, Dock.Bottom);
            sidebarDock.Children.Add(footerStack);

            // Scrollable loose & grouped tabs list with Oriel's smooth gliding selection pill
            var tabsScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Background = Brushes.Transparent
            };
            tabsScroll.Focusable = false;
            tabsScroll.FocusVisualStyle = null;
            tabsScroll.MouseLeftButtonDown += (s, e) =>
            {
                if (e.OriginalSource == tabsScroll || e.OriginalSource == _tabsStack || e.OriginalSource == _tabsContainerGrid)
                {
                    try { DragMove(); } catch { }
                }
            };
            _tabsContainerGrid = new Grid { Background = Brushes.Transparent };
            _glidingPillTransform = new TranslateTransform(0, 0);
            _glidingTabPill = new Border
            {
                Height = 28,
                CornerRadius = new CornerRadius(9),
                Background = Palette.FrameWash,
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                RenderTransform = _glidingPillTransform
            };
            _tabsStack = new StackPanel { Orientation = Orientation.Vertical, Background = Brushes.Transparent };
            _tabsContainerGrid.Children.Add(_glidingTabPill);
            _tabsContainerGrid.Children.Add(_tabsStack);
            tabsScroll.Content = _tabsContainerGrid;
            sidebarDock.Children.Add(tabsScroll);

            sidebarContentBorder.Child = sidebarDock;
            sidebarOuterGrid.Children.Add(sidebarContentBorder);

            // Official driceroland/Search EdgeGrip (Design.swift:264): 4px capsule growing 28->40px on hover/drag
            _sidebarGripPill = new Border
            {
                Width = 4,
                Height = 28,
                CornerRadius = new CornerRadius(2),
                Background = Palette.Faint,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = 0,
                IsHitTestVisible = false
            };
            _sidebarResizeGrip = new Border
            {
                Width = 8,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Stretch,
                Background = Brushes.Transparent,
                Cursor = Cursors.SizeWE,
                Child = _sidebarGripPill
            };
            _sidebarResizeGrip.MouseEnter += (s, e) =>
            {
                if (_sidebarGripPill != null)
                {
                    _sidebarGripPill.Background = Palette.Muted;
                    _sidebarGripPill.Height = 40;
                    _sidebarGripPill.Opacity = 0.85;
                }
            };
            _sidebarResizeGrip.MouseLeave += (s, e) =>
            {
                if (_sidebarGripPill != null && !_isResizingSidebar)
                {
                    _sidebarGripPill.Background = Palette.Faint;
                    _sidebarGripPill.Height = 28;
                    _sidebarGripPill.Opacity = 0;
                }
            };
            _sidebarResizeGrip.MouseLeftButtonDown += OnSidebarResizeDown;
            _sidebarResizeGrip.MouseMove += OnSidebarResizeMove;
            _sidebarResizeGrip.MouseLeftButtonUp += OnSidebarResizeUp;
            sidebarOuterGrid.Children.Add(_sidebarResizeGrip);

            _sidebarBorder.Child = sidebarOuterGrid;
            Grid.SetRow(_sidebarBorder, 1);
            Grid.SetColumn(_sidebarBorder, 0);
            _rootGrid.Children.Add(_sidebarBorder);

            // 3. MAIN PAGE STAGE (Official Design.swift:637 — crisp 1px hairline, NO full-screen GPU DropShadowEffect!)
            var stageOuterGrid = new Grid();

            _pageCardBorder = new Border
            {
                Background = Palette.Ground,
                BorderBrush = Palette.CardEdge,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(0, 0, 8, 8),
                ClipToBounds = true,
                AllowDrop = true
            };
            _pageCardBorder.DragOver += OnStageDragOver;
            _pageCardBorder.Drop += OnStageDrop;

            var pageInnerDock = new DockPanel { LastChildFill = true };

            // Thin 2px loading line along page top when sidebar is hidden (LoadingLineWhenHidden)
            _loadingLine = new Border
            {
                Height = 2,
                Background = Palette.Ink,
                Opacity = 0.55,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Visibility = Visibility.Collapsed
            };
            DockPanel.SetDock(_loadingLine, Dock.Top);
            pageInnerDock.Children.Add(_loadingLine);

            // Optional Bookmarks Bar (Settings -> Appearance -> Show the bookmarks bar)
            _bookmarksBar = new Border
            {
                Height = 30,
                Background = Palette.Ground,
                BorderBrush = Palette.Hairline,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(8, 0, 8, 0),
                Visibility = Visibility.Collapsed
            };
            _bookmarksBarStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _bookmarksBar.Child = _bookmarksBarStack;
            DockPanel.SetDock(_bookmarksBar, Dock.Top);
            pageInnerDock.Children.Add(_bookmarksBar);

            // Curtain / Veil active banner at top of page
            _veilBanner = new Border
            {
                Background = Palette.Ink,
                Padding = new Thickness(14, 7, 14, 7),
                Visibility = Visibility.Collapsed
            };
            var veilBannerDock = new DockPanel();
            var veilDoneBtn = CreateQuietButton("Done (Esc)", "Exit element hiding mode", () => StopVeilPicking());
            DockPanel.SetDock(veilDoneBtn, Dock.Right);
            veilBannerDock.Children.Add(veilDoneBtn);
            _veilBannerText = new TextBlock
            {
                Text = "Point and click any banner, overlay, or clutter to hide it permanently on this site · ↑/↓ expand/narrow · Esc to finish",
                Foreground = Palette.Ground,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };
            veilBannerDock.Children.Add(_veilBannerText);
            _veilBanner.Child = veilBannerDock;
            DockPanel.SetDock(_veilBanner, Dock.Top);
            pageInnerDock.Children.Add(_veilBanner);

            // Password save offer banner (Vault)
            _passwordOfferBanner = new Border
            {
                Background = Palette.Wash,
                BorderBrush = Palette.Hairline,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(14, 7, 14, 7),
                Visibility = Visibility.Collapsed
            };
            var pwDock = new DockPanel();
            var pwBtns = new StackPanel { Orientation = Orientation.Horizontal };
            pwBtns.Children.Add(CreateQuietButton("Save in Vault", "Encrypt and save password locally", () =>
            {
                Store.SavePassword(_pendingSaveHost, _pendingSaveUser, _pendingSavePass);
                _passwordOfferBanner.Visibility = Visibility.Collapsed;
            }));
            pwBtns.Children.Add(CreateQuietButton("Not Now", "Dismiss", () =>
            {
                _passwordOfferBanner.Visibility = Visibility.Collapsed;
            }));
            DockPanel.SetDock(pwBtns, Dock.Right);
            pwDock.Children.Add(pwBtns);
            _passwordOfferText = new TextBlock
            {
                FontSize = 12,
                Foreground = Palette.Ink,
                VerticalAlignment = VerticalAlignment.Center
            };
            pwDock.Children.Add(_passwordOfferText);
            _passwordOfferBanner.Child = pwDock;
            DockPanel.SetDock(_passwordOfferBanner, Dock.Top);
            pageInnerDock.Children.Add(_passwordOfferBanner);

            // Stage Grid supporting single page or Split View side-by-side
            _stageGrid = new Grid { Background = Brushes.Transparent };
            _stageGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _stageGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _stageGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0, GridUnitType.Pixel) });

            _leftPaneHost = new Border { Background = Brushes.Transparent };
            _leftPaneHost.PreviewMouseDown += (s, e) =>
            {
                if (_isSplitView && _splitLeftTab != null && _activeTab != _splitLeftTab)
                {
                    _activeTab = _splitLeftTab;
                    UpdateSplitFocusBorders();
                    RefreshTabRows();
                }
            };
            Grid.SetColumn(_leftPaneHost, 0);
            _stageGrid.Children.Add(_leftPaneHost);

            _splitDivider = new GridSplitter
            {
                Width = 5,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Stretch,
                Background = Palette.Hairline,
                ShowsPreview = false,
                Visibility = Visibility.Collapsed
            };
            Grid.SetColumn(_splitDivider, 1);
            _stageGrid.Children.Add(_splitDivider);

            _rightPaneHost = new Border { Background = Brushes.Transparent, Visibility = Visibility.Collapsed };
            _rightPaneHost.PreviewMouseDown += (s, e) =>
            {
                if (_isSplitView && _splitRightTab != null && _activeTab != _splitRightTab)
                {
                    _activeTab = _splitRightTab;
                    UpdateSplitFocusBorders();
                    RefreshTabRows();
                }
            };
            Grid.SetColumn(_rightPaneHost, 2);
            _stageGrid.Children.Add(_rightPaneHost);

            var splitCloseBtn = new Border
            {
                Width = 26,
                Height = 26,
                CornerRadius = new CornerRadius(13),
                Background = Palette.CardSurface,
                BorderBrush = Palette.CardEdge,
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                ToolTip = "Close Side Panel",
                Child = VectorIcons.Draw(VectorIcons.CloseSmallPath, Palette.Ink, 10, 1.5),
                Effect = new DropShadowEffect { BlurRadius = 10, ShadowDepth = 2, Opacity = 0.25 }
            };
            splitCloseBtn.MouseEnter += (s, e) => splitCloseBtn.Background = Palette.Wash;
            splitCloseBtn.MouseLeave += (s, e) => splitCloseBtn.Background = Palette.CardSurface;
            splitCloseBtn.MouseLeftButtonDown += (s, e) => { e.Handled = true; };
            splitCloseBtn.MouseLeftButtonUp += (s, e) => { e.Handled = true; ExitSplitView(_splitLeftTab); };
            _splitClosePopup = new System.Windows.Controls.Primitives.Popup
            {
                Child = new Border { Padding = new Thickness(4), Child = splitCloseBtn },
                PlacementTarget = _rightPaneHost,
                Placement = System.Windows.Controls.Primitives.PlacementMode.Relative,
                AllowsTransparency = true,
                StaysOpen = true
            };
            _rightPaneHost.SizeChanged += (s, e) => RepositionSplitClosePopup();

            pageInnerDock.Children.Add(_stageGrid);
            _pageCardBorder.Child = pageInnerDock;
            stageOuterGrid.Children.Add(_pageCardBorder);

            // 4. FOLDED SIDEBAR LEFT-EDGE HOVER PEEK (from Search's Fold.swift)
            BuildSidebarHoverPeek(stageOuterGrid);

            // 5. FLOATING FIND BAR (Ctrl+F)
            BuildFindBar(stageOuterGrid);

            // 6. LINK PEEK OVERLAY CARD (Shift+Click on any link or external click from a pinned tab — Peek.swift)
            BuildPeekOverlay(stageOuterGrid);

            // 7. EXTENSION POPUP OVERLAY CARD
            BuildExtensionPopupOverlay(stageOuterGrid);

            // 8. FLOATING OMNIBOX & TAB SWITCHER (Ctrl+L / Ctrl+K — Search's Omnibox.swift)
            BuildOmniboxOverlay(stageOuterGrid);

            // 9. MODAL DRAWER (History, Bookmarks, Vault, Curtain, SiteStyles, Extensions, Importer, Downloads, Settings)
            BuildDrawerOverlay(stageOuterGrid);

            // 10. CTRL+TAB MRU VISUAL SWITCHER POPUP
            BuildSwitcherPopup();

            Grid.SetRow(stageOuterGrid, 1);
            Grid.SetColumn(stageOuterGrid, 1);
            _rootGrid.Children.Add(stageOuterGrid);

            Content = _rootGrid;
            ApplyLayoutPreferences();
        }

        private void BuildSidebarHoverPeek(Grid hostGrid)
        {
            // 6px invisible trigger along the left edge when sidebar is collapsed (Ctrl+S)
            _sidebarHoverHotzone = new Border
            {
                Width = 7,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Stretch,
                Background = Brushes.Transparent,
                Visibility = Visibility.Collapsed
            };
            _sidebarHoverHotzone.MouseEnter += (s, e) =>
            {
                if (Store.Prefs.SidebarCollapsed && Store.Prefs.TabLayout != "Top")
                {
                    Store.Prefs.SidebarCollapsed = false;
                    ApplyLayoutPreferences();
                }
            };
            hostGrid.Children.Add(_sidebarHoverHotzone);
        }

        private void BuildPeekOverlay(Grid hostGrid)
        {
            _peekOverlay = new Grid
            {
                Background = Brushes.Transparent,
                Visibility = Visibility.Visible
            };

            var outerStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            _peekCard = new Border
            {
                Width = 860,
                Height = 620,
                Background = Palette.CardSurface,
                BorderBrush = Palette.CardEdge,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                ClipToBounds = true,
                Effect = new DropShadowEffect { BlurRadius = 38, ShadowDepth = 12, Opacity = 0.28 }
            };

            _peekTitleText = new TextBlock { Visibility = Visibility.Collapsed };
            _peekWebHost = new Border { Background = Palette.Ground };
            _peekCard.Child = _peekWebHost;
            outerStack.Children.Add(_peekCard);

            // Oriel Peek floating right-side rail of 28x28 circular knobs (Close, Expand to Tab, Open Beside in Split)
            var knobRail = new StackPanel
            {
                Orientation = Orientation.Vertical,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(10, 6, 0, 0)
            };
            knobRail.Children.Add(CreatePeekKnob(VectorIcons.CloseSmallPath, "Close Peek (Esc)", () => ClosePeekCard()));
            knobRail.Children.Add(CreatePeekKnob(VectorIcons.WinMaximizePath, "Expand to Full Tab (Ctrl+O)", async () =>
            {
                if (_peekTab != null)
                {
                    var keep = _peekTab;
                    _peekTab = null;
                    _peekWebHost.Child = null;
                    if (_peekPopup != null) _peekPopup.IsOpen = false;
                    AttachTabEvents(keep);
                    InsertNewTab(keep, _activeTab);
                    await SelectTabAsync(keep);
                    RefreshTabRows();
                }
            }));
            knobRail.Children.Add(CreatePeekKnob(VectorIcons.SidebarPath, "Keep Beside in Split View", async () =>
            {
                if (_peekTab != null && _activeTab != null)
                {
                    var keep = _peekTab;
                    _peekTab = null;
                    _peekWebHost.Child = null;
                    if (_peekPopup != null) _peekPopup.IsOpen = false;
                    AttachTabEvents(keep);
                    InsertNewTab(keep, _activeTab);
                    await OpenTabInSplitViewAsync(keep, false);
                }
            }));
            outerStack.Children.Add(knobRail);

            _peekOverlay.Children.Add(outerStack);
            _peekPopup = new System.Windows.Controls.Primitives.Popup
            {
                Child = _peekOverlay,
                PlacementTarget = _pageCardBorder,
                Placement = System.Windows.Controls.Primitives.PlacementMode.Center,
                AllowsTransparency = true,
                StaysOpen = false,
                PopupAnimation = System.Windows.Controls.Primitives.PopupAnimation.Fade
            };
            _peekPopup.Closed += (s, e) => ClosePeekCard();
        }

        private Border CreatePeekKnob(string pathData, string tooltip, Action onClick)
        {
            var b = new Border
            {
                Width = 28,
                Height = 28,
                CornerRadius = new CornerRadius(14),
                Background = Palette.CardSurface,
                BorderBrush = Palette.CardEdge,
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 0, 8),
                Cursor = Cursors.Hand,
                ToolTip = tooltip,
                Child = VectorIcons.Draw(pathData, Palette.Ink, 11, 1.5),
                Effect = new DropShadowEffect { BlurRadius = 12, ShadowDepth = 2, Opacity = 0.22 }
            };
            b.MouseEnter += (s, e) => b.Background = Palette.Wash;
            b.MouseLeave += (s, e) => b.Background = Palette.CardSurface;
            b.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                onClick();
            };
            return b;
        }

        private async void OpenPeekCard(string url, bool isPrivate)
        {
            ClosePeekCard();
            _peekTab = new BrowserTab(url, Address.DisplayHost(url), false, isPrivate, Store.Prefs.ActiveSpaceId);
            _peekTab.StateChanged += t =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (_peekTab == t)
                        _peekTitleText.Text = "👁 Peek: " + t.DisplayTitle + "  (" + Address.DisplayHost(t.Url) + ")";
                });
            };
            _peekPopup.IsOpen = true;
            var env = await EnsureSharedEnvAsync();
            if (env == null) return;
            await _peekTab.EnsureAwakeAsync(env, _peekWebHost);
            _peekWebHost.Child = _peekTab.WebView;
        }

        private void ClosePeekCard()
        {
            if (_peekPopup != null && _peekPopup.IsOpen) _peekPopup.IsOpen = false;
            _peekWebHost.Child = null;
            if (_peekTab != null)
            {
                try { if (_peekTab.WebView != null) _peekTab.WebView.Dispose(); } catch { }
                _peekTab = null;
            }
        }

        private void BuildExtensionPopupOverlay(Grid hostGrid)
        {
            _extPopupOverlay = new Grid
            {
                Background = Palette.OverlayScrim,
                Visibility = Visibility.Collapsed
            };
            _extPopupOverlay.MouseLeftButtonDown += (s, e) =>
            {
                if (e.OriginalSource == _extPopupOverlay)
                    CloseExtensionPopup();
            };

            var card = new Border
            {
                Width = 420,
                Height = 520,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = Palette.CardSurface,
                BorderBrush = Palette.Hairline,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                ClipToBounds = true,
                Effect = new DropShadowEffect { BlurRadius = 28, ShadowDepth = 8, Opacity = 0.25 }
            };

            var dock = new DockPanel();
            var hdr = new Border
            {
                Background = Palette.Wash,
                Padding = new Thickness(12, 8, 12, 8)
            };
            var hdrDock = new DockPanel();
            var closeBtn = CreateQuietButton("✕ Close", "Close popup", () => CloseExtensionPopup());
            DockPanel.SetDock(closeBtn, Dock.Right);
            hdrDock.Children.Add(closeBtn);
            _extPopupTitle = new TextBlock
            {
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = Palette.Ink,
                VerticalAlignment = VerticalAlignment.Center
            };
            hdrDock.Children.Add(_extPopupTitle);
            hdr.Child = hdrDock;
            DockPanel.SetDock(hdr, Dock.Top);
            dock.Children.Add(hdr);

            _extPopupHost = new Border { Background = Palette.Ground };
            dock.Children.Add(_extPopupHost);
            card.Child = dock;
            _extPopupOverlay.Children.Add(card);
            _extPopupOverlay.Background = Brushes.Transparent;
            _extPopupOverlay.Visibility = Visibility.Visible;
            _extPopup = new System.Windows.Controls.Primitives.Popup
            {
                Child = _extPopupOverlay,
                PlacementTarget = _pageCardBorder,
                Placement = System.Windows.Controls.Primitives.PlacementMode.Center,
                AllowsTransparency = true,
                StaysOpen = false,
                PopupAnimation = System.Windows.Controls.Primitives.PopupAnimation.Fade
            };
            _extPopup.Closed += (s, e) => CloseExtensionPopup();
        }

        private async void OpenExtensionPopup(ExtensionInfo ext)
        {
            CloseExtensionPopup();
            SetDrawerVisible(false);
            _extPopupTitle.Text = "🧩 " + ext.Name;
            _extPopup.IsOpen = true;

            _extPopupWebView = new WebView2();
            _extPopupHost.Child = _extPopupWebView;
            var env = await EnsureSharedEnvAsync();
            if (env == null) return;
            await _extPopupWebView.EnsureCoreWebView2Async(env);

            string rel = string.IsNullOrEmpty(ext.PopupRelativePath) ? "popup.html" : ext.PopupRelativePath.TrimStart('/');
            string runId = string.IsNullOrEmpty(ext.RuntimeExtensionId) ? ext.Id : ext.RuntimeExtensionId;
            string localPopupFile = Path.Combine(ext.FolderPath, rel.Replace('/', '\\'));

            if (!string.IsNullOrEmpty(runId) && !string.IsNullOrEmpty(ext.PopupRelativePath))
            {
                _extPopupWebView.CoreWebView2.Navigate("chrome-extension://" + runId + "/" + rel);
            }
            else if (File.Exists(localPopupFile))
            {
                _extPopupWebView.CoreWebView2.Navigate(new Uri(localPopupFile).AbsoluteUri);
            }
            else
            {
                _extPopupWebView.CoreWebView2.NavigateToString(
                    "<html><body style='font:13px Segoe UI,sans-serif;padding:20px;background:#1c1c1c;color:#ededed'>" +
                    "<h3>" + ext.Name + " (v" + ext.Version + ")</h3>" +
                    "<p>This extension is active in the background and injects its content scripts / rules automatically.</p>" +
                    "<p style='color:#8c8c8c;font-size:11px'>Folder: " + ext.FolderPath + "</p></body></html>");
            }
        }

        private void CloseExtensionPopup()
        {
            if (_extPopup != null && _extPopup.IsOpen) _extPopup.IsOpen = false;
            _extPopupHost.Child = null;
            if (_extPopupWebView != null)
            {
                try { _extPopupWebView.Dispose(); } catch { }
                _extPopupWebView = null;
            }
        }

        // DRAG TAB ONTO PAGE LEFT/RIGHT EDGE TO SPLIT VIEW (from Search's TabDrag.swift & SplitView.swift)
        private void OnStageDragOver(object sender, DragEventArgs e)
        {
            if (_draggedTab != null && _draggedTab != _activeTab)
            {
                e.Effects = DragDropEffects.Move;
                e.Handled = true;
            }
        }

        private async void OnStageDrop(object sender, DragEventArgs e)
        {
            if (_draggedTab == null || _draggedTab == _activeTab) return;
            var dropped = _draggedTab;
            _draggedTab = null;

            Point pt = e.GetPosition(_pageCardBorder);
            bool dropOnLeft = pt.X < (_pageCardBorder.ActualWidth / 2.0);

            var env = await EnsureSharedEnvAsync();
            if (env == null) return;
            await dropped.EnsureAwakeAsync(env, dropOnLeft ? _leftPaneHost : _rightPaneHost);
            _isSplitView = true;
            if (dropOnLeft)
            {
                _splitLeftTab = dropped;
                _splitRightTab = _activeTab;
            }
            else
            {
                _splitLeftTab = _activeTab;
                _splitRightTab = dropped;
            }

            _stageGrid.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
            _stageGrid.ColumnDefinitions[2].Width = new GridLength(1, GridUnitType.Star);
            _splitDivider.Visibility = Visibility.Visible;
            _rightPaneHost.Visibility = Visibility.Visible;
            _leftPaneHost.Child = _splitLeftTab.WebView;
            _rightPaneHost.Child = _splitRightTab.WebView;
            _activeTab = dropped;
            UpdateSplitFocusBorders();
            RefreshTabRows();
        }

        private void BuildFindBar(Grid hostGrid)
        {
            _findBar = new Border
            {
                Background = Palette.CardSurface,
                BorderBrush = Palette.CardEdge,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(14, 5, 8, 5),
                Effect = new DropShadowEffect { BlurRadius = 20, ShadowDepth = 4, Opacity = 0.2 }
            };
            var stack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _findInput = new TextBox
            {
                Width = 190,
                Background = Brushes.Transparent,
                Foreground = Palette.Ink,
                CaretBrush = Palette.Ink,
                BorderThickness = new Thickness(0),
                FontSize = 13,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _findInput.TextChanged += async (s, e) =>
            {
                if (!string.IsNullOrEmpty(_findInput.Text))
                    await ExecuteFindOnPageAsync(_findInput.Text, true);
            };
            _findInput.KeyDown += async (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    await ExecuteFindOnPageAsync(_findInput.Text, !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
                    e.Handled = true;
                }
                else if (e.Key == Key.Escape)
                {
                    HideFindBar();
                    e.Handled = true;
                }
            };
            stack.Children.Add(_findInput);
            stack.Children.Add(CreateVectorIconButton(VectorIcons.ChevronUpPath, "Previous match (Shift+Enter / Ctrl+Shift+G)", async () => await ExecuteFindOnPageAsync(_findInput.Text, false)));
            stack.Children.Add(CreateVectorIconButton(VectorIcons.ChevronDownPath, "Next match (Enter / Ctrl+G)", async () => await ExecuteFindOnPageAsync(_findInput.Text, true)));
            stack.Children.Add(CreateVectorIconButton(VectorIcons.CloseSmallPath, "Close Find (Esc)", () => HideFindBar()));
            _findBar.Child = stack;

            _findPopup = new System.Windows.Controls.Primitives.Popup
            {
                Child = _findBar,
                PlacementTarget = _pageCardBorder,
                Placement = System.Windows.Controls.Primitives.PlacementMode.Relative,
                AllowsTransparency = true,
                StaysOpen = true,
                PopupAnimation = System.Windows.Controls.Primitives.PopupAnimation.Fade
            };
        }

        private void ShowFindBar()
        {
            if (_findPopup == null) return;
            _findBar.Background = Palette.CardSurface;
            _findBar.BorderBrush = Palette.CardEdge;
            _findInput.Foreground = Palette.Ink;
            _findInput.CaretBrush = Palette.Ink;
            RepositionFindPopup();
            _findPopup.IsOpen = true;
            FocusPopupControl(_findInput, true);
        }

        private void HideFindBar()
        {
            if (_findPopup != null && _findPopup.IsOpen) _findPopup.IsOpen = false;
            if (_activeTab != null && _activeTab.WebView != null) _activeTab.WebView.Focus();
        }

        private void RepositionFindPopup()
        {
            if (_findPopup == null || _pageCardBorder == null) return;
            double w = _pageCardBorder.ActualWidth > 0 ? _pageCardBorder.ActualWidth : 800;
            _findPopup.HorizontalOffset = Math.Max(14, w - 320);
            _findPopup.VerticalOffset = 12;
        }

        private async Task ExecuteFindOnPageAsync(string query, bool forward)
        {
            if (_activeTab == null || !_activeTab.IsWebViewInitialized || _activeTab.WebView == null) return;
            if (string.IsNullOrEmpty(query)) return;
            string escaped = query.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\u2028", "\\u2028").Replace("\u2029", "\\u2029");
            string back = forward ? "false" : "true";
            await _activeTab.WebView.CoreWebView2.ExecuteScriptAsync("window.find('" + escaped + "', false, " + back + ", true, false, true, false);");
        }

        private void BuildOmniboxOverlay(Grid hostGrid)
        {
            _omniboxOverlay = new Grid
            {
                Background = Brushes.Transparent,
                Visibility = Visibility.Visible
            };
            // Official Omnibox.swift:95-98 — 74% Ground scrim dimming the page (or 100% if FieldHidesPage is on)
            _omniboxScrim = new Border
            {
                Background = Palette.OverlayScrim,
                CornerRadius = new CornerRadius(10)
            };
            _omniboxScrim.MouseLeftButtonDown += (s, e) =>
            {
                if (e.OriginalSource == _omniboxScrim || e.OriginalSource == _omniboxOverlay)
                    HideOmnibox();
            };
            _omniboxOverlay.Children.Add(_omniboxScrim);

            // Top-anchored inside full-page overlay so offers hang below without jumping the field upward
            _omniboxContainer = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 140, 0, 0),
                Width = 560
            };

            // Official Omnibox.swift:440-512 — Breath halo behind the 560x50 field
            var fieldHost = new Grid { Height = 50 };
            _omniboxBreathScale = new ScaleTransform(1.0, 1.0);
            _omniboxBreathHalo = new Border
            {
                CornerRadius = new CornerRadius(20),
                Background = Palette.Ground,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = _omniboxBreathScale,
                IsHitTestVisible = false,
                Effect = new DropShadowEffect
                {
                    Color = Palette.Ink.Color,
                    BlurRadius = 48,
                    ShadowDepth = 0,
                    Opacity = Palette.IsDark ? 0.24 : 0.12
                }
            };
            fieldHost.Children.Add(_omniboxBreathHalo);

            _omniboxCard = new Border
            {
                Height = 50,
                Background = Palette.Ground,
                BorderBrush = Palette.Hairline,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(22, 0, 22, 0),
                Effect = new DropShadowEffect { BlurRadius = 28, ShadowDepth = 8, Opacity = 0.12, Color = Colors.Black }
            };

            var inputDock = new DockPanel { VerticalAlignment = VerticalAlignment.Center };

            _siteChipBorder = new Border
            {
                Background = Palette.Wash,
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            _siteChipText = new TextBlock
            {
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                Foreground = Palette.Ink
            };
            _siteChipBorder.Child = _siteChipText;
            DockPanel.SetDock(_siteChipBorder, Dock.Left);
            inputDock.Children.Add(_siteChipBorder);

            var inputLayer = new Grid { VerticalAlignment = VerticalAlignment.Center };
            _omniboxPlaceholder = new TextBlock
            {
                Text = "Enter a web address",
                FontSize = 15.5,
                Foreground = Palette.FrameFaint,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            _omniboxInput = new TextBox
            {
                FontSize = 15.5,
                Background = Brushes.Transparent,
                Foreground = Palette.Ink,
                CaretBrush = Palette.Ink,
                BorderThickness = new Thickness(0),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _omniboxInput.TextChanged += (s, e) =>
            {
                UpdateOmniboxPlaceholder();
                RefreshOmniboxOffers();
            };
            _omniboxInput.PreviewKeyDown += OnOmniboxPreviewKeyDown;
            inputLayer.Children.Add(_omniboxPlaceholder);
            inputLayer.Children.Add(_omniboxInput);
            inputDock.Children.Add(inputLayer);

            _omniboxCard.Child = inputDock;
            fieldHost.Children.Add(_omniboxCard);
            _omniboxContainer.Children.Add(fieldHost);

            _omniboxOffersBorder = new Border
            {
                Background = Palette.Ground,
                BorderBrush = Palette.Hairline,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Margin = new Thickness(0, 8, 0, 0),
                Padding = new Thickness(6),
                Visibility = Visibility.Collapsed,
                Effect = new DropShadowEffect { BlurRadius = 24, ShadowDepth = 6, Opacity = 0.14, Color = Colors.Black }
            };
            _omniboxOffersStack = new StackPanel { Orientation = Orientation.Vertical };
            _omniboxOffersBorder.Child = _omniboxOffersStack;
            _omniboxContainer.Children.Add(_omniboxOffersBorder);

            _omniboxOverlay.Children.Add(_omniboxContainer);
            _omniboxPopup = new System.Windows.Controls.Primitives.Popup
            {
                Child = _omniboxOverlay,
                PlacementTarget = _pageCardBorder,
                Placement = System.Windows.Controls.Primitives.PlacementMode.Relative,
                AllowsTransparency = true,
                StaysOpen = false,
                PopupAnimation = System.Windows.Controls.Primitives.PopupAnimation.Fade
            };
            _omniboxPopup.Closed += (s, e) =>
            {
                StopOmniboxBreath();
                if (_activeTab != null && _activeTab.WebView != null)
                    _activeTab.WebView.Focus();
            };
        }

        private void UpdateOmniboxPlaceholder()
        {
            if (_omniboxPlaceholder == null || _omniboxInput == null) return;
            bool empty = string.IsNullOrEmpty(_omniboxInput.Text);
            _omniboxPlaceholder.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            if (!string.IsNullOrEmpty(_activeSiteSearchName))
                _omniboxPlaceholder.Text = "Search " + _activeSiteSearchName + "…";
            else if (_omniboxIsTabSwitcherMode)
                _omniboxPlaceholder.Text = "Switch to a tab";
            else if (_omniboxIsNewTabMode)
                _omniboxPlaceholder.Text = "New tab: enter a web address";
            else
                _omniboxPlaceholder.Text = "This tab: enter a web address";
        }

        private void StartOmniboxBreath()
        {
            if (_omniboxBreathHalo == null || _omniboxBreathScale == null) return;
            _omniboxBreathHalo.Background = Palette.Ground;
            _omniboxBreathHalo.Effect = new DropShadowEffect
            {
                Color = Palette.Ink.Color,
                BlurRadius = 48,
                ShadowDepth = 0,
                Opacity = Palette.IsDark ? 0.24 : 0.12
            };
            if (Store.Prefs != null && Store.Prefs.ReduceAnimations)
            {
                _omniboxBreathScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                _omniboxBreathScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                _omniboxBreathHalo.BeginAnimation(UIElement.OpacityProperty, null);
                _omniboxBreathScale.ScaleX = 1.0;
                _omniboxBreathScale.ScaleY = 1.0;
                _omniboxBreathHalo.Opacity = 1.0;
                return;
            }
            var ease = new System.Windows.Media.Animation.SineEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseInOut };
            var scaleAnim = new System.Windows.Media.Animation.DoubleAnimation(0.97, 1.03, TimeSpan.FromSeconds(2.6))
            {
                AutoReverse = true,
                RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever,
                EasingFunction = ease
            };
            var opAnim = new System.Windows.Media.Animation.DoubleAnimation(0.65, 1.0, TimeSpan.FromSeconds(2.6))
            {
                AutoReverse = true,
                RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever,
                EasingFunction = ease
            };
            _omniboxBreathScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
            _omniboxBreathScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
            _omniboxBreathHalo.BeginAnimation(UIElement.OpacityProperty, opAnim);
        }

        private void StopOmniboxBreath()
        {
            if (_omniboxBreathScale != null)
            {
                _omniboxBreathScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                _omniboxBreathScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            }
            if (_omniboxBreathHalo != null)
                _omniboxBreathHalo.BeginAnimation(UIElement.OpacityProperty, null);
        }

        private void BuildSwitcherPopup()
        {
            _switcherStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _switcherCard = new Border
            {
                Background = Palette.MenuBg,
                BorderBrush = Palette.MenuBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(12, 10, 12, 10),
                Child = _switcherStack,
                Effect = new DropShadowEffect { BlurRadius = 28, ShadowDepth = 8, Opacity = 0.28 }
            };
            _switcherPopup = new System.Windows.Controls.Primitives.Popup
            {
                Child = _switcherCard,
                PlacementTarget = _pageCardBorder,
                Placement = System.Windows.Controls.Primitives.PlacementMode.Center,
                AllowsTransparency = true,
                StaysOpen = true,
                PopupAnimation = System.Windows.Controls.Primitives.PopupAnimation.Fade
            };
        }

        private void BuildDrawerOverlay(Grid hostGrid)
        {
            _drawerOverlay = new Grid
            {
                Background = Palette.OverlayScrim,
                Visibility = Visibility.Collapsed
            };
            _drawerOverlay.MouseLeftButtonDown += (s, e) =>
            {
                if (e.OriginalSource == _drawerOverlay)
                    SetDrawerVisible(false);
            };

            _drawerCard = new Border
            {
                Width = 640,
                MaxHeight = 650,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Background = Palette.CardSurface,
                BorderBrush = Palette.Hairline,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(20),
                Effect = new DropShadowEffect { BlurRadius = 30, ShadowDepth = 10, Opacity = 0.25 }
            };

            var dock = new DockPanel();
            var headerDock = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            var closeBtn = CreateQuietButton("Close (Esc)", "Close panel", () => SetDrawerVisible(false));
            DockPanel.SetDock(closeBtn, Dock.Right);
            headerDock.Children.Add(closeBtn);

            _drawerTitle = new TextBlock
            {
                FontSize = 18,
                FontWeight = FontWeights.SemiBold,
                Foreground = Palette.Ink,
                VerticalAlignment = VerticalAlignment.Center
            };
            headerDock.Children.Add(_drawerTitle);
            DockPanel.SetDock(headerDock, Dock.Top);
            dock.Children.Add(headerDock);

            _drawerScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            ApplyThemedScrollBarStyle(_drawerScroll);
            _drawerContent = new StackPanel { Orientation = Orientation.Vertical };
            _drawerScroll.Content = _drawerContent;
            dock.Children.Add(_drawerScroll);

            _drawerCard.Child = dock;
            _drawerOverlay.Children.Add(_drawerCard);
            _drawerOverlay.Background = Brushes.Transparent;
            _drawerOverlay.Visibility = Visibility.Visible;
            _drawerPopup = new System.Windows.Controls.Primitives.Popup
            {
                Child = _drawerOverlay,
                PlacementTarget = _pageCardBorder,
                Placement = System.Windows.Controls.Primitives.PlacementMode.Center,
                AllowsTransparency = true,
                StaysOpen = false,
                PopupAnimation = System.Windows.Controls.Primitives.PopupAnimation.Fade
            };
        }

        private void SetDrawerVisible(bool open)
        {
            if (_drawerPopup == null) return;
            if (open)
            {
                ApplyThemedScrollBarStyle(_drawerScroll);
                _drawerCard.Background = Palette.CardSurface;
                _drawerCard.BorderBrush = Palette.Hairline;
                _drawerTitle.Foreground = Palette.Ink;
            }
            if (!open) _isDownloadsDrawerOpen = false;
            _drawerPopup.IsOpen = open;
        }

        [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect, int nRightRect, int nBottomRect, int nWidthEllipse, int nHeightEllipse);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool bRedraw);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr SetFocus(IntPtr hWnd);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);
        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern bool SetProcessWorkingSetSize(IntPtr proc, IntPtr min, IntPtr max);
        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);
        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        private void TrimProcessWorkingSet(bool includeWebViewChildren = false)
        {
            try
            {
                SetProcessWorkingSetSize(GetCurrentProcess(), (IntPtr)(-1), (IntPtr)(-1));
            }
            catch { }

            if (!includeWebViewChildren || _sharedEnv == null) return;
            try
            {
                var infos = _sharedEnv.GetProcessInfos();
                if (infos == null) return;
                var pids = new List<int>();
                foreach (var info in infos)
                {
                    if (info.ProcessId > 0) pids.Add(info.ProcessId);
                }
                System.Threading.Tasks.Task.Run(() =>
                {
                    // PROCESS_SET_QUOTA (0x0100) | PROCESS_QUERY_LIMITED_INFORMATION (0x1000)
                    foreach (int pid in pids)
                    {
                        IntPtr h = IntPtr.Zero;
                        try
                        {
                            h = OpenProcess(0x1100, false, pid);
                            if (h != IntPtr.Zero)
                                SetProcessWorkingSetSize(h, (IntPtr)(-1), (IntPtr)(-1));
                        }
                        catch { }
                        finally
                        {
                            if (h != IntPtr.Zero) try { CloseHandle(h); } catch { }
                        }
                    }
                });
            }
            catch { }
        }

        private IntPtr _mainHwnd = IntPtr.Zero;
        private IntPtr _kbHookId = IntPtr.Zero;
        private LowLevelKeyboardProc _kbHookProc;

        private void InstallGlobalShortcutHook()
        {
            try
            {
                _mainHwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                if (_kbHookId != IntPtr.Zero) return;
                _kbHookProc = LowLevelKeyboardCallback;
                using (var curProc = Process.GetCurrentProcess())
                using (var curMod = curProc.MainModule)
                {
                    _kbHookId = SetWindowsHookEx(13, _kbHookProc, GetModuleHandle(curMod.ModuleName), 0);
                }
            }
            catch { }
        }

        private void UninstallGlobalShortcutHook()
        {
            if (_kbHookId != IntPtr.Zero)
            {
                try { UnhookWindowsHookEx(_kbHookId); } catch { }
                _kbHookId = IntPtr.Zero;
            }
        }

        private IntPtr LowLevelKeyboardCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && _mainHwnd != IntPtr.Zero)
            {
                int msg = wParam.ToInt32();
                if ((msg == 0x0101 || msg == 0x0105) && _switcherPopup != null && _switcherPopup.IsOpen)
                {
                    int vkUp = System.Runtime.InteropServices.Marshal.ReadInt32(lParam);
                    if (vkUp == 0x11 || vkUp == 0xA2 || vkUp == 0xA3) // Ctrl released
                    {
                        Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() => { var _ = CommitMruSwitcherAsync(); }));
                    }
                }
                if ((msg == 0x0100 || msg == 0x0104) && GetForegroundWindow() == _mainHwnd)
                {
                    int vk = System.Runtime.InteropServices.Marshal.ReadInt32(lParam);
                    bool ctrl = (GetAsyncKeyState(0x11) & 0x8000) != 0;
                    bool shift = (GetAsyncKeyState(0x10) & 0x8000) != 0;
                    bool alt = (GetAsyncKeyState(0x12) & 0x8000) != 0;

                    // 1. Alt+1..9 (Space switch) / Alt+Left/Right / Alt+D / Alt+Shift+N/L/D
                    if (alt && !ctrl)
                    {
                        if (!shift)
                        {
                            int spIdx = (vk >= 0x31 && vk <= 0x39) ? (vk - 0x31) : ((vk >= 0x61 && vk <= 0x69) ? (vk - 0x61) : -1);
                            if (spIdx >= 0)
                            {
                                int capIdx = spIdx;
                                Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() =>
                                {
                                    if (!ShouldRunShortcutOnce("A:" + (capIdx + 1))) return;
                                    if (Store.Prefs.CtrlNumbersSwitchSpaces)
                                    {
                                        var st = GetTabsForActiveSpace();
                                        int ti = (capIdx == 8 && st.Count > 0) ? st.Count - 1 : capIdx;
                                        if (ti < st.Count) { var _ = SelectTabAsync(st[ti]); }
                                    }
                                    else if (capIdx < Store.Spaces.Count)
                                    {
                                        CycleSpace(capIdx);
                                    }
                                }));
                                return (IntPtr)1;
                            }
                            if (vk == 0x25 || vk == 0x27) // Alt+Left / Alt+Right
                            {
                                bool isLeft = vk == 0x25;
                                Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() =>
                                {
                                    if (_activeTab != null && _activeTab.WebView != null)
                                    {
                                        if (isLeft && _activeTab.WebView.CanGoBack) _activeTab.WebView.GoBack();
                                        else if (!isLeft && _activeTab.WebView.CanGoForward) _activeTab.WebView.GoForward();
                                    }
                                }));
                                return (IntPtr)1;
                            }
                            if (vk == 0x44) // Alt+D
                            {
                                Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() => ShowOmnibox(false, false)));
                                return (IntPtr)1;
                            }
                        }
                        else
                        {
                            if (vk == 0x4E) { Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() => ToggleSplitView())); return (IntPtr)1; }
                            if (vk == 0x4C) { Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() => OpenOrSelectSettingsTab("passwords"))); return (IntPtr)1; }
                        }
                    }

                    // 2. Function keys: F5 (Reload), F6 (Address), F11 (FullScreen), F12 (DevTools)
                    if (!alt && !ctrl && !shift)
                    {
                        if (vk == 0x74) { Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() => { if (_activeTab != null && _activeTab.IsWebViewInitialized && _activeTab.WebView != null) _activeTab.WebView.CoreWebView2.Reload(); })); return (IntPtr)1; }
                        if (vk == 0x75) { Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() => ShowOmnibox(false, false))); return (IntPtr)1; }
                        if (vk == 0x7A) { Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() => ToggleFullScreen())); return (IntPtr)1; }
                        if (vk == 0x7B) { Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() => { if (_activeTab != null && _activeTab.IsWebViewInitialized && _activeTab.WebView != null) _activeTab.WebView.CoreWebView2.OpenDevToolsWindow(); })); return (IntPtr)1; }
                    }

                    // 3. Ctrl+<key> and Ctrl+Shift+<key> browser shortcuts (never swallows C/V/X/A/Z text editing)
                    if (ctrl && !alt)
                    {
                        if (vk == 0x09) // Ctrl+Tab / Ctrl+Shift+Tab
                        {
                            bool capSh = shift;
                            Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() => StepMruSwitcher(capSh)));
                            return (IntPtr)1;
                        }
                        if (vk == 0x21 || vk == 0x22) // Ctrl+PageUp / PageDown
                        {
                            bool up = vk == 0x21;
                            Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() => { var _ = StepAdjacentTabAsync(up); }));
                            return (IntPtr)1;
                        }
                        if (vk == 0x73) // Ctrl+F4
                        {
                            Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() => { if (_activeTab != null) CloseTab(_activeTab); }));
                            return (IntPtr)1;
                        }
                        if (!shift && vk >= 0x31 && vk <= 0x39)
                        {
                            int capIdx = vk - 0x31;
                            Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() =>
                            {
                                if (!ShouldRunShortcutOnce("C:" + (capIdx + 1))) return;
                                if (Store.Prefs.CtrlNumbersSwitchSpaces && capIdx < Store.Spaces.Count) { CycleSpace(capIdx); return; }
                                var st = GetTabsForActiveSpace();
                                int ti = (capIdx == 8 && st.Count > 0) ? st.Count - 1 : capIdx;
                                if (ti < st.Count) { var _ = SelectTabAsync(st[ti]); }
                            }));
                            return (IntPtr)1;
                        }

                        string keyStr = null;
                        if (!shift)
                        {
                            if (vk == 0x48) keyStr = "h";
                            else if (vk == 0x59) keyStr = "y";
                            else if (vk == 0xBC) keyStr = ",";
                            else if (vk == 0x54) keyStr = "t";
                            else if (vk == 0x57) keyStr = "w";
                            else if (vk == 0x4C) keyStr = "l";
                            else if (vk == 0x4B) keyStr = "k";
                            else if (vk == 0x53) keyStr = "s";
                            else if (vk == 0x46) keyStr = "f";
                            else if (vk == 0x4A) keyStr = "j";
                            else if (vk == 0x52) keyStr = "r";
                            else if (vk == 0x44) keyStr = "d";
                            else if (vk == 0xDB) keyStr = "[";
                            else if (vk == 0xDD) keyStr = "]";
                        }
                        else
                        {
                            if (vk == 0x54) keyStr = "t";
                            else if (vk == 0x4E) keyStr = "n";
                            else if (vk == 0x53) keyStr = "s";
                            else if (vk == 0x42) keyStr = "b";
                            else if (vk == 0x52) keyStr = "r";
                            else if (vk == 0x48) keyStr = "h";
                            else if (vk == 0x55) keyStr = "u";
                            else if (vk == 0x50) keyStr = "p";
                            else if (vk == 0x4A) keyStr = "j";
                            else if (vk == 0x49)
                            {
                                Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() => { if (_activeTab != null && _activeTab.IsWebViewInitialized && _activeTab.WebView != null) _activeTab.WebView.CoreWebView2.OpenDevToolsWindow(); }));
                                return (IntPtr)1;
                            }
                        }

                        if (keyStr != null)
                        {
                            string capKey = keyStr;
                            bool capSh = shift;
                            Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() =>
                            {
                                string sig = "C" + (capSh ? "S" : "") + ":" + capKey;
                                if (!ShouldRunShortcutOnce(sig)) return;
                                var _ = HandleShortcutKeyAsync(capKey, capSh);
                            }));
                            return (IntPtr)1;
                        }
                    }
                }
            }
            return CallNextHookEx(_kbHookId, nCode, wParam, lParam);
        }

        private sealed class Win32OwnerWindow : System.Windows.Forms.IWin32Window
        {
            private readonly IntPtr _hwnd;
            public Win32OwnerWindow(IntPtr hwnd) { _hwnd = hwnd; }
            public IntPtr Handle { get { return _hwnd; } }
        }

        private Win32OwnerWindow GetWin32Owner()
        {
            return new Win32OwnerWindow(new System.Windows.Interop.WindowInteropHelper(this).Handle);
        }

        // Transfers Win32 HWND focus OUT of WebView2's HwndHost into a WPF Popup control (fixes Ctrl+T / Ctrl+L / Ctrl+F / Bookmarks typing!)
        private void FocusPopupControl(UIElement el, bool selectAll = false)
        {
            if (el == null) return;
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                try
                {
                    var src = PresentationSource.FromVisual(el) as System.Windows.Interop.HwndSource;
                    if (src != null && src.Handle != IntPtr.Zero)
                    {
                        SetForegroundWindow(src.Handle);
                        SetFocus(src.Handle);
                    }
                    el.Focus();
                    Keyboard.Focus(el);
                    var tb = el as TextBox;
                    if (tb != null && selectAll) tb.SelectAll();
                }
                catch { }
            }));
        }

        private void ApplyRoundedCornersToHost(Border host)
        {
            if (host == null) return;
            var wv = host.Child as Microsoft.Web.WebView2.Wpf.WebView2;
            if (wv == null || wv.Handle == IntPtr.Zero) return;
            bool isTop = string.Equals(Store.Prefs.TabLayout, "Top", StringComparison.OrdinalIgnoreCase);
            bool showCard = Store.Prefs.PageAsCard && !isTop && (!_isFullScreen || Store.Prefs.KeepCardInFullScreen) && (!Store.Prefs.SidebarCollapsed || !Store.Prefs.SquareWhenFolded);
            if (showCard)
            {
                var source = PresentationSource.FromVisual(wv);
                double dpiX = source != null && source.CompositionTarget != null ? source.CompositionTarget.TransformToDevice.M11 : 1.0;
                double dpiY = source != null && source.CompositionTarget != null ? source.CompositionTarget.TransformToDevice.M22 : 1.0;
                int w = (int)(wv.ActualWidth * dpiX);
                int h = (int)(wv.ActualHeight * dpiY);
                int r = (int)(18 * dpiX);
                if (w > 0 && h > 0)
                {
                    IntPtr rgn = CreateRoundRectRgn(0, 0, w + 1, h + 1, r, r);
                    SetWindowRgn(wv.Handle, rgn, true);
                }
            }
            else
            {
                SetWindowRgn(wv.Handle, IntPtr.Zero, true);
            }
        }

        private void OnWindowStateChanged(object sender, EventArgs e)
        {
            if (_maxBtn != null)
            {
                string path = WindowState == WindowState.Maximized ? VectorIcons.WinRestorePath : VectorIcons.WinMaximizePath;
                _maxBtn.Child = VectorIcons.Draw(path, Palette.Muted, 12, 1.45);
            }
            if (WindowState == WindowState.Minimized)
            {
                foreach (var t in _allTabs)
                {
                    if (!t.IsAudible && !t.KeepAwake)
                    {
                        t.SetBackgroundMemoryState(true);
                        var _ = t.TrySuspendIfBackgroundAsync();
                    }
                }
                TrimProcessWorkingSet(true);
                return;
            }
            if (_activeTab != null) _activeTab.SetBackgroundMemoryState(false);
            ApplyRoundedCornersToHost(_leftPaneHost);
            ApplyRoundedCornersToHost(_rightPaneHost);
        }

        private void ToggleFullScreen()
        {
            SetFullScreen(!_isFullScreen, false);
        }

        private Rect _preFullScreenBounds = Rect.Empty;
        private void SetFullScreen(bool enter, bool fromWebElement)
        {
            if (enter == _isFullScreen) return;
            if (enter)
            {
                _preFullScreenState = WindowState;
                _preFullScreenBounds = new Rect(Left, Top, Width, Height);
                _isFullScreen = true;
                _topTabBarBorder.Visibility = Visibility.Collapsed;
                _rootGrid.RowDefinitions[0].Height = new GridLength(0);

                // Cover the entire physical monitor (including wacOS top bar & dock), just like Brave/Chrome F11
                WindowStyle = WindowStyle.None;
                WindowState = WindowState.Normal;
                try
                {
                    var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                    var scr = System.Windows.Forms.Screen.FromHandle(hwnd);
                    var src = PresentationSource.FromVisual(this);
                    double dx = (src != null && src.CompositionTarget != null) ? src.CompositionTarget.TransformToDevice.M11 : 1.0;
                    double dy = (src != null && src.CompositionTarget != null) ? src.CompositionTarget.TransformToDevice.M22 : 1.0;
                    Left = scr.Bounds.Left / dx;
                    Top = scr.Bounds.Top / dy;
                    Width = scr.Bounds.Width / dx;
                    Height = scr.Bounds.Height / dy;
                }
                catch { WindowState = WindowState.Maximized; }

                ApplyLayoutPreferences();
                if (fromWebElement)
                {
                    if (_sidebarBorder != null) _sidebarBorder.Visibility = Visibility.Collapsed;
                    if (_sidebarHoverHotzone != null) _sidebarHoverHotzone.Visibility = Visibility.Collapsed;
                    if (_pageCardBorder != null)
                    {
                        _pageCardBorder.CornerRadius = new CornerRadius(0);
                        _pageCardBorder.Margin = new Thickness(0);
                        _pageCardBorder.BorderThickness = new Thickness(0);
                    }
                    ApplyRoundedCornersToHost(_leftPaneHost);
                    ApplyRoundedCornersToHost(_rightPaneHost);
                }
            }
            else
            {
                _isFullScreen = false;
                WindowStyle = WindowStyle.SingleBorderWindow;
                _topTabBarBorder.Visibility = Visibility.Visible;
                _rootGrid.RowDefinitions[0].Height = new GridLength(GetTopBarHeight());
                if (!_preFullScreenBounds.IsEmpty)
                {
                    Left = _preFullScreenBounds.Left;
                    Top = _preFullScreenBounds.Top;
                    Width = _preFullScreenBounds.Width;
                    Height = _preFullScreenBounds.Height;
                }
                WindowState = _preFullScreenState;
                ApplyLayoutPreferences();
            }
        }

        private void ToggleSidebarFold()
        {
            if (Store.Prefs.CtrlSMakesIconsOnly && !string.Equals(Store.Prefs.TabLayout, "Top", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(Store.Prefs.TabLayout, "IconsOnly", StringComparison.OrdinalIgnoreCase))
                    Store.Prefs.TabLayout = "Left";
                else
                    Store.Prefs.TabLayout = "IconsOnly";
                Store.Prefs.SidebarCollapsed = false;
                Store.SavePrefs();
                ApplyLayoutPreferences();
                return;
            }

            bool nextCollapsed = !Store.Prefs.SidebarCollapsed;
            Store.Prefs.SidebarCollapsed = nextCollapsed;
            Store.SavePrefs();

            bool isTop = string.Equals(Store.Prefs.TabLayout, "Top", StringComparison.OrdinalIgnoreCase);
            if (!isTop && Store.Prefs.SlideSidebar && !Store.Prefs.ReduceAnimations && _sidebarBorder != null)
            {
                bool isIconsOnly = string.Equals(Store.Prefs.TabLayout, "IconsOnly", StringComparison.OrdinalIgnoreCase);
                double targetW = isIconsOnly ? 52 : (Store.Prefs.SidebarWidth >= 176 && Store.Prefs.SidebarWidth <= 440 ? Store.Prefs.SidebarWidth : 232);

                _sidebarBorder.BeginAnimation(FrameworkElement.WidthProperty, null);
                if (nextCollapsed)
                {
                    double startW = _sidebarBorder.ActualWidth > 0 ? _sidebarBorder.ActualWidth : targetW;
                    var anim = new DoubleAnimation(startW, 0, TimeSpan.FromMilliseconds(200))
                    {
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    };
                    anim.Completed += (s, e) =>
                    {
                        if (Store.Prefs.SidebarCollapsed)
                        {
                            _sidebarBorder.Visibility = Visibility.Collapsed;
                            _sidebarBorder.BeginAnimation(FrameworkElement.WidthProperty, null);
                            _sidebarBorder.Width = targetW;
                            _sidebarHoverHotzone.Visibility = Visibility.Visible;
                            if (Store.Prefs.PageAsCard) _pageCardBorder.Margin = new Thickness(8, 0, 8, 8);
                        }
                    };
                    _sidebarBorder.BeginAnimation(FrameworkElement.WidthProperty, anim);
                }
                else
                {
                    bool isRight = string.Equals(Store.Prefs.TabLayout, "Right", StringComparison.OrdinalIgnoreCase);
                    if (Store.Prefs.PageAsCard) _pageCardBorder.Margin = isRight ? new Thickness(8, 0, 0, 8) : new Thickness(0, 0, 8, 8);
                    _sidebarBorder.Width = 0;
                    _sidebarBorder.Visibility = Visibility.Visible;
                    _sidebarHoverHotzone.Visibility = Visibility.Collapsed;
                    var anim = new DoubleAnimation(0, targetW, TimeSpan.FromMilliseconds(200))
                    {
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    };
                    anim.Completed += (s, e) =>
                    {
                        if (!Store.Prefs.SidebarCollapsed)
                        {
                            _sidebarBorder.BeginAnimation(FrameworkElement.WidthProperty, null);
                            _sidebarBorder.Width = targetW;
                        }
                    };
                    _sidebarBorder.BeginAnimation(FrameworkElement.WidthProperty, anim);
                }
                return;
            }

            ApplyLayoutPreferences();
        }

        private void OnSidebarResizeDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                Store.Prefs.SidebarWidth = 232;
                if (string.Equals(Store.Prefs.TabLayout, "IconsOnly", StringComparison.OrdinalIgnoreCase))
                    Store.Prefs.TabLayout = "Left";
                Store.SavePrefs();
                ApplyLayoutPreferences();
                e.Handled = true;
                return;
            }
            _isResizingSidebar = true;
            _resizeStartScreen = PointToScreen(e.GetPosition(this));
            _resizeStartWidth = _sidebarBorder.ActualWidth > 0 ? _sidebarBorder.ActualWidth : Store.Prefs.SidebarWidth;
            _sidebarResizeGrip.CaptureMouse();
            e.Handled = true;
        }

        private void OnSidebarResizeMove(object sender, MouseEventArgs e)
        {
            if (!_isResizingSidebar) return;
            Point cur = PointToScreen(e.GetPosition(this));
            var src = PresentationSource.FromVisual(this);
            double dpiX = (src != null && src.CompositionTarget != null) ? src.CompositionTarget.TransformToDevice.M11 : 1.0;
            bool isRight = string.Equals(Store.Prefs.TabLayout, "Right", StringComparison.OrdinalIgnoreCase);
            double delta = (isRight ? (_resizeStartScreen.X - cur.X) : (cur.X - _resizeStartScreen.X)) / dpiX;
            double next = _resizeStartWidth + delta;
            if (Store.Prefs.NarrowToIcons && next < 200)
            {
                if (!string.Equals(Store.Prefs.TabLayout, "IconsOnly", StringComparison.OrdinalIgnoreCase))
                {
                    Store.Prefs.TabLayout = "IconsOnly";
                    ApplyLayoutPreferences();
                }
                return;
            }
            if (string.Equals(Store.Prefs.TabLayout, "IconsOnly", StringComparison.OrdinalIgnoreCase) && next >= 200)
            {
                Store.Prefs.TabLayout = "Left";
                ApplyLayoutPreferences();
            }
            double clamped = Math.Round(Math.Max(176, Math.Min(440, next)));
            if (Math.Abs(_sidebarBorder.Width - clamped) < 0.5) return;
            Store.Prefs.SidebarWidth = clamped;
            _sidebarBorder.Width = clamped;
            // Smoothly resize existing pin squares in-place without rebuilding the entire sidebar visual tree!
            if (_pinsPanel != null && _pinsPanel.Children.Count > 0)
            {
                double cellW = GetDynamicPinCellWidth(_pinsPanel.Children.Count);
                foreach (var child in _pinsPanel.Children)
                {
                    var sq = child as Border;
                    if (sq != null) sq.Width = cellW;
                }
            }
        }

        private void OnSidebarResizeUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isResizingSidebar) return;
            _isResizingSidebar = false;
            _sidebarResizeGrip.ReleaseMouseCapture();
            if (_sidebarGripPill != null && !_sidebarResizeGrip.IsMouseOver)
            {
                _sidebarGripPill.Background = Palette.Faint;
                _sidebarGripPill.Height = 28;
                _sidebarGripPill.Opacity = 0;
            }
            Store.SavePrefs();
            ApplyLayoutPreferences();
            e.Handled = true;
        }

        private void SetWindowBorderColor()
        {
            try
            {
                var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                if (hwnd == IntPtr.Zero) return;
                // DWMWA_BORDER_COLOR (34), COLORREF = 0x00BBGGRR
                int colorRef = Palette.IsDark ? 0x00262626 : 0x00E0E0E0;
                DwmSetWindowAttribute(hwnd, 34, ref colorRef, sizeof(int));
            }
            catch { }
            ApplyChromeThemeBrush();
        }

        private static Color ParseHexColor(string hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex)) return fallback;
            string s = hex.Trim().TrimStart('#');
            if (s.Length != 6) return fallback;
            try
            {
                byte r = Convert.ToByte(s.Substring(0, 2), 16);
                byte g = Convert.ToByte(s.Substring(2, 2), 16);
                byte b = Convert.ToByte(s.Substring(4, 2), 16);
                return Color.FromRgb(r, g, b);
            }
            catch { return fallback; }
        }

        private static Color ToneThemeColor(Color c, bool dark, bool night, double intensity)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            if (night && !dark) { r = r * 0.9 + 0.08; g = g * 0.9 + 0.08; b = b * 0.9 + 0.08; }
            double k = dark ? (night ? 0.8 : 0.42) : 1.0;
            r *= k; g *= k; b *= k;
            double inten = Math.Max(0.0, Math.Min(1.0, intensity));
            if (inten < 0.999)
            {
                double br = dark ? (28.0 / 255.0) : 1.0;
                double bg = dark ? (28.0 / 255.0) : 1.0;
                double bb = dark ? (28.0 / 255.0) : 1.0;
                r = r * inten + br * (1.0 - inten);
                g = g * inten + bg * (1.0 - inten);
                b = b * inten + bb * (1.0 - inten);
            }
            return Color.FromRgb(
                (byte)Math.Round(Math.Max(0, Math.Min(1, r)) * 255),
                (byte)Math.Round(Math.Max(0, Math.Min(1, g)) * 255),
                (byte)Math.Round(Math.Max(0, Math.Min(1, b)) * 255));
        }

        private static double ExtractJsonNumber(string json, string key, double fallback)
        {
            if (string.IsNullOrEmpty(json)) return fallback;
            var m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*(-?[0-9]+(?:\\.[0-9]+)?)");
            double v;
            if (m.Success && double.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v))
                return v;
            return fallback;
        }

        private static Color BlendColor(Color baseC, Color tintC, double amount)
        {
            double t = Math.Max(0.0, Math.Min(1.0, amount));
            return Color.FromRgb(
                (byte)Math.Round(baseC.R * (1.0 - t) + tintC.R * t),
                (byte)Math.Round(baseC.G * (1.0 - t) + tintC.G * t),
                (byte)Math.Round(baseC.B * (1.0 - t) + tintC.B * t));
        }

        private static bool TryGetSpaceColorSpec(string key, out Color c1, out Color c2, out bool isGradient)
        {
            isGradient = false;
            c1 = Colors.Transparent;
            c2 = Colors.Transparent;
            switch ((key ?? "").ToLowerInvariant())
            {
                case "blue": c1 = Color.FromRgb(0x3B, 0x82, 0xF6); return true;
                case "green": c1 = Color.FromRgb(0x2E, 0xAD, 0x6B); return true;
                case "orange": c1 = Color.FromRgb(0xF5, 0x9E, 0x2D); return true;
                case "red": c1 = Color.FromRgb(0xE6, 0x53, 0x63); return true;
                case "purple": c1 = Color.FromRgb(0x9B, 0x6B, 0xF2); return true;
                case "sunset": c1 = Color.FromRgb(0xE8, 0x9B, 0x46); c2 = Color.FromRgb(0xE4, 0x6B, 0x84); isGradient = true; return true;
                case "ocean": c1 = Color.FromRgb(0x1D, 0xB9, 0xA6); c2 = Color.FromRgb(0x3B, 0x9E, 0xE8); isGradient = true; return true;
                case "mint": c1 = Color.FromRgb(0x7E, 0xC8, 0x5A); c2 = Color.FromRgb(0x22, 0xB8, 0x88); isGradient = true; return true;
                case "berry": c1 = Color.FromRgb(0xA8, 0x75, 0xF2); c2 = Color.FromRgb(0xE5, 0x73, 0x99); isGradient = true; return true;
                case "sky": c1 = Color.FromRgb(0x25, 0xB6, 0xD9); c2 = Color.FromRgb(0x5E, 0x8C, 0xF4); isGradient = true; return true;
                case "amber": c1 = Color.FromRgb(0xE5, 0x7E, 0x48); c2 = Color.FromRgb(0xE4, 0xAE, 0x3C); isGradient = true; return true;
                default: return false;
            }
        }

        private void ApplyChromeThemeBrush()
        {
            if (_topTabBarBorder == null || _sidebarBorder == null) return;
            var sp = (Store.Spaces != null && Store.Prefs != null)
                ? Store.Spaces.FirstOrDefault(s => string.Equals(s.Id, Store.Prefs.ActiveSpaceId, StringComparison.OrdinalIgnoreCase))
                : null;
            Color c1, c2;
            bool isGrad;
            if (sp != null && TryGetSpaceColorSpec(sp.ColorKey, out c1, out c2, out isGrad))
            {
                string st = (sp.ColorStrength ?? "Subtle").ToLowerInvariant();
                double amt = st == "vivid" ? 0.62 : (st == "rich" ? 0.38 : 0.20);
                Color frameBase = Palette.Frame.Color;
                if (isGrad)
                    Background = new LinearGradientBrush(BlendColor(frameBase, c1, amt), BlendColor(frameBase, c2, amt), 135.0);
                else
                    Background = new SolidColorBrush(BlendColor(frameBase, c1, amt));
                _topTabBarBorder.Background = Brushes.Transparent;
                _sidebarBorder.Background = Brushes.Transparent;
                return;
            }

            // Spread Home Background (Solid colour or Gradient) to the side panel & top bar
            // with a distinctive deeper shade so chrome stays clearly separated from the page.
            string ht = Store.Prefs != null && !string.IsNullOrEmpty(Store.Prefs.HomeThemeId) ? Store.Prefs.HomeThemeId : "off";
            if (ht == "solid" || ht == "gradient")
            {
                string tuning = Store.Prefs != null ? (Store.Prefs.HomeTuningJson ?? "") : "";
                double intensity = 1.0;
                var im = Regex.Match(tuning, "\"intensity\"\\s*:\\s*([0-9\\.]+)");
                if (im.Success) double.TryParse(im.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out intensity);
                intensity = Math.Max(0.0, Math.Min(1.0, intensity));

                Color frameBase = Palette.Frame.Color;
                Color shadeTarget = Palette.IsDark ? Color.FromRgb(10, 10, 12) : Color.FromRgb(28, 28, 32);
                double shadeDepth = Palette.IsDark ? 0.30 : 0.14;
                double chromeStrength = intensity * 0.78;

                if (ht == "solid")
                {
                    string hex = ExtractJsonValue(tuning, "solid");
                    Color raw = ParseHexColor(hex, Palette.Ground.Color);
                    Color tinted = BlendColor(frameBase, raw, chromeStrength);
                    Color distinctive = BlendColor(tinted, shadeTarget, shadeDepth);
                    Background = new SolidColorBrush(distinctive);
                    _topTabBarBorder.Background = Brushes.Transparent;
                    _sidebarBorder.Background = Brushes.Transparent;
                    return;
                }
                else if (ht == "gradient")
                {
                    string hexA = ExtractJsonValue(tuning, "gradientA");
                    string hexB = ExtractJsonValue(tuning, "gradientB");
                    Color rawA = ParseHexColor(hexA, Palette.Ground.Color);
                    Color rawB = ParseHexColor(hexB, Palette.Frame.Color);
                    Color ca = BlendColor(BlendColor(frameBase, rawA, chromeStrength), shadeTarget, shadeDepth);
                    Color cb = BlendColor(BlendColor(frameBase, rawB, chromeStrength), shadeTarget, shadeDepth);
                    double angle = 150.0;
                    var am = Regex.Match(tuning, "\"angle\"\\s*:\\s*([0-9\\.]+)");
                    if (am.Success) double.TryParse(am.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out angle);
                    Background = new LinearGradientBrush(ca, cb, angle);
                    _topTabBarBorder.Background = Brushes.Transparent;
                    _sidebarBorder.Background = Brushes.Transparent;
                    return;
                }
            }

            Background = Palette.Frame;
            _topTabBarBorder.Background = Palette.Frame;
            _sidebarBorder.Background = Palette.Frame;
        }

        private Task<CoreWebView2Environment> EnsureSharedEnvAsync()
        {
            if (_sharedEnv != null) return Task.FromResult(_sharedEnv);
            if (_sharedEnvTask != null) return _sharedEnvTask;
            _sharedEnvTask = CreateSharedEnvCoreAsync();
            return _sharedEnvTask;
        }

        private async Task<CoreWebView2Environment> CreateSharedEnvCoreAsync()
        {
            try
            {
                string browserArgs = BrowserTab.BuildLeanWebViewArgs(Store.Prefs != null && Store.Prefs.BlockWebRtcLeaks);
                var options = new CoreWebView2EnvironmentOptions
                {
                    AdditionalBrowserArguments = browserArgs,
                    AllowSingleSignOnUsingOSPrimaryAccount = false,
                    AreBrowserExtensionsEnabled = true
                };
                _sharedEnv = await CoreWebView2Environment.CreateAsync(null, Store.WebViewDataDir, options);
                return _sharedEnv;
            }
            catch (Exception ex)
            {
                _sharedEnvTask = null;
                MessageBox.Show("WebView2 failed to initialize: " + ex.Message, "Find Browser", MessageBoxButton.OK, MessageBoxImage.Error);
                return null;
            }
        }

        private bool ShouldRenderNativeBlankTab(BrowserTab tab)
        {
            if (tab == null || _isSplitView) return false;
            if (!string.Equals(tab.Url, "about:blank", StringComparison.OrdinalIgnoreCase)) return false;
            string ht = Store.Prefs != null && !string.IsNullOrEmpty(Store.Prefs.HomeThemeId) ? Store.Prefs.HomeThemeId : "off";
            return ht == "off" || ht == "solid" || ht == "gradient" || ht == "custom";
        }

        private void EnsureNativeBlankStageBuilt()
        {
            if (_nativeBlankStage != null) return;

            _nativeBlankStage = new Grid { ClipToBounds = true };
            _blankBgBorder = new Border { Background = Palette.Ground };
            _nativeBlankStage.Children.Add(_blankBgBorder);

            _blankBgImage = new Image
            {
                Stretch = Stretch.UniformToFill,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            _nativeBlankStage.Children.Add(_blankBgImage);

            _blankBgVeil = new Border
            {
                Background = Palette.Ground,
                Opacity = 0,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            _nativeBlankStage.Children.Add(_blankBgVeil);

            var centerStack = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(14, 0, 14, 60),
                Width = 560,
                MaxWidth = 560
            };

            _blankWordmarkImage = new Image
            {
                Height = 68,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 10),
                IsHitTestVisible = false,
                Effect = new DropShadowEffect { BlurRadius = 20, ShadowDepth = 4, Opacity = 0.22, Color = Colors.Black }
            };
            RenderOptions.SetBitmapScalingMode(_blankWordmarkImage, BitmapScalingMode.HighQuality);
            centerStack.Children.Add(_blankWordmarkImage);

            _blankGreetingText = new TextBlock
            {
                Text = PickBlankGreeting(),
                FontFamily = new FontFamily("Palatino Linotype, Book Antiqua, Georgia, Serif"),
                FontStyle = FontStyles.Italic,
                FontSize = 18,
                Foreground = Palette.Ink,
                Opacity = 0.52,
                TextWrapping = TextWrapping.Wrap,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 16),
                IsHitTestVisible = false
            };
            centerStack.Children.Add(_blankGreetingText);

            var fieldHost = new Grid { Height = 50 };
            _blankBreathScale = new ScaleTransform(1.0, 1.0);
            _blankBreathHalo = new Border
            {
                CornerRadius = new CornerRadius(20),
                Background = Palette.Ground,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = _blankBreathScale,
                IsHitTestVisible = false
            };
            fieldHost.Children.Add(_blankBreathHalo);

            _blankFieldCard = new Border
            {
                Height = 50,
                Background = Palette.Ground,
                BorderBrush = Palette.Hairline,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(22, 0, 22, 0),
                Effect = new DropShadowEffect { BlurRadius = 24, ShadowDepth = 6, Opacity = 0.08, Color = Colors.Black }
            };

            var inputGrid = new Grid { VerticalAlignment = VerticalAlignment.Center };
            _blankPlaceholder = new TextBlock
            {
                Text = "Enter a web address",
                FontSize = 15.5,
                Foreground = Palette.FrameFaint,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            _blankInput = new TextBox
            {
                FontSize = 15.5,
                Background = Brushes.Transparent,
                Foreground = Palette.Ink,
                CaretBrush = Palette.Ink,
                BorderThickness = new Thickness(0),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _blankInput.TextChanged += (s, e) =>
            {
                string txt = _blankInput.Text ?? "";
                _blankPlaceholder.Visibility = string.IsNullOrEmpty(txt) ? Visibility.Visible : Visibility.Collapsed;
                // Official PERF-NOTES.md warmBlank trick: start warming WebView2 on the VERY FIRST keystroke typed!
                if (!string.IsNullOrEmpty(txt) && _sharedEnv == null && _sharedEnvTask == null)
                {
                    var _ = EnsureSharedEnvAsync();
                }
                RefreshBlankOffers();
            };
            _blankInput.PreviewKeyDown += OnBlankInputKeyDown;
            inputGrid.Children.Add(_blankPlaceholder);
            inputGrid.Children.Add(_blankInput);
            _blankFieldCard.Child = inputGrid;
            fieldHost.Children.Add(_blankFieldCard);
            centerStack.Children.Add(fieldHost);

            _blankOffersBorder = new Border
            {
                Background = Palette.Ground,
                BorderBrush = Palette.Hairline,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Margin = new Thickness(0, 8, 0, 0),
                Padding = new Thickness(6),
                Visibility = Visibility.Collapsed,
                Effect = new DropShadowEffect { BlurRadius = 20, ShadowDepth = 6, Opacity = 0.10, Color = Colors.Black }
            };
            _blankOffersStack = new StackPanel { Orientation = Orientation.Vertical };
            _blankOffersBorder.Child = _blankOffersStack;
            centerStack.Children.Add(_blankOffersBorder);

            _blankHomeGrid = new WrapPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 14, 0, 0),
                Visibility = Visibility.Collapsed
            };
            centerStack.Children.Add(_blankHomeGrid);

            _nativeBlankStage.Children.Add(centerStack);
            _nativeBlankStage.MouseLeftButtonDown += (s, e) =>
            {
                if (e.OriginalSource == _nativeBlankStage || e.OriginalSource == _blankBgBorder)
                {
                    if (_blankInput != null) _blankInput.Focus();
                }
            };
        }

        private static string PickBlankGreeting()
        {
            string[] lines = new[]
            {
                "one step at a time.",
                "make today count.",
                "crush today's work.",
                "less noise, more progress.",
                "small wins add up.",
                "stay sharp, stay calm.",
                "build something good.",
                "focus on what matters.",
                "keep it moving."
            };
            return lines[_greetingRng.Next(lines.Length)];
        }

        private void RefreshNativeBlankStageVisuals(bool clearInput = false)
        {
            if (_nativeBlankStage == null) return;
            string ht = Store.Prefs != null && !string.IsNullOrEmpty(Store.Prefs.HomeThemeId) ? Store.Prefs.HomeThemeId : "off";
            string tuning = Store.Prefs != null ? (Store.Prefs.HomeTuningJson ?? "") : "";
            double intensity = 1.0;
            var im = Regex.Match(tuning, "\"intensity\"\\s*:\\s*([0-9\\.]+)");
            if (im.Success) double.TryParse(im.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out intensity);
            intensity = Math.Max(0.0, Math.Min(1.0, intensity));

            _blankBgImage.Visibility = Visibility.Collapsed;
            _blankBgVeil.Visibility = Visibility.Collapsed;
            _blankBgBorder.Background = Palette.Ground;

            bool isThemed = false;
            Color wordmarkTintA = Colors.White;
            Color wordmarkTintB = Colors.White;
            bool hasWordmarkTint = false;
            if (ht == "solid")
            {
                string hex = ExtractJsonValue(tuning, "solid");
                Color c = ParseHexColor(hex, Palette.Ground.Color);
                _blankBgBorder.Background = new SolidColorBrush(BlendColor(Palette.Ground.Color, c, intensity));
                wordmarkTintA = c;
                wordmarkTintB = c;
                hasWordmarkTint = true;
                isThemed = true;
            }
            else if (ht == "gradient")
            {
                string hexA = ExtractJsonValue(tuning, "gradientA");
                string hexB = ExtractJsonValue(tuning, "gradientB");
                Color rawA = ParseHexColor(hexA, Palette.Ground.Color);
                Color rawB = ParseHexColor(hexB, Palette.Frame.Color);
                Color ca = BlendColor(Palette.Ground.Color, rawA, intensity);
                Color cb = BlendColor(Palette.Ground.Color, rawB, intensity);
                double angle = 150.0;
                var am = Regex.Match(tuning, "\"angle\"\\s*:\\s*([0-9\\.]+)");
                if (am.Success) double.TryParse(am.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out angle);
                _blankBgBorder.Background = new LinearGradientBrush(ca, cb, angle);
                wordmarkTintA = rawA;
                wordmarkTintB = rawB;
                hasWordmarkTint = true;
                isThemed = true;
            }
            else if (ht == "custom")
            {
                string imgPath = Store.Prefs != null ? Store.Prefs.HomeImagePath : "";
                if (!string.IsNullOrEmpty(imgPath) && File.Exists(imgPath))
                {
                    try
                    {
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.UriSource = new Uri(imgPath, UriKind.Absolute);
                        bmp.EndInit();
                        bmp.Freeze();
                        _blankBgImage.Source = bmp;
                        _blankBgImage.Visibility = Visibility.Visible;
                        _blankBgVeil.Background = Palette.Ground;
                        _blankBgVeil.Opacity = Math.Max(0.0, 1.0 - intensity);
                        _blankBgVeil.Visibility = _blankBgVeil.Opacity > 0.01 ? Visibility.Visible : Visibility.Collapsed;
                        isThemed = true;
                    }
                    catch { }
                }
            }

            if (!hasWordmarkTint)
            {
                Color fc = Palette.Frame.Color;
                int sat = Math.Max(fc.R, Math.Max(fc.G, fc.B)) - Math.Min(fc.R, Math.Min(fc.G, fc.B));
                if (sat > 12)
                {
                    wordmarkTintA = fc;
                    wordmarkTintB = fc;
                    hasWordmarkTint = true;
                }
            }
            UpdateBlankWordmarkTint(wordmarkTintA, wordmarkTintB, hasWordmarkTint);

            _blankFieldCard.Background = Palette.Ground;
            _blankFieldCard.BorderBrush = Palette.Hairline;
            if (_blankGreetingText != null)
            {
                _blankGreetingText.Foreground = Palette.Ink;
                if (clearInput) _blankGreetingText.Text = PickBlankGreeting();
            }
            _blankInput.Foreground = Palette.Ink;
            _blankInput.CaretBrush = Palette.Ink;
            _blankPlaceholder.Foreground = Palette.FrameFaint;
            _blankOffersBorder.Background = Palette.Ground;
            _blankOffersBorder.BorderBrush = Palette.Hairline;

            // Breath halo only when unthemed (official Omnibox.swift:155)
            _blankBreathHalo.Background = Palette.Ground;
            if (isThemed)
            {
                _blankBreathHalo.Visibility = Visibility.Collapsed;
                _blankBreathScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                _blankBreathScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                _blankBreathHalo.BeginAnimation(UIElement.OpacityProperty, null);
            }
            else
            {
                _blankBreathHalo.Visibility = Visibility.Visible;
                _blankBreathHalo.Effect = new DropShadowEffect
                {
                    Color = Palette.Ink.Color,
                    BlurRadius = 46,
                    ShadowDepth = 0,
                    Opacity = Palette.IsDark ? 0.18 : 0.09
                };
                if (Store.Prefs != null && Store.Prefs.ReduceAnimations)
                {
                    _blankBreathScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    _blankBreathScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    _blankBreathHalo.BeginAnimation(UIElement.OpacityProperty, null);
                    _blankBreathScale.ScaleX = 1.0;
                    _blankBreathScale.ScaleY = 1.0;
                    _blankBreathHalo.Opacity = 1.0;
                }
                else
                {
                    var ease = new System.Windows.Media.Animation.SineEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseInOut };
                    var sa = new System.Windows.Media.Animation.DoubleAnimation(0.97, 1.03, TimeSpan.FromSeconds(2.6)) { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever, EasingFunction = ease };
                    var oa = new System.Windows.Media.Animation.DoubleAnimation(0.65, 1.0, TimeSpan.FromSeconds(2.6)) { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever, EasingFunction = ease };
                    _blankBreathScale.BeginAnimation(ScaleTransform.ScaleXProperty, sa);
                    _blankBreathScale.BeginAnimation(ScaleTransform.ScaleYProperty, sa);
                    _blankBreathHalo.BeginAnimation(UIElement.OpacityProperty, oa);
                }
            }

            // Optional Home Bookmarks Grid
            _blankHomeGrid.Children.Clear();
            if (Store.Prefs != null && Store.Prefs.ShowHomeBookmarksOnNewTab && Store.Bookmarks.Count > 0)
            {
                foreach (var bm in Store.Bookmarks.Take(8))
                {
                    string u = bm.Url;
                    string letter = string.IsNullOrEmpty(bm.Title) ? "•" : bm.Title.Substring(0, 1).ToUpperInvariant();
                    var tile = new Border
                    {
                        Width = 132,
                        Height = 46,
                        CornerRadius = new CornerRadius(12),
                        Background = Palette.Ground,
                        BorderBrush = Palette.Hairline,
                        BorderThickness = new Thickness(1),
                        Margin = new Thickness(0, 0, 8, 8),
                        Padding = new Thickness(10, 0, 10, 0),
                        Cursor = Cursors.Hand
                    };
                    var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                    sp.Children.Add(new Border
                    {
                        Width = 18, Height = 18, CornerRadius = new CornerRadius(5),
                        Background = Palette.InkMarkBg, Margin = new Thickness(0, 0, 8, 0),
                        Child = new TextBlock { Text = letter, FontSize = 10, Foreground = Palette.Ink, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                    });
                    sp.Children.Add(new TextBlock { Text = bm.Title, FontSize = 12, Foreground = Palette.Muted, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 84, VerticalAlignment = VerticalAlignment.Center });
                    tile.Child = sp;
                    tile.MouseEnter += (s, e) => tile.Background = Palette.Hover;
                    tile.MouseLeave += (s, e) => tile.Background = Palette.Ground;
                    tile.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (_activeTab != null) _activeTab.Navigate(u); };
                    _blankHomeGrid.Children.Add(tile);
                }
                _blankHomeGrid.Visibility = Visibility.Visible;
            }
            else
            {
                _blankHomeGrid.Visibility = Visibility.Collapsed;
            }

            if (clearInput && _blankInput != null)
            {
                _blankInput.Text = "";
                _blankPlaceholder.Visibility = Visibility.Visible;
                _blankOffersBorder.Visibility = Visibility.Collapsed;
            }
        }

        private void RefreshBlankOffers()
        {
            if (_blankOffersStack == null || _blankOffersBorder == null || _blankInput == null) return;
            _blankOffersStack.Children.Clear();
            _blankOfferActions.Clear();
            _blankSelectedOffer = -1;

            string q = (_blankInput.Text ?? "").Trim();
            if (string.IsNullOrEmpty(q))
            {
                _blankOffersBorder.Visibility = Visibility.Collapsed;
                return;
            }

            string parsed = Address.TryParseUrl(q);
            if (parsed != null)
            {
                AddBlankOfferRow("→  Go to " + Address.Pretty(parsed), "Open Address", () => { if (_activeTab != null) _activeTab.Navigate(parsed); });
            }
            else
            {
                AddBlankOfferRow("⌕  Search " + Store.Prefs.SearchEngineName + " for \"" + q + "\"", "Web Search", () => { if (_activeTab != null) _activeTab.Navigate(q); });
            }

            foreach (var bm in Store.Bookmarks.Where(b => b.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 || b.Url.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).Take(3))
            {
                string u = bm.Url;
                AddBlankOfferRow("★  " + bm.Title, Address.DisplayHost(u), () => { if (_activeTab != null) _activeTab.Navigate(u); });
            }
            foreach (var h in Store.History.Where(x => x.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 || x.Url.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).Take(4))
            {
                string u = h.Url;
                AddBlankOfferRow("🕘  " + h.Title, Address.DisplayHost(u), () => { if (_activeTab != null) _activeTab.Navigate(u); });
            }

            _blankOffersBorder.Visibility = _blankOfferActions.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (_blankOfferActions.Count > 0)
            {
                _blankSelectedOffer = 0;
                HighlightBlankOffer();
            }
        }

        private void AddBlankOfferRow(string title, string sub, Action onPick)
        {
            var row = new Border
            {
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(12, 8, 12, 8),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand
            };
            var dock = new DockPanel();
            var subTxt = new TextBlock { Text = sub, FontSize = 11.5, Foreground = Palette.Muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            DockPanel.SetDock(subTxt, Dock.Right);
            dock.Children.Add(subTxt);
            dock.Children.Add(new TextBlock { Text = title, FontSize = 13.5, Foreground = Palette.Ink, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
            row.Child = dock;

            int idx = _blankOfferActions.Count;
            _blankOfferActions.Add(onPick);
            row.MouseEnter += (s, e) => { _blankSelectedOffer = idx; HighlightBlankOffer(); };
            row.MouseLeftButtonDown += (s, e) => { e.Handled = true; onPick(); };
            _blankOffersStack.Children.Add(row);
        }

        private void HighlightBlankOffer()
        {
            for (int i = 0; i < _blankOffersStack.Children.Count; i++)
            {
                var b = _blankOffersStack.Children[i] as Border;
                if (b != null) b.Background = (i == _blankSelectedOffer) ? Palette.Wash : Brushes.Transparent;
            }
        }

        private void OnBlankInputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Down && _blankOfferActions.Count > 0)
            {
                _blankSelectedOffer = (_blankSelectedOffer + 1) % _blankOfferActions.Count;
                HighlightBlankOffer();
                e.Handled = true;
            }
            else if (e.Key == Key.Up && _blankOfferActions.Count > 0)
            {
                _blankSelectedOffer = (_blankSelectedOffer - 1 + _blankOfferActions.Count) % _blankOfferActions.Count;
                HighlightBlankOffer();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                _blankInput.Text = "";
                _blankOffersBorder.Visibility = Visibility.Collapsed;
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                string txt = (_blankInput.Text ?? "").Trim();
                if (string.IsNullOrEmpty(txt)) { e.Handled = true; return; }
                if (TryRunAddressBarCommand(txt)) { e.Handled = true; return; }
                if (_blankSelectedOffer >= 0 && _blankSelectedOffer < _blankOfferActions.Count)
                    _blankOfferActions[_blankSelectedOffer]();
                else if (_activeTab != null)
                    _activeTab.Navigate(txt);
                e.Handled = true;
            }
        }

        private async void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                int pref = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(hwnd, 33, ref pref, sizeof(int));
                SetWindowBorderColor();
                InstallGlobalShortcutHook();
            }
            catch { }
            _leftPaneHost.SizeChanged += (s2, e2) => ApplyRoundedCornersToHost(_leftPaneHost);
            _rightPaneHost.SizeChanged += (s2, e2) => ApplyRoundedCornersToHost(_rightPaneHost);
            EnsureNativeBlankStageBuilt();

            if (Store.SessionTabs != null && Store.SessionTabs.Count > 0)
            {
                foreach (var st in Store.SessionTabs)
                {
                    // StartWithFreshWindow: keep pinned & grouped tabs; discard loose unpinned tabs
                    if (Store.Prefs.StartWithFreshWindow && !st.Pinned && string.IsNullOrEmpty(st.GroupId))
                        continue;

                    var tab = new BrowserTab(st.Url, st.Title, st.Pinned, false, string.IsNullOrEmpty(st.SpaceId) ? "default" : st.SpaceId, st.GroupId)
                    {
                        Id = string.IsNullOrEmpty(st.Id) ? Guid.NewGuid().ToString("N") : st.Id,
                        KeepAwake = st.KeepAwake,
                        FaviconUrl = st.FaviconUrl,
                        HomeUrl = st.Url,
                        CustomLetter = st.CustomLetter,
                        CustomTitle = st.CustomTitle,
                        KeepInEverySpace = st.KeepInEverySpace
                    };
                    AttachTabEvents(tab);
                    _allTabs.Add(tab);
                }
            }

            var currentSpaceTabs = GetTabsForActiveSpace();
            if (currentSpaceTabs.Count == 0)
            {
                var welcomeTab = new BrowserTab("about:blank", "New Tab", false, false, Store.Prefs.ActiveSpaceId);
                AttachTabEvents(welcomeTab);
                _allTabs.Add(welcomeTab);
                currentSpaceTabs = GetTabsForActiveSpace();
            }

            var toSelect = currentSpaceTabs.FirstOrDefault(t => t.Id == Store.Prefs.ActiveTabId) ?? currentSpaceTabs[0];
            await SelectTabAsync(toSelect);
            RefreshSpaceHeader();
            RefreshTabRows();
            await Task.Delay(1500);
            TrimProcessWorkingSet();
        }

        private static void SafeSetClipboardText(string text)
        {
            if (text == null) text = "";
            for (int i = 0; i < 3; i++)
            {
                try
                {
                    // copy: false avoids the ~5s OLE clipboard flush stall on Windows 11
                    Clipboard.SetDataObject(text, false);
                    return;
                }
                catch
                {
                    if (i < 2) System.Threading.Thread.Sleep(10);
                }
            }
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (Downloads.Any(d => d.State == "Downloading..."))
            {
                var dlRes = MessageBox.Show("A download is still in progress. Quit Search anyway?", "Download in Progress", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (dlRes != MessageBoxResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
            }
            if (Store.Prefs.ConfirmBeforeQuitting && _allTabs.Count > 0)
            {
                var res = MessageBox.Show("Close Search and all open tabs?", "Quit Search", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res != MessageBoxResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
            }
            foreach (var t in _allTabs)
            {
                if (t.IsPrivate) t.CleanupPrivateStorage();
            }
            BrowserTab.CleanupSharedPrivateSession();
            UninstallGlobalShortcutHook();
            System.Windows.Interop.ComponentDispatcher.ThreadPreprocessMessage -= OnThreadPreprocessMessage;
            BenchServer.Stop();
            SaveCurrentSession();
        }

        private void SaveCurrentSession()
        {
            var list = _allTabs.Where(t => !t.IsPrivate).Select(t => new SavedTabState
            {
                Id = t.Id,
                Title = t.Title,
                Url = t.Url,
                FaviconUrl = t.FaviconUrl,
                Pinned = t.Pinned,
                KeepAwake = t.KeepAwake,
                SpaceId = t.SpaceId,
                GroupId = t.GroupId,
                CustomLetter = t.CustomLetter,
                CustomTitle = t.CustomTitle,
                KeepInEverySpace = t.KeepInEverySpace
            }).ToList();
            Store.SaveSession(list);
            if (Store.Prefs.SyncEnabled) FolderSync.PushToSyncFolder();
            if (_activeTab != null && !_activeTab.IsPrivate)
            {
                Store.Prefs.ActiveTabId = _activeTab.Id;
                Store.SavePrefs();
            }
        }

        private List<BrowserTab> GetTabsForActiveSpace()
        {
            string sp = Store.Prefs.ActiveSpaceId ?? "default";
            return _allTabs.Where(t => t.KeepInEverySpace || string.Equals(t.SpaceId, sp, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        private DispatcherTimer _refreshCoalesceTimer;
        private void ScheduleRefreshTabRows()
        {
            if (_refreshCoalesceTimer == null)
            {
                _refreshCoalesceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(45) };
                _refreshCoalesceTimer.Tick += (s, e) =>
                {
                    _refreshCoalesceTimer.Stop();
                    RefreshTabRows();
                };
            }
            if (!_refreshCoalesceTimer.IsEnabled)
                _refreshCoalesceTimer.Start();
        }

        private DispatcherTimer _saveSessionTimer;
        private void ScheduleSaveSession()
        {
            if (_saveSessionTimer == null)
            {
                _saveSessionTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) };
                _saveSessionTimer.Tick += (s, e) =>
                {
                    _saveSessionTimer.Stop();
                    SaveCurrentSession();
                };
            }
            _saveSessionTimer.Stop();
            _saveSessionTimer.Start();
        }

        private void AttachTabEvents(BrowserTab tab)
        {
            tab.StateChanged += t =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    ScheduleRefreshTabRows();
                    UpdateMediaPlayerCard();
                    if (t == _activeTab)
                    {
                        Title = t.DisplayTitle + " — Search";
                        UpdateHelmButtons();
                        UpdateBookmarkDoorIcon();
                        UpdateAlwaysAddressLine();
                        // If active native-blank tab just navigated to a real page, seamlessly wake WebView2 now!
                        if (!t.IsWebViewInitialized && !ShouldRenderNativeBlankTab(t))
                        {
                            var _ = SelectTabAsync(t);
                        }
                    }
                    ScheduleSaveSession();
                });
            };

            tab.NewTabRequested += (opener, url) =>
            {
                Dispatcher.InvokeAsync(() => CreateAndSelectTab(url, false, opener.IsPrivate, opener.GroupId, opener, false));
            };

            tab.PeekRequested += (opener, url) =>
            {
                Dispatcher.InvokeAsync(() => OpenPeekCard(url, opener.IsPrivate));
            };

            tab.WebMessageReceived += (t, json) =>
            {
                Dispatcher.InvokeAsync(async () => await HandleTabWebMessageAsync(t, json));
            };
            tab.FullScreenRequested += (t, isFs) =>
            {
                Dispatcher.InvokeAsync(() => SetFullScreen(isFs, true));
            };
        }

        private async Task HandleTabWebMessageAsync(BrowserTab tab, string json)
        {
            string type = ExtractJsonValue(json, "type");
            if (type == "veilPicked")
            {
                string selector = ExtractJsonValue(json, "selector");
                string label = ExtractJsonValue(json, "label");
                string note = ExtractJsonValue(json, "note");
                string host = Address.DisplayHost(tab.Url);
                if (!string.IsNullOrEmpty(host) && !string.IsNullOrEmpty(selector))
                {
                    PageFeatures.AddVeil(host, selector, label, note);
                    await tab.ApplySiteStyleSheetsAsync();
                    _veilBannerText.Text = "Hid \"" + label + "\" on " + host + " · Click another element or press Esc when done (Ctrl+Z to undo)";
                }
            }
            else if (type == "veilOff")
            {
                tab.IsVeilPicking = false;
                _veilBanner.Visibility = Visibility.Collapsed;
            }
            else if (type == "peekLink")
            {
                string trigger = ExtractJsonValue(json, "trigger");
                string prefTrig = (Store.Prefs.PeekTrigger ?? "Shift-click").ToLowerInvariant();
                if (prefTrig == "off" || !Store.Prefs.PeekEnabled) return;
                bool ok = (prefTrig == "shift-click" && trigger == "shift")
                    || (prefTrig == "alt-shift-click" && trigger == "alt-shift")
                    || (prefTrig == "ctrl-alt-click" && trigger == "ctrl-alt")
                    || string.IsNullOrEmpty(trigger);
                if (!ok) return;
                string url = ExtractJsonValue(json, "url");
                if (!string.IsNullOrEmpty(url))
                {
                    OpenPeekCard(url, tab.IsPrivate);
                }
            }
            else if (type == "altLink")
            {
                if (!Store.Prefs.AltClickOpensSplitView) return;
                string url = ExtractJsonValue(json, "url");
                if (!string.IsNullOrEmpty(url))
                {
                    var splitTab = new BrowserTab(url, Address.DisplayHost(url), false, tab.IsPrivate, Store.Prefs.ActiveSpaceId, tab.GroupId) { OpenerTab = tab };
                    AttachTabEvents(splitTab);
                    InsertNewTab(splitTab, tab);
                    await OpenTabInSplitViewAsync(splitTab, false);
                }
            }
            else if (type == "readProgress")
            {
                var m = Regex.Match(json, "\"value\"\\s*:\\s*([0-9.]+)");
                double val;
                if (m.Success && double.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out val))
                {
                    tab.ReadProgress = Math.Max(0, Math.Min(1, val));
                    if (tab == _activeTab && Store.Prefs.ShowReadingProgress)
                        RefreshTabRows();
                }
            }
            else if (type == "historyOpen")
            {
                if (tab.Url == null || !tab.Url.StartsWith("find://history", StringComparison.OrdinalIgnoreCase)) return;
                string url = ExtractJsonValue(json, "url");
                bool newTab = json.Contains("\"newTab\":true");
                if (!string.IsNullOrEmpty(url))
                {
                    if (newTab) CreateAndSelectTab(url, false);
                    else tab.Navigate(url);
                }
            }
            else if (type == "historyRemove")
            {
                if (tab.Url == null || !tab.Url.StartsWith("find://history", StringComparison.OrdinalIgnoreCase)) return;
                string url = ExtractJsonValue(json, "url");
                if (!string.IsNullOrEmpty(url))
                {
                    Store.History.RemoveAll(h => string.Equals(h.Url, url, StringComparison.OrdinalIgnoreCase));
                    Store.SaveHistory();
                }
            }
            else if (type == "historyClear")
            {
                if (tab.Url == null || !tab.Url.StartsWith("find://history", StringComparison.OrdinalIgnoreCase)) return;
                Store.History.Clear();
                Store.SaveHistory();
                tab.RenderHistoryTab();
            }
            else if (type == "cwsInstall")
            {
                string pageHost = Address.DisplayHost(tab.Url);
                if (!string.Equals(pageHost, "chromewebstore.google.com", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(pageHost, "chrome.google.com", StringComparison.OrdinalIgnoreCase))
                    return;
                string url = ExtractJsonValue(json, "url");
                string extId = CrxInstaller.ExtractExtensionId(url);
                if (!string.IsNullOrEmpty(url) && !string.IsNullOrEmpty(extId))
                {
                    if (MessageBox.Show("Install Chrome extension \"" + extId + "\" from the Chrome Web Store?", "Search Extensions", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                        return;
                    try
                    {
                        var info = await CrxInstaller.InstallFromWebStoreAsync(url);
                        if (tab.IsWebViewInitialized && tab.WebView != null)
                        {
                            var method = tab.WebView.CoreWebView2.Profile.GetType().GetMethod("AddBrowserExtensionAsync");
                            if (method != null)
                            {
                                dynamic task = method.Invoke(tab.WebView.CoreWebView2.Profile, new object[] { info.FolderPath });
                                if (task != null) await task;
                            }
                        }
                        ShowExtensionsDrawer();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Could not install Chrome extension: " + ex.Message, "Search Extensions", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            else if (type == "setupPref")
            {
                string k = ExtractJsonValue(json, "key");
                string v = ExtractJsonValue(json, "value");
                if (k == "TabLayout") { Store.Prefs.TabLayout = v; Store.SavePrefs(); ApplyLayoutPreferences(false); }
                else if (k == "AlwaysShowAddressBar") { Store.Prefs.AlwaysShowAddressBar = (v == "true"); Store.SavePrefs(); ApplyLayoutPreferences(false); }
                else if (k == "Appearance") { Store.Prefs.Appearance = v; Store.SavePrefs(); ApplyLayoutPreferences(false); }
                else if (k == "WindowButtonsStyle") { Store.Prefs.WindowButtonsStyle = v; Store.SavePrefs(); ApplyCaptionButtonStyle(); }
                else if (k == "SearchEngine")
                {
                    Store.Prefs.SearchEngineName = v;
                    if (v == "Google") Store.Prefs.SearchEngineUrl = "https://www.google.com/search?q=";
                    else if (v == "DuckDuckGo") Store.Prefs.SearchEngineUrl = "https://duckduckgo.com/?q=";
                    else if (v == "Bing") Store.Prefs.SearchEngineUrl = "https://www.bing.com/search?q=";
                    else if (v == "Perplexity") Store.Prefs.SearchEngineUrl = "https://www.perplexity.ai/search?q=";
                    else if (v == "Kagi") Store.Prefs.SearchEngineUrl = "https://kagi.com/search?q=";
                    Store.SavePrefs();
                }
            }
            else if (type == "setupImport")
            {
                var list = BrowserImporter.ImportFromInstalledBrowsers();
                string msg = list.Count == 0
                    ? "No new bookmarks found in installed browsers."
                    : "Imported: " + string.Join(", ", list.Select(x => x.BrowserName + " (" + x.BookmarksImported + ")"));
                if (tab.WebView != null && tab.IsWebViewInitialized)
                {
                    string esc = msg.Replace("\\", "\\\\").Replace("'", "\\'");
                    await tab.WebView.CoreWebView2.ExecuteScriptAsync("if(window.__onSetupImported) window.__onSetupImported('" + esc + "');");
                }
            }
            else if (type == "setupFinish")
            {
                Store.Prefs.SetupCompleted = true;
                Store.SavePrefs();
                CloseTab(tab, false);
            }
            else if (type == "vaultFillUser")
            {
                if (!Store.Prefs.FillInSignIns) return;
                if (tab.Url == null || (!tab.Url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                    !tab.Url.StartsWith("http://localhost", StringComparison.OrdinalIgnoreCase) &&
                    !tab.Url.StartsWith("http://127.0.0.1", StringComparison.OrdinalIgnoreCase)))
                    return;
                string user = ExtractJsonValue(json, "user");
                string host = Address.DisplayHost(tab.Url);
                var login = Store.GetLoginsForHost(host).FirstOrDefault(l => string.Equals(l.User, user, StringComparison.OrdinalIgnoreCase));
                if (login != null)
                {
                    if (Store.Prefs.WindowsHelloForVault && !WindowsHelloVerifier.VerifyUser(this)) return;
                    await FillSavedLoginAsync(login);
                }
            }
            else if (type == "loginSubmitted")
            {
                if (tab.IsPrivate || !Store.Prefs.OfferToSavePasswords) return;
                if (tab.Url == null || (!tab.Url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                    !tab.Url.StartsWith("http://localhost", StringComparison.OrdinalIgnoreCase) &&
                    !tab.Url.StartsWith("http://127.0.0.1", StringComparison.OrdinalIgnoreCase)))
                    return;
                string actualHost = Address.DisplayHost(tab.Url);
                string user = ExtractJsonValue(json, "user");
                string pass = ExtractJsonValue(json, "pass");
                if (!string.IsNullOrEmpty(actualHost) && !string.IsNullOrEmpty(user) && !string.IsNullOrEmpty(pass))
                {
                    _pendingSaveHost = Store.NormalizeHost(actualHost);
                    _pendingSaveUser = user;
                    _pendingSavePass = pass;
                    _passwordOfferText.Text = "Save password for " + user + " on " + _pendingSaveHost + " in Windows encrypted Vault?";
                    _passwordOfferBanner.Visibility = Visibility.Visible;
                }
            }
            else if (type == "shortcut")
            {
                string key = ExtractJsonValue(json, "key");
                bool shift = json.Contains("\"shift\":true");
                bool ctrl = !json.Contains("\"ctrl\":false");
                bool alt = json.Contains("\"alt\":true");
                string sig = (ctrl ? "C" : "") + (alt ? "A" : "") + (shift ? "S" : "") + ":" + key;
                if (!ShouldRunShortcutOnce(sig)) return;
                if (key == "escape")
                {
                    HandleEscapeKey();
                    return;
                }
                if (key == "f11")
                {
                    ToggleFullScreen();
                    return;
                }
                if (key == "f12" || (ctrl && shift && key == "i"))
                {
                    if (_activeTab != null && _activeTab.IsWebViewInitialized && _activeTab.WebView != null)
                        _activeTab.WebView.CoreWebView2.OpenDevToolsWindow();
                    return;
                }
                if (key == "f5")
                {
                    if (_activeTab != null && _activeTab.IsWebViewInitialized && _activeTab.WebView != null)
                    {
                        if (ctrl || shift) await _activeTab.WebView.CoreWebView2.ExecuteScriptAsync("location.reload(true)");
                        else _activeTab.WebView.CoreWebView2.Reload();
                    }
                    return;
                }
                if (key == "f6" || (alt && key == "d"))
                {
                    ShowOmnibox(false, false);
                    return;
                }
                if (key == "f3")
                {
                    if (_findPopup != null && _findPopup.IsOpen && !string.IsNullOrEmpty(_findInput.Text))
                        await ExecuteFindOnPageAsync(_findInput.Text, !shift);
                    else
                        ShowFindBar();
                    return;
                }
                if (ctrl && key == "f4")
                {
                    if (_activeTab != null) CloseTab(_activeTab);
                    return;
                }
                if (ctrl && (key == "tab" || key == "pagedown" || key == "pageup"))
                {
                    if (key == "tab") StepMruSwitcher(shift);
                    else await StepAdjacentTabAsync(key == "pageup");
                    return;
                }
                if (alt && !ctrl && !shift && key == "home")
                {
                    if (_activeTab != null && _activeTab.Pinned && !string.IsNullOrEmpty(_activeTab.HomeUrl))
                        _activeTab.Navigate(_activeTab.HomeUrl);
                    return;
                }
                if (alt && shift && !ctrl && (key == "arrowleft" || key == "arrowright"))
                {
                    FocusSplitPane(key == "arrowleft");
                    return;
                }
                if (alt && !ctrl && !shift && key.Length == 1 && key[0] >= '1' && key[0] <= '9')
                {
                    int spIdx = key[0] - '1';
                    if (Store.Prefs.CtrlNumbersSwitchSpaces)
                    {
                        var spTabs = GetTabsForActiveSpace();
                        if (spIdx == 8 && spTabs.Count > 0) spIdx = spTabs.Count - 1;
                        if (spIdx < spTabs.Count) await SelectTabAsync(spTabs[spIdx]);
                    }
                    else if (spIdx < Store.Spaces.Count)
                    {
                        CycleSpace(spIdx);
                    }
                    return;
                }
                if (alt && !ctrl && !shift && (key == "arrowleft" || key == "arrowright"))
                {
                    if (_activeTab != null && _activeTab.WebView != null)
                    {
                        if (key == "arrowleft" && _activeTab.WebView.CanGoBack) _activeTab.WebView.GoBack();
                        else if (key == "arrowright" && _activeTab.WebView.CanGoForward) _activeTab.WebView.GoForward();
                    }
                    return;
                }
                if (alt && shift && key == "n")
                {
                    ToggleSplitView();
                    return;
                }
                if (alt && shift && key == "l")
                {
                    OpenOrSelectSettingsTab("passwords");
                    return;
                }
                if (alt && shift && key == "c")
                {
                    if (_activeTab != null && !string.IsNullOrEmpty(_activeTab.Url))
                        SafeSetClipboardText(CleanLink.Clean(_activeTab.Url, true));
                    return;
                }
                if (alt && shift && key == "d")
                {
                    if (_activeTab != null)
                    {
                        PageFeatures.ToggleDuskForSite(Address.DisplayHost(_activeTab.Url));
                        await _activeTab.ApplySiteStyleSheetsAsync();
                    }
                    return;
                }
                if (ctrl && !alt && !shift && key.Length == 1 && key[0] >= '1' && key[0] <= '9')
                {
                    int idx = key[0] - '1';
                    if (Store.Prefs.CtrlNumbersSwitchSpaces && idx < Store.Spaces.Count)
                    {
                        CycleSpace(idx);
                        return;
                    }
                    var spaceTabs = GetTabsForActiveSpace();
                    if (idx == 8 && spaceTabs.Count > 0) idx = spaceTabs.Count - 1;
                    if (idx < spaceTabs.Count) await SelectTabAsync(spaceTabs[idx]);
                    return;
                }
                await HandleShortcutKeyAsync(key, shift);
            }
            else if (type == "navigate")
            {
                if (!string.Equals(tab.Url, "about:blank", StringComparison.OrdinalIgnoreCase)) return;
                string text = ExtractJsonValue(json, "text");
                if (!string.IsNullOrWhiteSpace(text))
                    tab.Navigate(text);
            }
            else if (type == "openSettings")
            {
                if (!string.Equals(tab.Url, "about:blank", StringComparison.OrdinalIgnoreCase)) return;
                OpenOrSelectSettingsTab("general");
            }
            else if (type == "settingsAction")
            {
                if (tab.Url == null || !tab.Url.StartsWith("find://settings", StringComparison.OrdinalIgnoreCase)) return;
                string action = ExtractJsonValue(json, "action");
                string arg = ExtractJsonValue(json, "arg");
                string sec = ExtractJsonValue(json, "sec");
                int scrollY = 0;
                var sm = Regex.Match(json, "\"scrollY\"\\s*:\\s*(\\d+)");
                if (sm.Success) int.TryParse(sm.Groups[1].Value, out scrollY);
                await HandleSettingsTabActionAsync(tab, action, arg, string.IsNullOrEmpty(sec) ? "general" : sec, scrollY);
            }
        }

        private async Task HandleSettingsTabActionAsync(BrowserTab settingsTab, string action, string arg, string sec = "general", int scrollY = 0)
        {
            switch (action)
            {
                case "togglePref":
                    {
                        var prop = typeof(AppPreferences).GetProperty(arg ?? "");
                        if (prop != null && prop.PropertyType == typeof(bool))
                        {
                            bool cur = (bool)prop.GetValue(Store.Prefs, null);
                            prop.SetValue(Store.Prefs, !cur, null);
                            if (arg == "BenchServerEnabled")
                            {
                                if (!cur) BenchServer.Start(this); else BenchServer.Stop();
                            }
                            else if (arg == "PeekEnabled")
                            {
                                Store.Prefs.PinsOpenExternalInPeek = !cur;
                            }
                            Store.SavePrefs();
                            ApplyLayoutPreferences(false);
                        }
                    }
                    break;
                case "setPref":
                    {
                        int eq = (arg ?? "").IndexOf('=');
                        if (eq > 0)
                        {
                            string pName = arg.Substring(0, eq);
                            string pVal = arg.Substring(eq + 1);
                            var prop = typeof(AppPreferences).GetProperty(pName);
                            if (prop != null)
                            {
                                if (prop.PropertyType == typeof(bool))
                                    prop.SetValue(Store.Prefs, string.Equals(pVal, "true", StringComparison.OrdinalIgnoreCase), null);
                                else if (prop.PropertyType == typeof(string))
                                    prop.SetValue(Store.Prefs, pVal, null);

                                if (pName == "SearchEngineName")
                                {
                                    Store.Prefs.SearchEngineUrl = Address.GetSearchEngineUrl(pVal);
                                }
                                else if (pName == "SleepLevel")
                                {
                                    Store.Prefs.AutoSleepMinutes = pVal == "Never" ? 99999 : pVal == "Later" ? 120 : pVal == "Sooner" ? 10 : 30;
                                }
                                else if (pName == "PeekTrigger")
                                {
                                    Store.Prefs.PeekEnabled = !string.Equals(pVal, "Off", StringComparison.OrdinalIgnoreCase);
                                }
                                Store.SavePrefs();
                                ApplyLayoutPreferences(false);
                                settingsTab.RenderSettingsTab(sec, scrollY);
                            }
                        }
                    }
                    break;
                case "saveHomeTheme":
                case "saveHomeThemeReload":
                    {
                        string themeId = ExtractJsonValue(arg ?? "", "theme");
                        bool shuf = (arg ?? "").Contains("\"shuffle\":true");
                        var tm = Regex.Match(arg ?? "", "\"tuning\"\\s*:\\s*(\\{[^}]*\\})");
                        if (!string.IsNullOrEmpty(themeId)) Store.Prefs.HomeThemeId = themeId;
                        if (tm.Success) Store.Prefs.HomeTuningJson = tm.Groups[1].Value;
                        Store.Prefs.HomeShuffle = shuf;
                        Store.SavePrefs();
                        ApplyChromeThemeBrush();
                        RefreshNativeBlankStageVisuals();
                        foreach (var bt in _allTabs)
                        {
                            if (bt.Url == "about:blank" && bt.IsWebViewInitialized) bt.RenderBlankWall();
                        }
                        if (action == "saveHomeThemeReload") settingsTab.RenderSettingsTab("themes", scrollY);
                    }
                    break;
                case "removeBgImage":
                    HomeThemesJs.RemoveCustomImageCopy();
                    Store.Prefs.HomeImagePath = "";
                    Store.Prefs.BlankWallCustomValue = "";
                    if (Store.Prefs.HomeThemeId == "custom") Store.Prefs.HomeThemeId = "off";
                    Store.SavePrefs();
                    ApplyChromeThemeBrush();
                    foreach (var bt in _allTabs) { if (bt.Url == "about:blank" && bt.IsWebViewInitialized) bt.RenderBlankWall(); }
                    settingsTab.RenderSettingsTab("themes", scrollY);
                    break;
                case "chooseDownloadsFolder":
                    Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
                    {
                        using (var fbd = new System.Windows.Forms.FolderBrowserDialog())
                        {
                            fbd.Description = "Choose default Downloads folder:";
                            string curDl = Store.Prefs.DownloadsFolder;
                            if (!string.IsNullOrWhiteSpace(curDl) && !curDl.StartsWith("~") && Directory.Exists(curDl))
                                fbd.SelectedPath = curDl;
                            if (fbd.ShowDialog(GetWin32Owner()) == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                            {
                                Store.Prefs.DownloadsFolder = fbd.SelectedPath;
                                Store.SavePrefs();
                                foreach (var t in _allTabs)
                                {
                                    if (t.WebView != null && t.IsWebViewInitialized && t.WebView.CoreWebView2 != null)
                                    {
                                        try { t.WebView.CoreWebView2.Profile.DefaultDownloadFolderPath = fbd.SelectedPath; } catch { }
                                    }
                                }
                                settingsTab.RenderSettingsTab("general", scrollY);
                            }
                        }
                    }));
                    break;
                case "chooseBgImage":
                    Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
                    {
                        using (var ofd = new System.Windows.Forms.OpenFileDialog())
                        {
                            ofd.Title = "Choose Home Background Image";
                            ofd.Filter = "Images|*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif";
                            if (ofd.ShowDialog(GetWin32Owner()) == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(ofd.FileName))
                            {
                                string copied = HomeThemesJs.SaveCustomImageCopy(ofd.FileName);
                                Store.Prefs.HomeImagePath = copied;
                                Store.Prefs.HomeThemeId = "custom";
                                Store.Prefs.BlankWallMode = "Image";
                                Store.Prefs.BlankWallCustomValue = copied;
                                Store.SavePrefs();
                                ApplyChromeThemeBrush();
                                foreach (var bt in _allTabs) { if (bt.Url == "about:blank" && bt.IsWebViewInitialized) bt.RenderBlankWall(); }
                                settingsTab.RenderSettingsTab("themes", scrollY);
                            }
                        }
                    }));
                    break;
                case "loadUnpackedExt":
                    Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(async () =>
                    {
                        using (var fbd = new System.Windows.Forms.FolderBrowserDialog())
                        {
                            fbd.Description = "Select unpacked extension folder containing manifest.json:";
                            if (fbd.ShowDialog(GetWin32Owner()) == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                            {
                                try
                                {
                                    var info = CrxInstaller.RegisterUnpackedFolder(fbd.SelectedPath);
                                    if (settingsTab.WebView != null && settingsTab.IsWebViewInitialized)
                                    {
                                        var method = settingsTab.WebView.CoreWebView2.Profile.GetType().GetMethod("AddBrowserExtensionAsync");
                                        if (method != null)
                                        {
                                            dynamic task = method.Invoke(settingsTab.WebView.CoreWebView2.Profile, new object[] { info.FolderPath });
                                            if (task != null) await task;
                                        }
                                    }
                                    settingsTab.RenderSettingsTab("extensions", scrollY);
                                }
                                catch (Exception ex)
                                {
                                    MessageBox.Show("Could not load unpacked extension: " + ex.Message, "Search Extensions", MessageBoxButton.OK, MessageBoxImage.Warning);
                                }
                            }
                        }
                    }));
                    break;
                case "clearCookies":
                    if (settingsTab.WebView != null && settingsTab.IsWebViewInitialized)
                    {
                        await settingsTab.WebView.CoreWebView2.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.Cookies);
                        MessageBox.Show("Signed out of all sites (cookies cleared).", "Search Privacy", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    break;
                case "clearCache":
                    if (settingsTab.WebView != null && settingsTab.IsWebViewInitialized)
                    {
                        await settingsTab.WebView.CoreWebView2.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.DiskCache);
                        MessageBox.Show("Browser cache cleared.", "Search Privacy", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    break;
                case "forgetPermissions":
                    if (settingsTab.WebView != null && settingsTab.IsWebViewInitialized)
                    {
                        await settingsTab.WebView.CoreWebView2.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.Settings);
                        MessageBox.Show("Site permission choices reset.", "Search Privacy", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    break;
                case "zoomChange":
                    if (arg == "reset")
                    {
                        Store.Prefs.DefaultZoomPercent = 100;
                    }
                    else
                    {
                        int delta = 0;
                        if (!int.TryParse(arg, out delta)) delta = arg == "+10" ? 10 : -10;
                        Store.Prefs.DefaultZoomPercent = Math.Max(50, Math.Min(300, Store.Prefs.DefaultZoomPercent + delta));
                    }
                    Store.SavePrefs();
                    foreach (var zt in _allTabs)
                    {
                        if (zt.WebView != null && zt.IsWebViewInitialized && (zt.Url == null || !zt.Url.StartsWith("find://")))
                            zt.WebView.ZoomFactor = Store.Prefs.DefaultZoomPercent / 100.0;
                    }
                    settingsTab.RenderSettingsTab("browsing");
                    break;
                case "setupLikeArc":
                    Store.Prefs.TabLayout = "Left";
                    Store.Prefs.SpacesEnabled = true;
                    Store.Prefs.PinnedRows = true;
                    Store.Prefs.NewTabInFloatingField = true;
                    Store.Prefs.PageAsCard = true;
                    Store.Prefs.CloseIdleTabs = "After 12 hours";
                    Store.SavePrefs();
                    ApplyLayoutPreferences();
                    RefreshTabRows();
                    settingsTab.RenderSettingsTab("spaces");
                    MessageBox.Show("Search is now set up like Arc:\n• Left tab column with Spaces & Pinned rows\n• Ctrl+T opens the floating address field\n• Page shown as a rounded card", "Set Up Like Arc", MessageBoxButton.OK, MessageBoxImage.Information);
                    break;
                case "openVaultDrawer":
                    ShowVaultDrawer();
                    break;
                case "openSetupWizard":
                    CreateAndSelectTab("find://setup", false, false);
                    break;
                case "applyGradientPreset":
                    {
                        if (string.Equals(arg, "off", StringComparison.OrdinalIgnoreCase))
                        {
                            Store.Prefs.HomeThemeId = "off";
                            Store.SavePrefs();
                            ApplyChromeThemeBrush();
                            RefreshNativeBlankStageVisuals();
                            settingsTab.RenderSettingsTab("themes", scrollY);
                        }
                        else
                        {
                            var parts = (arg ?? "").Split('|');
                            if (parts.Length >= 4)
                            {
                                Store.Prefs.Appearance = parts[0];
                                Store.Prefs.HomeThemeId = "gradient";
                                Store.Prefs.HomeTuningJson = "{\"gradientA\":\"" + parts[1] + "\",\"gradientB\":\"" + parts[2] + "\",\"angle\":" + parts[3] + ",\"intensity\":0.92}";
                                Store.SavePrefs();
                                ApplyLayoutPreferences(false);
                                RefreshNativeBlankStageVisuals();
                                settingsTab.RenderSettingsTab("themes", scrollY);
                            }
                        }
                    }
                    break;
                case "newProfile":
                    CycleSpace((Store.Spaces.FindIndex(s => s.Id == Store.Prefs.ActiveSpaceId) + 1) % Math.Max(1, Store.Spaces.Count));
                    settingsTab.RenderSettingsTab("spaces");
                    break;
                case "manageSiteShortcuts":
                    MessageBox.Show("Type a site prefix in the address bar like: yt cats, g search, w wiki, gh repo.", "Site Shortcuts", MessageBoxButton.OK, MessageBoxImage.Information);
                    break;
                case "checkForUpdates":
                    await CheckForUpdatesAsync();
                    break;
                case "makeDefault":
                    DefaultBrowserRegistrar.OpenWindowsDefaultAppsSettings();
                    settingsTab.RenderSettingsTab("general");
                    break;
                case "importBrowsers":
                    ShowImportDrawer();
                    break;
                case "recoverFromSearch":
                    string recMsg = Store.RecoverFromLegacySearch();
                    _foldersLoaded = false;
                    LoadSidebarFolders();
                    RefreshSpaceHeader();
                    RefreshSidebarFolders();
                    RefreshTabRows();
                    ApplyLayoutPreferences(false);
                    settingsTab.RenderSettingsTab("general", scrollY);
                    MessageBox.Show(recMsg, "Recover from old Search", MessageBoxButton.OK, MessageBoxImage.Information);
                    break;
                case "chooseSyncFolder":
                    Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
                    {
                        using (var fbd = new System.Windows.Forms.FolderBrowserDialog())
                        {
                            fbd.Description = "Choose a shared folder (OneDrive, Dropbox, or iCloud) for Find Sync:";
                            if (fbd.ShowDialog(GetWin32Owner()) == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                            {
                                Store.Prefs.SyncFolderPath = fbd.SelectedPath;
                                Store.SavePrefs();
                                FolderSync.InitializeWatcher(() => Dispatcher.InvokeAsync(() => RefreshTabRows()));
                                settingsTab.RenderSettingsTab("general", scrollY);
                            }
                        }
                    }));
                    break;
                case "openDownloadsFolder":
                    try
                    {
                        string dl = Store.Prefs.DownloadsFolder;
                        if (string.IsNullOrWhiteSpace(dl) || dl.StartsWith("~"))
                        {
                            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                            dl = string.IsNullOrWhiteSpace(dl)
                                ? Path.Combine(home, "Downloads")
                                : Path.Combine(home, dl.Substring(1).TrimStart('\\', '/'));
                        }
                        if (!Directory.Exists(dl)) dl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                        Process.Start("explorer.exe", "\"" + dl + "\"");
                    }
                    catch { }
                    break;
                case "toggleBench":
                    Store.Prefs.BenchServerEnabled = !Store.Prefs.BenchServerEnabled;
                    Store.SavePrefs();
                    if (Store.Prefs.BenchServerEnabled) BenchServer.Start(this);
                    else BenchServer.Stop();
                    settingsTab.RenderSettingsTab("general");
                    break;
                case "setLook":
                    Store.Prefs.Appearance = string.IsNullOrEmpty(arg) ? "System" : arg;
                    Store.SavePrefs();
                    ApplyLayoutPreferences(false);
                    foreach (var t in _allTabs)
                    {
                        if (t.IsWebViewInitialized && t.WebView != null && t.WebView.CoreWebView2 != null &&
                            t.Url != null && t.Url.StartsWith("find://settings", StringComparison.OrdinalIgnoreCase))
                        {
                            try
                            {
                                await t.WebView.CoreWebView2.ExecuteScriptAsync(
                                    "if(window.__applyLookVars)window.__applyLookVars(" + (Palette.IsDark ? "true" : "false") + ",'" + (Store.Prefs.Appearance ?? "System") + "');");
                            }
                            catch { }
                        }
                    }
                    break;
                case "toggleDusk":
                    Store.Prefs.DuskEnabled = !Store.Prefs.DuskEnabled;
                    Store.SavePrefs();
                    ApplyLayoutPreferences(false);
                    settingsTab.RenderSettingsTab("appearance", scrollY);
                    break;
                case "setTabLayout":
                    Store.Prefs.TabLayout = string.IsNullOrEmpty(arg) ? "Left" : arg;
                    Store.SavePrefs();
                    ApplyLayoutPreferences(false);
                    settingsTab.RenderSettingsTab("appearance", scrollY);
                    break;
                case "toggleFold":
                    Store.Prefs.SidebarCollapsed = !Store.Prefs.SidebarCollapsed;
                    Store.SavePrefs();
                    ApplyLayoutPreferences(false);
                    settingsTab.RenderSettingsTab("appearance", scrollY);
                    break;
                case "setWall":
                    Store.Prefs.BlankWallTheme = string.IsNullOrEmpty(arg) ? "Clean" : arg;
                    Store.SavePrefs();
                    settingsTab.RenderSettingsTab("themes");
                    break;
                case "cycleSleepMinutes":
                    int[] choices = new[] { 5, 15, 30, 60 };
                    int idx = Array.IndexOf(choices, Store.Prefs.AutoSleepMinutes);
                    Store.Prefs.AutoSleepMinutes = choices[(idx + 1) % choices.Length];
                    Store.SavePrefs();
                    settingsTab.RenderSettingsTab("tabs");
                    break;
                case "sleepAllNow":
                    foreach (var t in _allTabs)
                    {
                        if (t != _activeTab && t != _splitLeftTab && t != _splitRightTab && !t.KeepAwake)
                            t.PutToSleep();
                    }
                    RefreshTabRows();
                    settingsTab.RenderSettingsTab("tabs");
                    break;
                case "toggleSplit":
                    ToggleSplitView();
                    break;
                case "setEngine":
                    if (arg == "Google") { Store.Prefs.SearchEngineName = "Google"; Store.Prefs.SearchEngineUrl = "https://www.google.com/search?q="; }
                    else if (arg == "Brave") { Store.Prefs.SearchEngineName = "Brave Search"; Store.Prefs.SearchEngineUrl = "https://search.brave.com/search?q="; }
                    else { Store.Prefs.SearchEngineName = "DuckDuckGo"; Store.Prefs.SearchEngineUrl = "https://duckduckgo.com/?q="; }
                    Store.SavePrefs();
                    settingsTab.RenderSettingsTab("browsing");
                    break;
                case "togglePeek":
                    Store.Prefs.PeekEnabled = !Store.Prefs.PeekEnabled;
                    Store.Prefs.PinsOpenExternalInPeek = Store.Prefs.PeekEnabled;
                    Store.SavePrefs();
                    settingsTab.RenderSettingsTab("browsing");
                    break;
                case "switchSpace":
                    int spIdx;
                    if (int.TryParse(arg, out spIdx)) CycleSpace(spIdx);
                    break;
                case "toggleHello":
                    Store.Prefs.WindowsHelloForVault = !Store.Prefs.WindowsHelloForVault;
                    Store.SavePrefs();
                    settingsTab.RenderSettingsTab("passwords");
                    break;
                case "copyPassword":
                    {
                        var parts = (arg ?? "").Split('|');
                        if (parts.Length >= 2)
                        {
                            var login = Store.Logins.FirstOrDefault(l => l.Host == parts[0] && l.User == parts[1]);
                            if (login != null)
                            {
                                if (Store.Prefs.WindowsHelloForVault && !WindowsHelloVerifier.VerifyUser(this)) return;
                                string dec = Store.DecryptPassword(login);
                                if (!string.IsNullOrEmpty(dec))
                                {
                                    SafeSetClipboardText(dec);
                                    string copiedSecret = dec;
                                    var clearTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
                                    clearTimer.Tick += (ts, te) =>
                                    {
                                        clearTimer.Stop();
                                        try
                                        {
                                            if (Clipboard.ContainsText() && Clipboard.GetText() == copiedSecret)
                                                Clipboard.Clear();
                                        }
                                        catch { }
                                    };
                                    clearTimer.Start();
                                }
                            }
                        }
                    }
                    break;
                case "deletePassword":
                    {
                        var parts = (arg ?? "").Split('|');
                        if (parts.Length >= 2)
                        {
                            var login = Store.Logins.FirstOrDefault(l => l.Host == parts[0] && l.User == parts[1]);
                            if (login != null)
                            {
                                if (Store.Prefs.WindowsHelloForVault && !WindowsHelloVerifier.VerifyUser(this, "Verify your identity to delete a saved password.")) return;
                                Store.Logins.Remove(login);
                                Store.SaveVault();
                                settingsTab.RenderSettingsTab("passwords");
                            }
                        }
                    }
                    break;
                case "toggleShield":
                    Store.Prefs.ShieldEnabled = !Store.Prefs.ShieldEnabled;
                    Store.SavePrefs();
                    settingsTab.RenderSettingsTab("privacy");
                    break;
                case "clearHistory":
                    Store.History.Clear();
                    Store.SaveHistory();
                    settingsTab.RenderSettingsTab("privacy");
                    break;
                case "installExt":
                    if (!string.IsNullOrWhiteSpace(arg))
                    {
                        try
                        {
                            ExtensionInfo info = Directory.Exists(arg.Trim())
                                ? CrxInstaller.RegisterUnpackedFolder(arg.Trim())
                                : await CrxInstaller.InstallFromWebStoreAsync(arg.Trim());
                            if (settingsTab.WebView != null && settingsTab.IsWebViewInitialized)
                            {
                                var method = settingsTab.WebView.CoreWebView2.Profile.GetType().GetMethod("AddBrowserExtensionAsync");
                                if (method != null)
                                {
                                    dynamic task = method.Invoke(settingsTab.WebView.CoreWebView2.Profile, new object[] { info.FolderPath });
                                    if (task != null) await task;
                                }
                            }
                            settingsTab.RenderSettingsTab("extensions");
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show("Extension install error: " + ex.Message, "Search Extensions", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                    }
                    break;
                case "openWebStore":
                    CreateAndSelectTab("https://chromewebstore.google.com", false);
                    break;
                case "openExtPopup":
                    {
                        var ext = Store.Extensions.FirstOrDefault(x => x.Id == arg);
                        if (ext != null) OpenExtensionPopup(ext);
                    }
                    break;
                case "removeExt":
                    {
                        var ext = Store.Extensions.FirstOrDefault(x => x.Id == arg);
                        if (ext != null)
                        {
                            await UninstallExtensionAsync(ext, settingsTab);
                            settingsTab.RenderSettingsTab("extensions");
                        }
                    }
                    break;
            }
        }

        private async Task UninstallExtensionAsync(ExtensionInfo ext, BrowserTab hostTab)
        {
            try
            {
                var tab = hostTab ?? _activeTab;
                if (tab != null && tab.WebView != null && tab.IsWebViewInitialized && tab.WebView.CoreWebView2 != null)
                {
                    var getMethod = tab.WebView.CoreWebView2.Profile.GetType().GetMethod("GetBrowserExtensionsAsync");
                    if (getMethod != null)
                    {
                        dynamic listTask = getMethod.Invoke(tab.WebView.CoreWebView2.Profile, null);
                        if (listTask != null)
                        {
                            var exts = await listTask;
                            foreach (var rtExt in exts)
                            {
                                string rtId = "";
                                string rtName = "";
                                try { rtId = rtExt.Id; } catch { }
                                try { rtName = rtExt.Name; } catch { }
                                if ((!string.IsNullOrEmpty(ext.RuntimeExtensionId) && rtId == ext.RuntimeExtensionId) ||
                                    (!string.IsNullOrEmpty(rtName) && string.Equals(rtName, ext.Name, StringComparison.OrdinalIgnoreCase)))
                                {
                                    try { await rtExt.RemoveAsync(); } catch { }
                                }
                            }
                        }
                    }
                }
            }
            catch { }

            try
            {
                if (!string.IsNullOrEmpty(ext.FolderPath) &&
                    ext.FolderPath.StartsWith(Store.ExtensionsDir, StringComparison.OrdinalIgnoreCase) &&
                    Directory.Exists(ext.FolderPath))
                {
                    Directory.Delete(ext.FolderPath, true);
                }
            }
            catch { }

            Store.Extensions.Remove(ext);
            Store.SaveExtensions();
        }

        private async Task DownloadAndRunUpdateAsync(string dlUrl, string safeTag)
        {
            const string repo = "busyflow/Find";
            if (!dlUrl.StartsWith("https://github.com/" + repo + "/", StringComparison.OrdinalIgnoreCase) &&
                !dlUrl.StartsWith("https://objects.githubusercontent.com/", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Blocked untrusted update download URL.", "Find Updates", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            string setupPath = Path.Combine(Path.GetTempPath(), "Find-Setup-" + safeTag + ".exe");
            await Task.Run(() =>
            {
                using (var wc = new System.Net.WebClient())
                {
                    wc.Headers.Add("User-Agent", "FindBrowser/1.0.0");
                    wc.DownloadFile(dlUrl, setupPath);
                }
            });
            Process.Start(new ProcessStartInfo { FileName = setupPath, Arguments = "/S", UseShellExecute = true });
        }

        private async Task CheckForUpdatesAsync()
        {
            const string repo = "busyflow/Find";
            const string currentVersion = "0.0062";
            try
            {
                System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12;
                string json = await Task.Run(() =>
                {
                    using (var wc = new System.Net.WebClient())
                    {
                        wc.Headers.Add("User-Agent", "FindBrowser/1.0.0");
                        return wc.DownloadString("https://api.github.com/repos/" + repo + "/releases/latest");
                    }
                });
                string tag = ExtractJsonValue(json, "tag_name").TrimStart('v', 'V');
                string safeTag = Regex.Replace(tag ?? "", "[^0-9A-Za-z._-]", "");
                if (string.IsNullOrEmpty(safeTag) || safeTag == currentVersion)
                {
                    MessageBox.Show("You are on the latest version (v" + currentVersion + ").", "Find Updates", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                var m = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]*Find-Setup\\.exe)\"");
                if (!m.Success)
                {
                    MessageBox.Show("New version v" + safeTag + " is available on GitHub, but no Find-Setup.exe asset was found.", "Find Updates", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                string dlUrl = m.Groups[1].Value;
                if (!dlUrl.StartsWith("https://github.com/" + repo + "/", StringComparison.OrdinalIgnoreCase) &&
                    !dlUrl.StartsWith("https://objects.githubusercontent.com/", StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("Blocked untrusted update download URL.", "Find Updates", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                _pendingUpdateSetupUrl = dlUrl;
                _pendingUpdateVersion = safeTag;
                if (_updateBanner != null && _updateBannerText != null)
                {
                    _updateBannerText.Text = "Update ready";
                    _updateBanner.ToolTip = "Find v" + safeTag + " is ready to install";
                    _updateBanner.Visibility = Visibility.Visible;
                }
                if (MessageBox.Show("Update available: v" + safeTag + " (current: v" + currentVersion + ").\n\nDownload and install now?", "Find Updates", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    await DownloadAndRunUpdateAsync(dlUrl, safeTag);
                }
            }
            catch (System.Net.WebException wex)
            {
                var resp = wex.Response as System.Net.HttpWebResponse;
                if (resp != null && resp.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    MessageBox.Show("You are on the latest version (v" + currentVersion + ").", "Find Updates", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                MessageBox.Show("Could not check for updates from github.com/" + repo + ":\n" + wex.Message, "Find Updates", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not check for updates from github.com/" + repo + ":\n" + ex.Message, "Find Updates", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private static string ExtractJsonValue(string json, string key)
        {
            var m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"((?:\\\\.|[^\"])*)\"");
            if (!m.Success) return "";
            return m.Groups[1].Value.Replace("\\\"", "\"").Replace("\\\\", "\\");
        }

        private void InsertNewTab(BrowserTab tab, BrowserTab opener)
        {
            if (opener != null && Store.Prefs.LinksInFrontBesidePage)
            {
                int oIdx = _allTabs.IndexOf(opener);
                if (oIdx >= 0) { _allTabs.Insert(oIdx + 1, tab); return; }
            }
            string pos = Store.Prefs.NewTabPosition ?? "After current";
            if (string.Equals(pos, "Top", StringComparison.OrdinalIgnoreCase))
            {
                _allTabs.Insert(0, tab);
            }
            else if (string.Equals(pos, "After current", StringComparison.OrdinalIgnoreCase) && _activeTab != null)
            {
                int aIdx = _allTabs.IndexOf(_activeTab);
                if (aIdx >= 0) _allTabs.Insert(aIdx + 1, tab);
                else _allTabs.Add(tab);
            }
            else
            {
                _allTabs.Add(tab);
            }
        }

        private bool IsActiveSpacePrivate()
        {
            if (Store.Prefs == null || Store.Spaces == null) return false;
            var sp = Store.Spaces.FirstOrDefault(s => s.Id == Store.Prefs.ActiveSpaceId);
            return sp != null && sp.IsPrivate;
        }

        private void OpenOrCreatePrivateWorkspace()
        {
            var priv = Store.Spaces.FirstOrDefault(s => s.IsPrivate);
            if (priv == null)
            {
                priv = new SpaceItem
                {
                    Id = "private-" + Guid.NewGuid().ToString("N").Substring(0, 8),
                    Name = "Private",
                    AccentHex = "#1E162B",
                    IconName = "shield",
                    ColorKey = "plum",
                    IsPrivate = true
                };
                Store.Spaces.Add(priv);
            }
            Store.Prefs.ActiveSpaceId = priv.Id;
            RefreshSpaceHeader();
            RefreshSidebarFolders();
            ShowSpaceToast("Private");
            if (_isSplitView) ExitSplitView(null);
            CreateAndSelectTab("about:blank", true, true);
            RefreshTabRows();
        }

        public async void CreateAndSelectTab(string url, bool openOmniboxIfBlank, bool isPrivate = false, string groupId = null, BrowserTab opener = null, bool background = false)
        {
            if (!isPrivate && IsActiveSpacePrivate()) isPrivate = true;
            string resolved = (string.IsNullOrWhiteSpace(url) || url == "about:blank" || url.StartsWith("find://", StringComparison.OrdinalIgnoreCase))
                ? (string.IsNullOrWhiteSpace(url) ? "about:blank" : url)
                : (Address.TryParseUrl(url) ?? Address.SearchUrl(url));
            var tab = new BrowserTab(resolved, resolved == "about:blank" ? "New Tab" : Address.DisplayHost(resolved), false, isPrivate, Store.Prefs.ActiveSpaceId, groupId)
            {
                OpenerTab = opener,
                HomeUrl = resolved
            };
            AttachTabEvents(tab);
            InsertNewTab(tab, opener);
            if (!background)
            {
                await SelectTabAsync(tab);
            }
            else
            {
                RefreshTabRows();
                SaveCurrentSession();
            }
        }

        private int _lastHistoryRenderedCount = -1;
        private string _lastShortcutSig = "";
        private int _lastShortcutTick = 0;

        private bool ShouldRunShortcutOnce(string sig)
        {
            int now = Environment.TickCount;
            if (sig == _lastShortcutSig && Math.Abs(now - _lastShortcutTick) < 120)
                return false;
            _lastShortcutSig = sig;
            _lastShortcutTick = now;
            return true;
        }

        public async void OpenOrSelectHistoryTab()
        {
            var existing = GetTabsForActiveSpace().FirstOrDefault(t => t.Url != null && t.Url.StartsWith("find://history", StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                await SelectTabAsync(existing);
                if (_lastHistoryRenderedCount != Store.History.Count)
                {
                    _lastHistoryRenderedCount = Store.History.Count;
                    existing.RenderHistoryTab();
                }
                return;
            }
            _lastHistoryRenderedCount = Store.History.Count;
            var tab = new BrowserTab("find://history", "History", false, false, Store.Prefs.ActiveSpaceId);
            AttachTabEvents(tab);
            InsertNewTab(tab, _activeTab);
            await SelectTabAsync(tab);
            RefreshTabRows();
        }

        public async void OpenOrSelectSettingsTab(string section = "general")
        {
            var existing = GetTabsForActiveSpace().FirstOrDefault(t => t.Url != null && t.Url.StartsWith("find://settings", StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                await SelectTabAsync(existing);
                if (!string.IsNullOrEmpty(section) && section != "general" && existing.IsWebViewInitialized && existing.WebView != null && existing.WebView.CoreWebView2 != null)
                {
                    try
                    {
                        string safeSec = Regex.Replace(section, "[^a-zA-Z0-9_-]", "");
                        await existing.WebView.CoreWebView2.ExecuteScriptAsync("if(typeof showSec==='function')showSec('" + safeSec + "');");
                    }
                    catch { }
                }
                return;
            }
            var tab = new BrowserTab("find://settings/" + section, "Settings", false, false, Store.Prefs.ActiveSpaceId);
            AttachTabEvents(tab);
            InsertNewTab(tab, _activeTab);
            await SelectTabAsync(tab);
            RefreshTabRows();
        }

        private void CreateNewTabGroup()
        {
            string name = "Group " + (Store.TabGroups.Count + 1);
            var grp = new TabGroupItem
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = name,
                SpaceId = Store.Prefs.ActiveSpaceId,
                Collapsed = false
            };
            Store.TabGroups.Add(grp);
            Store.SaveGroups();
            if (_activeTab != null && !_activeTab.Pinned)
            {
                _activeTab.GroupId = grp.Id;
                SaveCurrentSession();
            }
            RefreshTabRows();
        }

        public async Task SelectTabAsync(BrowserTab tab)
        {
            if (tab == null) return;
            var prevActive = _activeTab;

            // Official PERF-NOTES.md 41 MB at-rest architecture:
            // Draw blank New Tab 100% natively in WPF so WebView2 never even starts until a real page is visited!
            if (ShouldRenderNativeBlankTab(tab))
            {
                EnsureNativeBlankStageBuilt();
                if (prevActive != null && prevActive != tab) prevActive.SetBackgroundMemoryState(true);
                _activeTab = tab;
                _splitLeftTab = tab;
                _leftPaneHost.Child = _nativeBlankStage;
                RefreshNativeBlankStageVisuals(true);
                _mruTabs.Remove(tab);
                _mruTabs.Insert(0, tab);
                _veilBanner.Visibility = Visibility.Collapsed;
                _editingTabId = null;
                CloseSiteCard();
                Title = "New Tab — Search";
                UpdateHelmButtons();
                UpdateBookmarkDoorIcon();
                UpdateMediaPlayerCard();
                UpdateAlwaysAddressLine();
                RefreshTabRows();
                ScheduleSaveSession();
                Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => { if (_blankInput != null) _blankInput.Focus(); }));
                return;
            }

            Border targetHost = _leftPaneHost;
            if (_isSplitView && _activeTab == _splitRightTab && tab != _splitLeftTab) targetHost = _rightPaneHost;
            else if (_isSplitView && tab == _splitRightTab) targetHost = _rightPaneHost;
            var env = await EnsureSharedEnvAsync();
            if (env == null) { _activeTab = tab; RefreshTabRows(); return; }
            await tab.EnsureAwakeAsync(env, targetHost);
            if (tab.WebView == null) { _activeTab = tab; RefreshTabRows(); return; }

            if (_isSplitView)
            {
                if (_activeTab == _splitRightTab && tab != _splitLeftTab)
                {
                    if (_splitRightTab != null && _splitRightTab != tab) _splitRightTab.SetBackgroundMemoryState(true);
                    _splitRightTab = tab;
                    _rightPaneHost.Child = tab.WebView;
                }
                else if (tab != _splitRightTab)
                {
                    if (_splitLeftTab != null && _splitLeftTab != tab) _splitLeftTab.SetBackgroundMemoryState(true);
                    _splitLeftTab = tab;
                    _leftPaneHost.Child = tab.WebView;
                }
                _activeTab = tab;
                UpdateSplitFocusBorders();
            }
            else
            {
                if (prevActive != null && prevActive != tab) prevActive.SetBackgroundMemoryState(true);
                _activeTab = tab;
                _splitLeftTab = tab;
                _leftPaneHost.Child = tab.WebView;
            }
            tab.SetBackgroundMemoryState(false);
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                ApplyRoundedCornersToHost(_leftPaneHost);
                ApplyRoundedCornersToHost(_rightPaneHost);
            }));

            _mruTabs.Remove(tab);
            _mruTabs.Insert(0, tab);
            _veilBanner.Visibility = tab.IsVeilPicking ? Visibility.Visible : Visibility.Collapsed;
            _editingTabId = null;
            CloseSiteCard();
            Title = tab.DisplayTitle + " — Search";
            UpdateHelmButtons();
            UpdateBookmarkDoorIcon();
            UpdateMediaPlayerCard();
            UpdateAlwaysAddressLine();
            RefreshTabRows();
            SaveCurrentSession();
        }

        private async void CloseTab(BrowserTab tab, bool forceClosePin = false, bool deletePin = false)
        {
            if (tab == null) return;

            // Oriel PinsKeepSite: Ctrl+W on a wandered pinned tab returns it home instead of closing
            if (!forceClosePin && !deletePin && tab.Pinned && Store.Prefs.PinsKeepSite && !string.IsNullOrEmpty(tab.HomeUrl) &&
                !string.Equals(tab.Url, tab.HomeUrl, StringComparison.OrdinalIgnoreCase))
            {
                tab.Navigate(tab.HomeUrl);
                return;
            }

            // Closing a pinned tab (without Delete) closes its WebView and darkens the pin, keeping it in the pin bar!
            if (tab.Pinned && !deletePin)
            {
                if (_isSplitView && (tab == _splitLeftTab || tab == _splitRightTab))
                    ExitSplitView(tab == _splitLeftTab ? _splitRightTab : _splitLeftTab);
                tab.KeepAwake = false;
                tab.PutToSleep();
                if (_activeTab == tab)
                {
                    var spaceTabsRem = GetTabsForActiveSpace();
                    var next = spaceTabsRem.FirstOrDefault(t => t != tab && !t.IsSleeping)
                        ?? spaceTabsRem.FirstOrDefault(t => t != tab && !t.Pinned);
                    if (next != null) await SelectTabAsync(next);
                    else CreateAndSelectTab("about:blank", false);
                }
                RefreshTabRows();
                SaveCurrentSession();
                return;
            }

            if (!tab.IsPrivate && tab.Url != "about:blank")
            {
                _closedTabs.Push(new SavedTabState
                {
                    Id = tab.Id,
                    Title = tab.Title,
                    Url = tab.Url,
                    FaviconUrl = tab.FaviconUrl,
                    Pinned = tab.Pinned,
                    KeepAwake = tab.KeepAwake,
                    SpaceId = tab.SpaceId,
                    GroupId = tab.GroupId
                });
            }

            if (_isSplitView && (tab == _splitLeftTab || tab == _splitRightTab))
            {
                ExitSplitView(tab == _splitLeftTab ? _splitRightTab : _splitLeftTab);
            }

            // Compute index within current space (fixes cross-space index bug)
            var prevSpaceTabs = GetTabsForActiveSpace();
            int spaceIdx = prevSpaceTabs.IndexOf(tab);
            bool wasUnpinned = !tab.Pinned;

            bool wasActive = (_activeTab == tab);
            _allTabs.Remove(tab);
            _mruTabs.Remove(tab);
            if (_leftPaneHost != null && _leftPaneHost.Child == tab.WebView) _leftPaneHost.Child = null;
            if (_rightPaneHost != null && _rightPaneHost.Child == tab.WebView) _rightPaneHost.Child = null;
            if (wasActive) _activeTab = null;
            if (tab.IsPrivate && !_allTabs.Any(t => t.IsPrivate))
                BrowserTab.CleanupSharedPrivateSession();
            tab.KeepAwake = false;
            tab.PutToSleep();
            TrimProcessWorkingSet();

            var spaceTabs = GetTabsForActiveSpace();
            if (spaceTabs.Count == 0)
            {
                CreateAndSelectTab("about:blank", true);
                return;
            }

            // LeaveNewTabOnLastClose: if the last unpinned tab closed and only pinned tabs remain
            if (wasUnpinned && Store.Prefs.LeaveNewTabOnLastClose && !spaceTabs.Any(t => !t.Pinned))
            {
                CreateAndSelectTab("about:blank", false);
                return;
            }

            if (wasActive)
            {
                BrowserTab next = null;
                if (Store.Prefs.CloseTabGoesToPrevious)
                {
                    next = _mruTabs.FirstOrDefault(t => spaceTabs.Contains(t));
                }
                if (next == null)
                {
                    int targetIdx = spaceIdx >= 0 ? Math.Max(0, Math.Min(spaceTabs.Count - 1, spaceIdx - 1)) : 0;
                    next = spaceTabs[targetIdx];
                }
                await SelectTabAsync(next);
            }
            RefreshTabRows();
        }

        private async void ReopenClosedTab()
        {
            if (_closedTabs.Count == 0) return;
            var st = _closedTabs.Pop();
            var tab = new BrowserTab(st.Url, st.Title, st.Pinned, false, Store.Prefs.ActiveSpaceId, st.GroupId);
            AttachTabEvents(tab);
            _allTabs.Add(tab);
            await SelectTabAsync(tab);
            RefreshTabRows();
        }

        private async void ToggleSplitView()
        {
            if (_isSplitView)
            {
                ExitSplitView(_activeTab ?? _splitLeftTab);
                return;
            }

            var spaceTabs = GetTabsForActiveSpace();
            BrowserTab second = spaceTabs.FirstOrDefault(t => t != _activeTab);
            if (second == null)
            {
                second = new BrowserTab("https://en.wikipedia.org", "Wikipedia", false, false, Store.Prefs.ActiveSpaceId);
                AttachTabEvents(second);
                _allTabs.Add(second);
            }

            var env = await EnsureSharedEnvAsync();
            if (env == null) return;
            await second.EnsureAwakeAsync(env, _rightPaneHost);
            _isSplitView = true;
            _splitLeftTab = _activeTab;
            _splitRightTab = second;

            _stageGrid.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
            _stageGrid.ColumnDefinitions[2].Width = new GridLength(1, GridUnitType.Star);
            _splitDivider.Visibility = Visibility.Visible;
            _rightPaneHost.Visibility = Visibility.Visible;

            _leftPaneHost.Child = _splitLeftTab.WebView;
            _rightPaneHost.Child = _splitRightTab.WebView;
            UpdateSplitFocusBorders();
            RefreshTabRows();
        }

        private void ExitSplitView(BrowserTab keepActive)
        {
            _isSplitView = false;
            _rightPaneHost.Child = null;
            _rightPaneHost.Visibility = Visibility.Collapsed;
            _splitDivider.Visibility = Visibility.Collapsed;
            if (_splitClosePopup != null) _splitClosePopup.IsOpen = false;
            _stageGrid.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
            _stageGrid.ColumnDefinitions[2].Width = new GridLength(0, GridUnitType.Pixel);

            _leftPaneHost.BorderThickness = new Thickness(0);
            _rightPaneHost.BorderThickness = new Thickness(0);

            if (keepActive != null)
            {
                _activeTab = keepActive;
                _splitLeftTab = keepActive;
                _leftPaneHost.Child = keepActive.WebView;
            }
            RefreshTabRows();
        }

        private void RepositionSplitClosePopup()
        {
            if (_splitClosePopup == null) return;
            if (!_isSplitView || _rightPaneHost == null || _rightPaneHost.Visibility != Visibility.Visible)
            {
                _splitClosePopup.IsOpen = false;
                return;
            }
            double w = _rightPaneHost.ActualWidth;
            if (w > 40)
            {
                _splitClosePopup.HorizontalOffset = w - 42;
                _splitClosePopup.VerticalOffset = 10;
                _splitClosePopup.IsOpen = true;
            }
        }

        private void UpdateSplitFocusBorders()
        {
            _leftPaneHost.BorderThickness = new Thickness(0);
            _rightPaneHost.BorderThickness = new Thickness(0);
            RepositionSplitClosePopup();
        }

        private async Task OpenTabInSplitViewAsync(BrowserTab other, bool putOnLeft)
        {
            if (other == null || other == _activeTab) return;
            var env = await EnsureSharedEnvAsync();
            if (env == null) return;
            await other.EnsureAwakeAsync(env, putOnLeft ? _leftPaneHost : _rightPaneHost);
            _isSplitView = true;
            if (putOnLeft)
            {
                _splitLeftTab = other;
                _splitRightTab = _activeTab;
            }
            else
            {
                _splitLeftTab = _activeTab;
                _splitRightTab = other;
            }
            _stageGrid.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
            _stageGrid.ColumnDefinitions[2].Width = new GridLength(1, GridUnitType.Star);
            _splitDivider.Visibility = Visibility.Visible;
            _rightPaneHost.Visibility = Visibility.Visible;
            _leftPaneHost.Child = _splitLeftTab != null ? _splitLeftTab.WebView : null;
            _rightPaneHost.Child = _splitRightTab != null ? _splitRightTab.WebView : null;
            _activeTab = other;
            UpdateSplitFocusBorders();
            RefreshTabRows();
        }

        private void FocusSplitPane(bool left)
        {
            if (!_isSplitView) return;
            var target = left ? _splitLeftTab : _splitRightTab;
            if (target != null && _activeTab != target)
            {
                _activeTab = target;
                UpdateSplitFocusBorders();
                RefreshTabRows();
                if (target.WebView != null) target.WebView.Focus();
            }
        }

        private int _sleepTickCount = 0;

        private async void CheckTabAutoSleep()
        {
            _sleepTickCount++;
            bool uiChanged = false;
            bool trimmedAny = false;

            // Stage 0: Immediately sleep background about:blank tabs (0ms to re-create, zero wasted WebView!)
            foreach (var tab in _allTabs.ToList())
            {
                if (tab != _activeTab && tab != _splitLeftTab && tab != _splitRightTab &&
                    !tab.KeepAwake && !tab.IsSleeping && tab.IsWebViewInitialized &&
                    string.Equals(tab.Url, "about:blank", StringComparison.OrdinalIgnoreCase))
                {
                    tab.PutToSleep();
                    uiChanged = true;
                    trimmedAny = true;
                }
            }

            // Stage 1: Native WebView2 TrySuspendAsync after 10s in background (0ms resume, 0% CPU!)
            DateTime suspendCutoff = DateTime.UtcNow.AddSeconds(-10);
            foreach (var tab in _allTabs.ToList())
            {
                if (tab != _activeTab && tab != _splitLeftTab && tab != _splitRightTab &&
                    !tab.KeepAwake && !tab.IsSleeping && !tab.IsAudible && tab.IsWebViewInitialized &&
                    tab.LastTouchedUtc < suspendCutoff)
                {
                    await tab.TrySuspendIfBackgroundAsync();
                    trimmedAny = true;
                }
            }

            // Stage 2: Hard LRU Awake-Tab Cap (max 3 awake tabs total, or 2 in Energy Saver) so RAM never snowballs!
            int maxAwake = Store.Prefs.EnergySaver ? 2 : 3;
            var awakeBg = _allTabs
                .Where(t => t != _activeTab && t != _splitLeftTab && t != _splitRightTab &&
                            !t.KeepAwake && !t.IsSleeping && !t.IsAudible && t.IsWebViewInitialized)
                .OrderBy(t => t.LastTouchedUtc)
                .ToList();
            int totalAwake = _allTabs.Count(t => !t.IsSleeping && t.IsWebViewInitialized);
            while (totalAwake > maxAwake && awakeBg.Count > 0)
            {
                var oldest = awakeBg[0];
                awakeBg.RemoveAt(0);
                oldest.PutToSleep();
                totalAwake--;
                uiChanged = true;
                trimmedAny = true;
            }

            // Stage 3: Full PutToSleep (WebView disposal) after AutoSleepMinutes
            int mins = Store.Prefs.AutoSleepMinutes;
            if (Store.Prefs.EnergySaver && mins > 5) mins = 5;
            if (mins > 0 && mins < 90000)
            {
                DateTime cutoff = DateTime.UtcNow.AddMinutes(-mins);
                foreach (var tab in _allTabs.ToList())
                {
                    if (tab != _activeTab && tab != _splitLeftTab && tab != _splitRightTab &&
                        !tab.KeepAwake && !tab.IsSleeping && !tab.IsAudible && tab.LastTouchedUtc < cutoff)
                    {
                        tab.PutToSleep();
                        uiChanged = true;
                        trimmedAny = true;
                    }
                }
            }

            // CloseIdleTabs (auto-archive: Never / After 12 hours / After 1 day / After 7 days / After a month)
            string idleSetting = Store.Prefs.CloseIdleTabs ?? "Never";
            TimeSpan idleSpan = TimeSpan.Zero;
            if (idleSetting == "After 12 hours") idleSpan = TimeSpan.FromHours(12);
            else if (idleSetting == "After 1 day") idleSpan = TimeSpan.FromDays(1);
            else if (idleSetting == "After 7 days") idleSpan = TimeSpan.FromDays(7);
            else if (idleSetting == "After a month") idleSpan = TimeSpan.FromDays(30);

            if (idleSpan > TimeSpan.Zero)
            {
                DateTime idleCutoff = DateTime.UtcNow - idleSpan;
                var toClose = _allTabs.Where(t =>
                    t != _activeTab && t != _splitLeftTab && t != _splitRightTab &&
                    !t.Pinned && string.IsNullOrEmpty(t.GroupId) && !t.KeepAwake && !t.IsAudible &&
                    t.LastTouchedUtc < idleCutoff).ToList();
                if (toClose.Count > 0)
                {
                    foreach (var t in toClose) CloseTab(t);
                    uiChanged = true;
                    trimmedAny = true;
                }
            }

            // Only rebuild sidebar UI when something actually changed (zero idle CPU/GC!)
            if (uiChanged) RefreshTabRows();

            // Trim cold working-set pages from Search.exe & WebView2 child processes every ~60s or after sleeping tabs
            if (trimmedAny || (_sleepTickCount % 4 == 0))
            {
                if (trimmedAny) GC.Collect(2, GCCollectionMode.Optimized, false);
                TrimProcessWorkingSet(true);
            }
        }

        private async void CycleSpace(int? explicitIndex = null)
        {
            if (Store.Spaces.Count == 0) return;
            int idx = Store.Spaces.FindIndex(s => s.Id == Store.Prefs.ActiveSpaceId);
            int nextIdx = explicitIndex.HasValue
                ? Math.Max(0, Math.Min(Store.Spaces.Count - 1, explicitIndex.Value))
                : (idx + 1) % Store.Spaces.Count;

            Store.Prefs.ActiveSpaceId = Store.Spaces[nextIdx].Id;
            if (!Store.Spaces[nextIdx].IsPrivate) Store.SavePrefs();
            RefreshSpaceHeader();
            RefreshSidebarFolders();
            ShowSpaceToast(Store.Spaces[nextIdx].Name);

            if (_isSplitView) ExitSplitView(null);

            var spaceTabs = GetTabsForActiveSpace();
            if (spaceTabs.Count == 0)
            {
                CreateAndSelectTab("about:blank", false);
            }
            else
            {
                await SelectTabAsync(spaceTabs[0]);
            }
            RefreshTabRows();
        }

        private void ShowSpaceToast(string spaceName, bool forceBottomCenter = false)
        {
            if (_spaceToastPopup == null || _spaceToast == null || _spaceToastText == null) return;
            _spaceToastText.Text = spaceName;
            _spaceToastText.Foreground = Palette.Ink;
            _spaceToast.Background = Palette.Ground;
            _spaceToast.BorderBrush = Palette.Hairline;

            bool useBottomCenter = forceBottomCenter || Store.Prefs.ShowSpaceButtons || Store.Prefs.SidebarCollapsed || _isFullScreen ||
                string.Equals(Store.Prefs.TabLayout, "Top", StringComparison.OrdinalIgnoreCase);

            if (!useBottomCenter && _spaceFooterBtn != null && _spaceFooterBtn.Visibility == Visibility.Visible)
            {
                // Official SpaceDot overlay: floating Capsule right above the Space icon (Spaces.swift:954-969)
                _spaceToastPopup.PlacementTarget = _spaceFooterBtn;
                _spaceToastPopup.Placement = System.Windows.Controls.Primitives.PlacementMode.Top;
                _spaceToastPopup.HorizontalOffset = -4;
                _spaceToastPopup.VerticalOffset = -4;
            }
            else
            {
                // Official announce(space.name): floating Capsule centered near bottom of page card (Spaces.swift:540-543)
                double pw = (_pageCardBorder != null && _pageCardBorder.ActualWidth > 0) ? _pageCardBorder.ActualWidth : 800;
                double ph = (_pageCardBorder != null && _pageCardBorder.ActualHeight > 0) ? _pageCardBorder.ActualHeight : 600;
                _spaceToast.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                double tw = Math.Max(80, _spaceToast.DesiredSize.Width);
                _spaceToastPopup.PlacementTarget = _pageCardBorder;
                _spaceToastPopup.Placement = System.Windows.Controls.Primitives.PlacementMode.Relative;
                _spaceToastPopup.HorizontalOffset = Math.Max(12, (pw - tw) / 2.0);
                _spaceToastPopup.VerticalOffset = Math.Max(20, ph - 52);
            }

            _spaceToastPopup.IsOpen = false;
            _spaceToastPopup.IsOpen = true;
            if (_spaceToastTimer == null)
            {
                _spaceToastTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1400) };
                _spaceToastTimer.Tick += (s, e) =>
                {
                    _spaceToastTimer.Stop();
                    if (_spaceToastPopup != null) _spaceToastPopup.IsOpen = false;
                };
            }
            _spaceToastTimer.Stop();
            _spaceToastTimer.Start();
        }

        private void RefreshSpaceHeader()
        {
            var sp = Store.Spaces.FirstOrDefault(s => s.Id == Store.Prefs.ActiveSpaceId) ?? Store.Spaces[0];
            _spaceTitleText.Text = "●  " + sp.Name;
            Color spC1, spC2;
            bool spGrad;
            bool hasTint = TryGetSpaceColorSpec(sp.ColorKey, out spC1, out spC2, out spGrad);
            Brush activeSpaceBrush = hasTint ? (Brush)new SolidColorBrush(spC1) : Palette.FrameMuted;
            if (_spaceSwitcherLabel != null)
            {
                _spaceSwitcherLabel.Text = sp.Name;
                _spaceSwitcherLabel.Foreground = Palette.Ink;
            }
            if (_spaceSwitcherChevron != null)
            {
                var swChevFe = _spaceSwitcherChevron as FrameworkElement;
                var swChevBorder = swChevFe != null ? swChevFe.Parent as Border : null;
                if (swChevBorder != null)
                    swChevBorder.Child = VectorIcons.Draw(VectorIcons.ChevronUpPath, Palette.FrameMuted, 9.5, 1.7);
            }
            if (_spaceFooterBtn != null)
            {
                _spaceFooterBtn.Child = VectorIcons.Draw(VectorIcons.GetSpaceIconPath(sp.IconName), hasTint ? activeSpaceBrush : Palette.FrameMuted, 13, 1.5);
                _spaceFooterBtn.Background = hasTint ? (Brush)new SolidColorBrush(Color.FromArgb(36, spC1.R, spC1.G, spC1.B)) : Brushes.Transparent;
                _spaceFooterBtn.ToolTip = sp.Name + " (Alt+1..9)";
            }
            if (_spaceButtonsPanel != null)
            {
                _spaceButtonsPanel.Children.Clear();
                for (int i = 0; i < Store.Spaces.Count; i++)
                {
                    var sItem = Store.Spaces[i];
                    bool isCur = string.Equals(sItem.Id, sp.Id, StringComparison.OrdinalIgnoreCase);
                    Color c1, c2;
                    bool g;
                    bool tinted = TryGetSpaceColorSpec(sItem.ColorKey, out c1, out c2, out g);
                    Brush fg = isCur ? (tinted ? (Brush)new SolidColorBrush(c1) : Palette.Ink) : Palette.FrameMuted;
                    Brush bg = isCur
                        ? (tinted ? (Brush)new SolidColorBrush(Color.FromArgb(46, c1.R, c1.G, c1.B)) : Palette.FrameWash)
                        : Brushes.Transparent;
                    var btn = new Border
                    {
                        Width = 26,
                        Height = 26,
                        CornerRadius = new CornerRadius(8),
                        Background = bg,
                        Margin = new Thickness(1, 0, 1, 0),
                        Cursor = Cursors.Hand,
                        Opacity = isCur ? 1.0 : 0.78,
                        ToolTip = isCur ? (sItem.Name + " — click for Space menu") : (sItem.Name + " (Alt+" + (i + 1) + ")"),
                        Child = VectorIcons.Draw(VectorIcons.GetSpaceIconPath(sItem.IconName), fg, 12, 1.5)
                    };
                    int capIdx = i;
                    bool capCur = isCur;
                    btn.MouseEnter += (s, e) =>
                    {
                        if (!capCur) btn.Background = Palette.FrameHover;
                        btn.Opacity = 1.0;
                    };
                    btn.MouseLeave += (s, e) =>
                    {
                        btn.Background = bg;
                        btn.Opacity = capCur ? 1.0 : 0.78;
                    };
                    btn.MouseLeftButtonUp += (s, e) =>
                    {
                        e.Handled = true;
                        if (capCur) ShowSpacesMenu(btn);
                        else CycleSpace(capIdx);
                    };
                    _spaceButtonsPanel.Children.Add(btn);
                }
            }
            ApplyChromeThemeBrush();

            if (_spaceDotsPanel != null)
            {
                _spaceDotsPanel.Children.Clear();
                for (int i = 0; i < Store.Spaces.Count; i++)
                {
                    var sItem = Store.Spaces[i];
                    bool isCur = sItem.Id == sp.Id;
                    var dot = new Border
                    {
                        Width = isCur ? 14 : 6,
                        Height = 6,
                        CornerRadius = new CornerRadius(3),
                        Margin = new Thickness(2.5, 0, 2.5, 0),
                        Background = isCur ? Palette.Ink : Palette.Faint,
                        Cursor = Cursors.Hand,
                        ToolTip = sItem.Name + " Space (Alt+" + (i + 1) + ")"
                    };
                    int capIdx = i;
                    dot.MouseLeftButtonDown += (sender, ev) =>
                    {
                        ev.Handled = true;
                        CycleSpace(capIdx);
                    };
                    _spaceDotsPanel.Children.Add(dot);
                }
            }
        }

        private void UpdateHelmButtons()
        {
            bool canBack = _activeTab != null && _activeTab.WebView != null && _activeTab.WebView.CanGoBack;
            bool canFwd = _activeTab != null && _activeTab.WebView != null && _activeTab.WebView.CanGoForward;
            bool loading = _activeTab != null && _activeTab.IsLoading;
            if (_backBtn != null)
            {
                _backBtn.Opacity = canBack ? 1.0 : 0.3;
                _backBtn.IsHitTestVisible = canBack;
            }
            if (_forwardBtn != null)
            {
                _forwardBtn.Opacity = canFwd ? 1.0 : 0.3;
                _forwardBtn.IsHitTestVisible = canFwd;
            }
            if (_reloadBtn != null)
            {
                _reloadBtn.Child = VectorIcons.Draw(loading ? VectorIcons.StopPath : VectorIcons.ReloadPath, Palette.FrameMuted, 11, 1.45);
                _reloadBtn.ToolTip = loading ? "Stop loading (Esc)" : "Reload (Ctrl+R)";
            }
            if (_loadingLine != null)
            {
                _loadingLine.Background = Palette.Ink;
                _loadingLine.Visibility = (Store.Prefs.SidebarCollapsed && Store.Prefs.LoadingLineWhenHidden && loading)
                    ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void UpdateBookmarkDoorIcon()
        {
            if (_bmDoor == null) return;
            bool bookmarked = _activeTab != null && !string.IsNullOrEmpty(_activeTab.Url) &&
                Store.Bookmarks.Any(b => string.Equals(b.Url, _activeTab.Url, StringComparison.OrdinalIgnoreCase));
            _bmDoor.Child = bookmarked
                ? VectorIcons.DrawFilled(VectorIcons.BookmarkPath, Palette.Ink, 11)
                : VectorIcons.Draw(VectorIcons.BookmarkPath, Palette.FrameMuted, 11, 1.45);
        }

        private void UpdateFooterButtons()
        {
            bool buttonsTop = Store.Prefs.ButtonsAtTop;
            bool isTop = string.Equals(Store.Prefs.TabLayout, "Top", StringComparison.OrdinalIgnoreCase);
            bool showAtTop = buttonsTop || isTop;
            bool hasActiveDl = Downloads.Any(d => d.State == "Downloading...");
            bool showDl = Store.Prefs.AlwaysShowDownloadsButton || hasActiveDl;
            if (_topExtDoor != null) _topExtDoor.Visibility = (showAtTop && Store.Prefs.ShowExtBtn) ? Visibility.Visible : Visibility.Collapsed;
            if (_topDlDoor != null) _topDlDoor.Visibility = (showAtTop && showDl) ? Visibility.Visible : Visibility.Collapsed;
            if (_bmDoor != null) _bmDoor.Visibility = (showAtTop && Store.Prefs.ShowBookmarksBtn) ? Visibility.Visible : Visibility.Collapsed;

            bool showSpaceBtns = Store.Prefs.SpacesEnabled && Store.Prefs.ShowSpaceButtons && !showAtTop;
            bool isIconsOnly = string.Equals(Store.Prefs.TabLayout, "IconsOnly", StringComparison.OrdinalIgnoreCase);
            if (_spaceFooterBtn != null) _spaceFooterBtn.Visibility = (isIconsOnly && !showSpaceBtns && (Store.Prefs.SpacesEnabled || Store.Prefs.ShowProfileBtn)) ? Visibility.Visible : Visibility.Collapsed;
            if (_spaceSwitcherPill != null) _spaceSwitcherPill.Visibility = (!showSpaceBtns && !isIconsOnly && (Store.Prefs.SpacesEnabled || Store.Prefs.ShowProfileBtn)) ? Visibility.Visible : Visibility.Collapsed;
            if (_spaceButtonsPanel != null) _spaceButtonsPanel.Visibility = showSpaceBtns ? Visibility.Visible : Visibility.Collapsed;
            if (_footerDoorsWrap != null) _footerDoorsWrap.HorizontalAlignment = showSpaceBtns ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            if (_bmFooterBtn != null) _bmFooterBtn.Visibility = (!showAtTop && Store.Prefs.ShowBookmarksBtn) ? Visibility.Visible : Visibility.Collapsed;
            if (_extFooterBtn != null) _extFooterBtn.Visibility = (!showAtTop && Store.Prefs.ShowExtBtn) ? Visibility.Visible : Visibility.Collapsed;
            if (_dlFooterBtn != null) _dlFooterBtn.Visibility = (!showAtTop && showDl) ? Visibility.Visible : Visibility.Collapsed;
            if (_dlFooterDot != null)
            {
                _dlFooterDot.Background = Palette.UpdateDot;
                _dlFooterDot.Visibility = (showDl && hasActiveDl) ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void UpdateMediaPlayerCard()
        {
            if (_mediaPlayerCard == null) return;
            if (!Store.Prefs.ShowPlayingInOtherTabs || string.Equals(Store.Prefs.TabLayout, "IconsOnly", StringComparison.OrdinalIgnoreCase))
            {
                _mediaPlayerCard.Visibility = Visibility.Collapsed;
                return;
            }
            var playing = _allTabs.FirstOrDefault(t => t != _activeTab && t.IsAudible);
            if (playing == null)
            {
                _mediaPlayerCard.Visibility = Visibility.Collapsed;
                return;
            }
            _mediaPlayerCard.Background = Palette.FrameTile;
            var dock = new DockPanel();
            var muteBtn = new Border
            {
                Width = 22, Height = 22, CornerRadius = new CornerRadius(6),
                Background = Brushes.Transparent, Cursor = Cursors.Hand,
                ToolTip = playing.IsMuted ? "Unmute" : "Mute",
                Child = new TextBlock { Text = playing.IsMuted ? "🔇" : "🔊", FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            var capTab = playing;
            muteBtn.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                capTab.IsMuted = !capTab.IsMuted;
                if (capTab.WebView != null && capTab.IsWebViewInitialized && capTab.WebView.CoreWebView2 != null)
                    capTab.WebView.CoreWebView2.IsMuted = capTab.IsMuted;
                UpdateMediaPlayerCard();
            };
            DockPanel.SetDock(muteBtn, Dock.Right);
            dock.Children.Add(muteBtn);

            var txt = new TextBlock
            {
                Text = playing.DisplayTitle,
                FontSize = 11.5,
                Foreground = Palette.Ink,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Cursor = Cursors.Hand
            };
            txt.MouseLeftButtonUp += async (s, e) => { e.Handled = true; await SelectTabAsync(capTab); };
            dock.Children.Add(txt);
            _mediaPlayerCard.Child = dock;
            _mediaPlayerCard.Visibility = Visibility.Visible;
        }

        private double GetTopBarHeight()
        {
            if (_isFullScreen) return 0;
            if (Store.Prefs != null && string.Equals(Store.Prefs.TabLayout, "Top", StringComparison.OrdinalIgnoreCase))
                return 48;
            string mode = Store.Prefs != null ? (Store.Prefs.TopBarClearance ?? "Notch") : "Notch";
            if (string.Equals(mode, "Compact", StringComparison.OrdinalIgnoreCase)) return 28;
            if (string.Equals(mode, "Standard", StringComparison.OrdinalIgnoreCase)) return 48;
            return 36; // Notch / Dynamic Island default
        }

        private Border CreateTrafficLightDot(string tooltip, UIElement glyph, Action onClick)
        {
            var dot = new Border
            {
                Width = 12,
                Height = 12,
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(0.5),
                Cursor = Cursors.Hand,
                ToolTip = tooltip,
                Child = glyph
            };
            WindowChrome.SetIsHitTestVisibleInChrome(dot, true);
            dot.MouseLeftButtonDown += (s, e) => { e.Handled = true; };
            dot.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                onClick();
            };
            return dot;
        }

        private void UpdateTrafficLightsVisual()
        {
            if (_tlClose == null || _tlMin == null || _tlMax == null) return;
            bool lit = IsActive || _tlHovered;
            _tlClose.Background = lit ? Palette.TrafficClose : Palette.RestingLight;
            _tlMin.Background = lit ? Palette.TrafficMin : Palette.RestingLight;
            _tlMax.Background = lit ? Palette.TrafficMax : Palette.RestingLight;
            _tlClose.BorderBrush = lit ? Palette.TrafficCloseEdge : Brushes.Transparent;
            _tlMin.BorderBrush = lit ? Palette.TrafficMinEdge : Brushes.Transparent;
            _tlMax.BorderBrush = lit ? Palette.TrafficMaxEdge : Brushes.Transparent;
            Visibility gVis = _tlHovered ? Visibility.Visible : Visibility.Collapsed;
            if (_tlCloseGlyph != null) _tlCloseGlyph.Visibility = gVis;
            if (_tlMinGlyph != null) _tlMinGlyph.Visibility = gVis;
            if (_tlMaxGlyph != null) _tlMaxGlyph.Visibility = gVis;
        }

        private void ApplyCaptionButtonStyle()
        {
            string style = Store.Prefs != null ? (Store.Prefs.WindowButtonsStyle ?? "TrafficLights") : "TrafficLights";
            bool traffic = string.Equals(style, "TrafficLights", StringComparison.OrdinalIgnoreCase);
            bool classic = string.Equals(style, "Classic", StringComparison.OrdinalIgnoreCase);
            if (_trafficLightsPanel != null)
            {
                _trafficLightsPanel.Visibility = traffic ? Visibility.Visible : Visibility.Collapsed;
                UpdateTrafficLightsVisual();
            }
            Border[] btns = new[] { _minBtn, _maxBtn, _closeBtn };
            foreach (var b in btns)
            {
                if (b == null) continue;
                b.Visibility = traffic ? Visibility.Collapsed : Visibility.Visible;
                b.Width = classic ? 46 : 28;
                b.Height = classic ? Math.Min(40, GetTopBarHeight()) : 26;
                b.CornerRadius = new CornerRadius(classic ? 0 : 7);
                b.Margin = classic ? new Thickness(0) : new Thickness(2, 0, 0, 0);
            }
            if (_topTabBarBorder != null)
                _topTabBarBorder.Padding = (!traffic && classic) ? new Thickness(10, 0, 0, 0) : new Thickness(10, 0, 10, 0);
        }

        private static void RetintChromeButton(Border btn, Brush strokeBrush)
        {
            if (btn == null || btn.Child == null) return;
            var path = btn.Child as System.Windows.Shapes.Path;
            if (path != null) { path.Stroke = strokeBrush; return; }
            var tb = btn.Child as TextBlock;
            if (tb != null) { tb.Foreground = strokeBrush; return; }
            var canvas = btn.Child as Canvas;
            if (canvas != null)
            {
                foreach (UIElement child in canvas.Children)
                {
                    var p = child as System.Windows.Shapes.Path;
                    if (p != null) p.Stroke = strokeBrush;
                }
            }
            var vb = btn.Child as Viewbox;
            if (vb != null && vb.Child is System.Windows.Shapes.Path)
                ((System.Windows.Shapes.Path)vb.Child).Stroke = strokeBrush;
            else if (vb != null && vb.Child is Canvas)
            {
                foreach (UIElement child in ((Canvas)vb.Child).Children)
                {
                    var p = child as System.Windows.Shapes.Path;
                    if (p != null) p.Stroke = strokeBrush;
                }
            }
        }

        private void EnsureWordmarkPixelsLoaded()
        {
            if (_wordmarkOrigPixels != null) return;
            try
            {
                using (var stream = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("find_wordmark.png"))
                {
                    if (stream == null) return;
                    var decoder = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                    if (decoder.Frames.Count == 0) return;
                    var fmt = new FormatConvertedBitmap(decoder.Frames[0], PixelFormats.Bgra32, null, 0);
                    _wordmarkW = fmt.PixelWidth;
                    _wordmarkH = fmt.PixelHeight;
                    _wordmarkStride = _wordmarkW * 4;
                    _wordmarkOrigPixels = new byte[_wordmarkStride * _wordmarkH];
                    fmt.CopyPixels(_wordmarkOrigPixels, _wordmarkStride, 0);
                }
            }
            catch { }
        }

        private static Color LiftTintForPlushFur(Color c)
        {
            int maxC = Math.Max(c.R, Math.Max(c.G, c.B));
            double lift = maxC > 10 ? (220.0 / maxC) : 1.0;
            if (lift < 1.0) lift = 1.0;
            if (lift > 3.2) lift = 3.2;
            byte lr = (byte)Math.Min(255, (int)Math.Round(c.R * lift));
            byte lg = (byte)Math.Min(255, (int)Math.Round(c.G * lift));
            byte lb = (byte)Math.Min(255, (int)Math.Round(c.B * lift));
            return Color.FromRgb(
                (byte)(lr * 0.42 + 255 * 0.58),
                (byte)(lg * 0.42 + 255 * 0.58),
                (byte)(lb * 0.42 + 255 * 0.58));
        }

        private void UpdateBlankWordmarkTint(Color colorA, Color colorB, bool hasThemeColor)
        {
            if (_blankWordmarkImage == null) return;
            EnsureWordmarkPixelsLoaded();
            if (_wordmarkOrigPixels == null || _wordmarkW <= 0 || _wordmarkH <= 0) return;

            try
            {
                byte[] dst = new byte[_wordmarkOrigPixels.Length];
                Color tA = hasThemeColor ? LiftTintForPlushFur(colorA) : Colors.White;
                Color tB = hasThemeColor ? LiftTintForPlushFur(colorB) : Colors.White;

                for (int y = 0; y < _wordmarkH; y++)
                {
                    int rowOff = y * _wordmarkStride;
                    for (int x = 0; x < _wordmarkW; x++)
                    {
                        int o = rowOff + x * 4;
                        byte a = _wordmarkOrigPixels[o + 3];
                        if (a == 0)
                        {
                            dst[o] = 0; dst[o + 1] = 0; dst[o + 2] = 0; dst[o + 3] = 0;
                            continue;
                        }
                        byte b = _wordmarkOrigPixels[o];
                        byte g = _wordmarkOrigPixels[o + 1];
                        byte r = _wordmarkOrigPixels[o + 2];
                        int lum = (r * 299 + g * 587 + b * 114) / 1000;
                        if (!hasThemeColor || lum <= 72)
                        {
                            dst[o] = b; dst[o + 1] = g; dst[o + 2] = r; dst[o + 3] = a;
                        }
                        else
                        {
                            double u = _wordmarkW > 1 ? ((double)x / (_wordmarkW - 1)) : 0.0;
                            double tr = (tA.R + (tB.R - tA.R) * u) / 255.0;
                            double tg = (tA.G + (tB.G - tA.G) * u) / 255.0;
                            double tb = (tA.B + (tB.B - tA.B) * u) / 255.0;
                            dst[o] = (byte)Math.Min(255, (int)Math.Round(b * tb));
                            dst[o + 1] = (byte)Math.Min(255, (int)Math.Round(g * tg));
                            dst[o + 2] = (byte)Math.Min(255, (int)Math.Round(r * tr));
                            dst[o + 3] = a;
                        }
                    }
                }

                var wb = new WriteableBitmap(_wordmarkW, _wordmarkH, 96, 96, PixelFormats.Bgra32, null);
                wb.WritePixels(new Int32Rect(0, 0, _wordmarkW, _wordmarkH), dst, _wordmarkStride, 0);
                wb.Freeze();
                _blankWordmarkImage.Source = wb;
            }
            catch { }
        }

        private void RefreshChromeIconBrushes()
        {
            Border[] iconBtns = new[]
            {
                _sidebarFoldBtn, _backBtn, _forwardBtn, _reloadBtn, _homeBtn,
                _topExtDoor, _topDlDoor, _bmDoor,
                _extFooterBtn, _bmFooterBtn, _dlFooterBtn, _settingsFooterBtn,
                _minBtn, _maxBtn, _closeBtn
            };
            foreach (var b in iconBtns) RetintChromeButton(b, Palette.FrameMuted);
            if (_pinsDividerLine != null) _pinsDividerLine.Background = Palette.Hairline;
            if (_foldersDividerLine != null) _foldersDividerLine.Background = Palette.Hairline;
            RefreshSidebarFolders();
            ApplyThemedScrollBarStyle(this);
            if (_drawerScroll != null) ApplyThemedScrollBarStyle(_drawerScroll);
            if (_downloadLiveCard != null)
            {
                _downloadLiveCard.Background = Palette.Ground;
                _downloadLiveCard.BorderBrush = _downloadLiveHovered ? Palette.InkGhostEdge : Palette.CardEdge;
                _downloadLiveName.Foreground = Palette.Ink;
                _downloadLiveMeta.Foreground = Palette.Muted;
                _downloadLiveSpeed.Foreground = Palette.Ink;
                _downloadLiveCountBadge.Background = Palette.FrameWash;
                _downloadLiveCountText.Foreground = Palette.Ink;
                _downloadLiveIconBadge.Background = Palette.FrameWash;
                if (_downloadLiveWavePath != null) _downloadLiveWavePath.Stroke = GetUiAccentBrush();
                if (_downloadLiveIndetPath != null) _downloadLiveIndetPath.Stroke = GetUiAccentBrush();
                RetintChromeButton(_downloadLivePauseBtn, Palette.FrameMuted);
                RetintChromeButton(_downloadLiveActionBtn, Palette.FrameMuted);
                _downloadLiveLastIconKey = "";
                UpdateDownloadLiveCard();
            }
        }

        private static string SidebarFoldersPath
        {
            get { return Path.Combine(Path.GetDirectoryName(Store.WebViewDataDir), "folders.json"); }
        }

        private void LoadSidebarFolders()
        {
            if (_foldersLoaded) return;
            _foldersLoaded = true;
            try
            {
                if (File.Exists(SidebarFoldersPath))
                {
                    var ser = new System.Web.Script.Serialization.JavaScriptSerializer();
                    var list = ser.Deserialize<List<SidebarFolder>>(File.ReadAllText(SidebarFoldersPath));
                    if (list != null) _sidebarFolders = list;
                }
            }
            catch { }
        }

        private void SaveSidebarFolders()
        {
            try
            {
                var ser = new System.Web.Script.Serialization.JavaScriptSerializer();
                File.WriteAllText(SidebarFoldersPath, ser.Serialize(_sidebarFolders));
            }
            catch { }
        }

        private void RefreshSidebarFolders()
        {
            if (_foldersPanel == null) return;
            LoadSidebarFolders();
            _foldersPanel.Children.Clear();
            bool show = Store.Prefs != null && Store.Prefs.ShowTabFolders &&
                !string.Equals(Store.Prefs.TabLayout, "IconsOnly", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(Store.Prefs.TabLayout, "Top", StringComparison.OrdinalIgnoreCase);
            _foldersPanel.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            if (_foldersDivider != null) _foldersDivider.Visibility = Visibility.Visible;
            if (!show) return;

            string activeSpace = Store.Prefs != null && !string.IsNullOrEmpty(Store.Prefs.ActiveSpaceId) ? Store.Prefs.ActiveSpaceId : "default";
            var ordered = _sidebarFolders
                .Where(f => string.Equals(string.IsNullOrEmpty(f.SpaceId) ? "default" : f.SpaceId, activeSpace, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(f => f.Pinned)
                .ToList();
            foreach (var folder in ordered)
            {
                var cap = folder;
                Color accent = ParseHexColor(cap.ColorHex, Color.FromRgb(110, 86, 207));
                byte bodyBgAlpha = Palette.IsDark ? (byte)18 : (byte)14;
                byte bdAlpha = Palette.IsDark ? (byte)36 : (byte)28;
                var card = new Border
                {
                    CornerRadius = new CornerRadius(12),
                    Background = new SolidColorBrush(Color.FromArgb(bodyBgAlpha, accent.R, accent.G, accent.B)),
                    BorderBrush = new SolidColorBrush(Color.FromArgb(bdAlpha, accent.R, accent.G, accent.B)),
                    BorderThickness = new Thickness(1),
                    Margin = new Thickness(0, 2, 0, 5),
                    Padding = new Thickness(4, 4, 4, cap.Expanded && cap.Links != null && cap.Links.Count > 0 ? 5 : 4),
                    Tag = cap
                };
                var cardStack = new StackPanel();

                var hdr = new DockPanel { Cursor = Cursors.Hand, Background = Brushes.Transparent };
                var hdrPill = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Background = Brushes.Transparent,
                    Padding = new Thickness(6, 4, 6, 4),
                    Child = hdr
                };
                hdrPill.MouseEnter += (hs, he) => hdrPill.Background = Palette.FrameHover;
                hdrPill.MouseLeave += (hs, he) => hdrPill.Background = Brushes.Transparent;

                var ic = DrawFolderVectorIcon(cap.Icon, 13, Palette.FrameMuted);
                ic.Margin = new Thickness(0, 0, 7, 0);
                ic.VerticalAlignment = VerticalAlignment.Center;
                DockPanel.SetDock(ic, Dock.Left);
                hdr.Children.Add(ic);

                int linkCount = cap.Links != null ? cap.Links.Count : 0;
                if (!cap.Expanded && linkCount > 0)
                {
                    // Collapsed card: horizontal mini-stack of up to 3 site badges + count (matches reference "Reading list")
                    var previewStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
                    var sampleLinks = cap.Links.Take(3).ToList();
                    foreach (var sl in sampleLinks)
                    {
                        var miniIcon = new Border
                        {
                            Margin = new Thickness(2, 0, 0, 0),
                            VerticalAlignment = VerticalAlignment.Center,
                            Child = CreateMiniDomainBadge(sl.Url, 13)
                        };
                        previewStack.Children.Add(miniIcon);
                    }
                    previewStack.Children.Add(new TextBlock
                    {
                        Text = linkCount.ToString(),
                        FontSize = 11.5,
                        FontWeight = FontWeights.Medium,
                        Foreground = Palette.FrameMuted,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(5, 0, 1, 0)
                    });
                    DockPanel.SetDock(previewStack, Dock.Right);
                    hdr.Children.Add(previewStack);
                }
                else if (cap.Pinned)
                {
                    var pinGlyph = VectorIcons.Draw(VectorIcons.PinSmallPath, Palette.FrameMuted, 11, 1.4);
                    var pinWrap = new Border { Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Opacity = 0.72, Child = pinGlyph };
                    DockPanel.SetDock(pinWrap, Dock.Right);
                    hdr.Children.Add(pinWrap);
                }

                var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                titleRow.Children.Add(new TextBlock
                {
                    Text = string.IsNullOrEmpty(cap.Name) ? "Folder" : cap.Name,
                    FontSize = 12.5,
                    FontWeight = FontWeights.Medium,
                    Foreground = Palette.Ink,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                var chev = VectorIcons.Draw(cap.Expanded ? VectorIcons.ChevronUpPath : VectorIcons.ChevronDownPath, Palette.FrameMuted, 9.5, 1.65);
                titleRow.Children.Add(new Border { Margin = new Thickness(6, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center, Opacity = 0.75, Child = chev });
                hdr.Children.Add(titleRow);

                hdrPill.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    cap.Expanded = !cap.Expanded;
                    SaveSidebarFolders();
                    RefreshSidebarFolders();
                };
                hdrPill.MouseRightButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    ShowThemedFolderMenu(cap, hdrPill);
                };
                cardStack.Children.Add(hdrPill);

                if (cap.Expanded && cap.Links != null && cap.Links.Count > 0)
                {
                    var linksStack = new StackPanel { Margin = new Thickness(2, 2, 0, 0) };
                    foreach (var lnk in cap.Links.ToList())
                    {
                        var capLink = lnk;
                        var row = new Border
                        {
                            CornerRadius = new CornerRadius(8),
                            Padding = new Thickness(8, 5, 8, 5),
                            Margin = new Thickness(0, 1, 0, 0),
                            Cursor = Cursors.Hand,
                            Background = Brushes.Transparent
                        };
                        var rowDock = new DockPanel();
                        var rm = new Border
                        {
                            Width = 16,
                            Height = 16,
                            CornerRadius = new CornerRadius(8),
                            Background = Brushes.Transparent,
                            Visibility = Visibility.Collapsed,
                            Margin = new Thickness(6, 0, 0, 0),
                            VerticalAlignment = VerticalAlignment.Center,
                            Child = VectorIcons.Draw(VectorIcons.CloseSmallPath, Palette.FrameMuted, 8.5, 1.65)
                        };
                        rm.MouseLeftButtonUp += (rs, re) =>
                        {
                            re.Handled = true;
                            cap.Links.Remove(capLink);
                            SaveSidebarFolders();
                            RefreshSidebarFolders();
                        };
                        DockPanel.SetDock(rm, Dock.Right);
                        rowDock.Children.Add(rm);

                        var lnkBadge = new Border
                        {
                            Margin = new Thickness(0, 0, 8, 0),
                            VerticalAlignment = VerticalAlignment.Center,
                            Child = CreateMiniDomainBadge(capLink.Url, 14)
                        };
                        DockPanel.SetDock(lnkBadge, Dock.Left);
                        rowDock.Children.Add(lnkBadge);

                        rowDock.Children.Add(new TextBlock
                        {
                            Text = string.IsNullOrEmpty(capLink.Title) ? capLink.Url : capLink.Title,
                            FontSize = 12,
                            Foreground = Palette.FrameMuted,
                            VerticalAlignment = VerticalAlignment.Center,
                            TextTrimming = TextTrimming.CharacterEllipsis
                        });
                        row.Child = rowDock;
                        row.MouseEnter += (ms, me) => { row.Background = Palette.FrameHover; rm.Visibility = Visibility.Visible; };
                        row.MouseLeave += (ms, me) => { row.Background = Brushes.Transparent; rm.Visibility = Visibility.Collapsed; };
                        row.MouseLeftButtonUp += (ms, me) => { me.Handled = true; CreateAndSelectTab(capLink.Url, false, false); };
                        row.MouseRightButtonUp += (ms, me) =>
                        {
                            me.Handled = true;
                            var linkPop = new System.Windows.Controls.Primitives.Popup { PlacementTarget = row, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom, StaysOpen = false, AllowsTransparency = true };
                            var lStack = new StackPanel();
                            linkPop.Child = new Border { Background = Palette.MenuBg, BorderBrush = Palette.MenuBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(4), Child = lStack };
                            AddPopupMenuItem(linkPop, lStack, "Move Out to Pinned Tabs", "", () =>
                            {
                                CreateAndSelectTab(capLink.Url, false, false);
                                if (_activeTab != null) _activeTab.Pinned = true;
                                cap.Links.Remove(capLink);
                                SaveSidebarFolders();
                                RefreshTabRows();
                                RefreshSidebarFolders();
                            });
                            AddPopupMenuItem(linkPop, lStack, "Move Out to Regular Tabs", "", () =>
                            {
                                CreateAndSelectTab(capLink.Url, false, false);
                                cap.Links.Remove(capLink);
                                SaveSidebarFolders();
                                RefreshSidebarFolders();
                            });
                            AddPopupMenuItem(linkPop, lStack, "Remove from Folder", "", () =>
                            {
                                cap.Links.Remove(capLink);
                                SaveSidebarFolders();
                                RefreshSidebarFolders();
                            });
                            linkPop.IsOpen = true;
                        };
                        linksStack.Children.Add(row);
                    }
                    cardStack.Children.Add(linksStack);
                }

                card.Child = cardStack;
                _foldersPanel.Children.Add(card);
            }

            // Quiet "+ New Folder" button
            var addBtn = new Border
            {
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(8, 4, 8, 4),
                Margin = new Thickness(0, 1, 0, 2),
                Cursor = Cursors.Hand,
                Background = Brushes.Transparent,
                Child = new TextBlock
                {
                    Text = "+ New folder",
                    FontSize = 11.5,
                    Foreground = Palette.FrameMuted
                }
            };
            addBtn.MouseEnter += (s, e) => addBtn.Background = Palette.FrameHover;
            addBtn.MouseLeave += (s, e) => addBtn.Background = Brushes.Transparent;
            addBtn.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                string[] palette = new[] { "#6E56CF", "#2A8F82", "#C2832D", "#3B82F6", "#D6456B" };
                string[] icons = new[] { "design", "plane", "book", "code", "star" };
                string curSpace = Store.Prefs != null && !string.IsNullOrEmpty(Store.Prefs.ActiveSpaceId) ? Store.Prefs.ActiveSpaceId : "default";
                int idx = _sidebarFolders.Count(f => string.Equals(string.IsNullOrEmpty(f.SpaceId) ? "default" : f.SpaceId, curSpace, StringComparison.OrdinalIgnoreCase));
                _sidebarFolders.Add(new SidebarFolder
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Name = "Folder " + (idx + 1),
                    Icon = icons[idx % icons.Length],
                    ColorHex = palette[idx % palette.Length],
                    SpaceId = curSpace,
                    Pinned = false,
                    Expanded = true,
                    Links = new List<SidebarFolderLink>()
                });
                SaveSidebarFolders();
                RefreshSidebarFolders();
            };
            _foldersPanel.Children.Add(addBtn);
        }

        private void ShowThemedFolderMenu(SidebarFolder cap, UIElement anchor)
        {
            var popup = new System.Windows.Controls.Primitives.Popup
            {
                PlacementTarget = anchor,
                Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom,
                StaysOpen = false,
                AllowsTransparency = true
            };
            var stack = new StackPanel { Orientation = Orientation.Vertical };
            var card = new Border
            {
                Background = Palette.MenuBg,
                BorderBrush = Palette.MenuBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(5),
                MinWidth = 200,
                Child = stack
            };
            popup.Child = card;

            AddPopupMenuItem(popup, stack, "Rename Folder…", "", () =>
            {
                ShowRenameFolderDialog(cap);
            });
            AddPopupMenuItem(popup, stack, "Add Current Tab to Folder", "", () =>
            {
                if (_activeTab != null && !string.IsNullOrEmpty(_activeTab.Url) && _activeTab.Url != "about:blank")
                {
                    if (cap.Links == null) cap.Links = new List<SidebarFolderLink>();
                    cap.Links.Add(new SidebarFolderLink { Title = _activeTab.DisplayTitle, Url = _activeTab.Url });
                    cap.Expanded = true;
                    SaveSidebarFolders();
                    RefreshSidebarFolders();
                }
            });
            AddPopupMenuItem(popup, stack, cap.Pinned ? "Unpin Folder" : "Pin Folder to Top", "", () =>
            {
                cap.Pinned = !cap.Pinned;
                SaveSidebarFolders();
                RefreshSidebarFolders();
            });
            AddPopupSeparator(stack);

            // Expandable Colors (16 curated rounded color cubes)
            var colorsBox = new Border
            {
                Visibility = Visibility.Collapsed,
                CornerRadius = new CornerRadius(9),
                Background = Palette.Wash,
                Padding = new Thickness(6),
                Margin = new Thickness(4, 2, 4, 4)
            };
            var colorsGrid = new WrapPanel { Width = 144 };
            string[] cubeColors = new[]
            {
                "#6E56CF", "#8B5CF6", "#3B82F6", "#0EA5E9",
                "#14B8A6", "#10B981", "#22C55E", "#84CC16",
                "#EAB308", "#F97316", "#EF4444", "#EC4899",
                "#D946EF", "#64748B", "#78716C", "#1E293B"
            };
            foreach (string hex in cubeColors)
            {
                string h = hex;
                var cube = new Border
                {
                    Width = 26,
                    Height = 26,
                    CornerRadius = new CornerRadius(7),
                    Margin = new Thickness(5),
                    Background = new SolidColorBrush(ParseHexColor(h, Colors.SlateGray)),
                    BorderBrush = string.Equals(cap.ColorHex, h, StringComparison.OrdinalIgnoreCase) ? Palette.Ink : Palette.Hairline,
                    BorderThickness = new Thickness(string.Equals(cap.ColorHex, h, StringComparison.OrdinalIgnoreCase) ? 2 : 1),
                    Cursor = Cursors.Hand
                };
                cube.MouseLeftButtonUp += (cs, ce) =>
                {
                    ce.Handled = true;
                    cap.ColorHex = h;
                    SaveSidebarFolders();
                    popup.IsOpen = false;
                    RefreshSidebarFolders();
                };
                colorsGrid.Children.Add(cube);
            }
            colorsBox.Child = colorsGrid;

            // Expandable Icons (all Workspace icons in a clean rounded box, no words)
            var iconsBox = new Border
            {
                Visibility = Visibility.Collapsed,
                CornerRadius = new CornerRadius(9),
                Background = Palette.Wash,
                Padding = new Thickness(6),
                Margin = new Thickness(4, 2, 4, 4)
            };
            var iconsGrid = new WrapPanel { Width = 160 };
            string[] wsIcons = new[]
            {
                "folder", "home", "work", "design", "code", "game", "music", "book",
                "plane", "cart", "lab", "bolt", "flame", "moon", "star", "heart"
            };
            foreach (string ico in wsIcons)
            {
                string icStr = ico;
                var icTile = new Border
                {
                    Width = 30,
                    Height = 30,
                    CornerRadius = new CornerRadius(7),
                    Margin = new Thickness(5),
                    Background = string.Equals(cap.Icon, icStr, StringComparison.OrdinalIgnoreCase) ? Palette.FrameWash : Brushes.Transparent,
                    Cursor = Cursors.Hand,
                    Child = DrawFolderVectorIcon(icStr, 14, Brushes.White)
                };
                icTile.MouseEnter += (ms, me) => icTile.Background = Palette.FrameHover;
                icTile.MouseLeave += (ms, me) => icTile.Background = string.Equals(cap.Icon, icStr, StringComparison.OrdinalIgnoreCase) ? Palette.FrameWash : Brushes.Transparent;
                icTile.MouseLeftButtonUp += (is2, ie2) =>
                {
                    ie2.Handled = true;
                    cap.Icon = icStr;
                    SaveSidebarFolders();
                    popup.IsOpen = false;
                    RefreshSidebarFolders();
                };
                iconsGrid.Children.Add(icTile);
            }
            iconsBox.Child = iconsGrid;

            AddPopupToggleRow(stack, "Colors", "▸", () =>
            {
                colorsBox.Visibility = colorsBox.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
                iconsBox.Visibility = Visibility.Collapsed;
            });
            stack.Children.Add(colorsBox);

            AddPopupToggleRow(stack, "Icons", "▸", () =>
            {
                iconsBox.Visibility = iconsBox.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
                colorsBox.Visibility = Visibility.Collapsed;
            });
            stack.Children.Add(iconsBox);

            AddPopupSeparator(stack);
            AddPopupMenuItem(popup, stack, "Delete Folder", "", () =>
            {
                _sidebarFolders.Remove(cap);
                SaveSidebarFolders();
                RefreshSidebarFolders();
            });
            popup.IsOpen = true;
        }

        private static FrameworkElement DrawFolderVectorIcon(string iconKey, double size, Brush stroke)
        {
            string pathData;
            switch ((iconKey ?? "folder").ToLowerInvariant())
            {
                case "home": pathData = "M3 8l5-4.5L13 8v5H9.5V9.5h-3V13H3z"; break;
                case "work": pathData = "M2.5 5.5h11v7.5h-11zM5.5 5.5V4a1 1 0 0 1 1-1h3a1 1 0 0 1 1 1v1.5"; break;
                case "design": pathData = "M8 2.5a5.5 5.5 0 1 0 0 11h.8a1.2 1.2 0 0 0 0-2.4H8a1.5 1.5 0 0 1 0-3h3.2a2.3 2.3 0 0 0 2.3-2.3A3.3 3.3 0 0 0 8 2.5z"; break;
                case "code": pathData = "M5.5 5L2.5 8l3 3M10.5 5l3 3-3 3M9 3.5L7 12.5"; break;
                case "game": pathData = "M3 6.5h10a1.5 1.5 0 0 1 1.5 1.5l-.5 3.5a1.5 1.5 0 0 1-2.5.8L10 11H6l-1.5 1.3A1.5 1.5 0 0 1 2 11.5L1.5 8A1.5 1.5 0 0 1 3 6.5zM5 8.5v2M4 9.5h2"; break;
                case "music": pathData = "M6 12V4.5l7-1.5v7.5M4.5 12a1.5 1.5 0 1 0 1.5-1.5A1.5 1.5 0 0 0 4.5 12zM11.5 10.5a1.5 1.5 0 1 0 1.5-1.5 1.5 1.5 0 0 0-1.5 1.5z"; break;
                case "book": pathData = "M2.5 3.5h4.5a1.5 1.5 0 0 1 1.5 1.5v8a1.5 1.5 0 0 0-1.5-1.5H2.5zM13.5 3.5H9a1.5 1.5 0 0 0-1.5 1.5v8a1.5 1.5 0 0 1 1.5-1.5h4.5z"; break;
                case "plane": pathData = "M13.5 2.5L2.5 7l4.2 1.8L8.5 13l5-10.5z"; break;
                case "cart": pathData = "M2 3h2l1.5 7h7l1.5-5H5M6 12.5a.8.8 0 1 0 .01 0M11.5 12.5a.8.8 0 1 0 .01 0"; break;
                case "lab": pathData = "M6 2.5h4M7 2.5v4l-3.5 6h9L9 6.5v-4"; break;
                case "bolt": pathData = "M9 2L4 9h4l-1 5 5-7H8z"; break;
                case "flame": pathData = "M8 2.5c2 2.2 4 4.2 4 6.5a4 4 0 0 1-8 0c0-1.6.9-3.1 2-4.2 0 1.3.8 2 1.5 2 .2-1.5.5-2.9.5-4.3z"; break;
                case "moon": pathData = "M11.8 10.2A4.8 4.8 0 0 1 5.8 4.2a5 5 0 1 0 6 6z"; break;
                case "star": pathData = "M8 2.3l1.7 3.5 3.8.5-2.8 2.7.7 3.8L8 11l-3.4 1.8.7-3.8-2.8-2.7 3.8-.5z"; break;
                case "heart": pathData = "M8 13.2S2.5 9.6 2.5 5.8A3 3 0 0 1 8 4.1a3 3 0 0 1 5.5 1.7C13.5 9.6 8 13.2 8 13.2z"; break;
                default: pathData = "M2.5 4.2h4l1.3 1.4h5.7v6.6h-11z"; break;
            }
            return (FrameworkElement)VectorIcons.Draw(pathData, stroke, size, 1.45);
        }

        private void ShowRenameFolderDialog(SidebarFolder folder)
        {
            if (folder == null) return;
            var dlg = new Window
            {
                Title = "Rename Folder",
                Width = 340,
                Height = 150,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize,
                WindowStyle = WindowStyle.ToolWindow,
                Background = Palette.Ground,
                Foreground = Palette.Ink
            };
            var root = new StackPanel { Margin = new Thickness(16) };
            root.Children.Add(new TextBlock { Text = "Folder name", FontSize = 12.5, Foreground = Palette.Muted, Margin = new Thickness(0, 0, 0, 6) });
            var tb = new TextBox
            {
                Text = folder.Name ?? "",
                FontSize = 13.5,
                Padding = new Thickness(8, 5, 8, 5),
                Background = Palette.Wash,
                Foreground = Palette.Ink,
                CaretBrush = Palette.Ink,
                BorderBrush = Palette.Hairline,
                BorderThickness = new Thickness(1)
            };
            root.Children.Add(tb);
            var btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            Action commit = () =>
            {
                string nm = (tb.Text ?? "").Trim();
                if (!string.IsNullOrEmpty(nm))
                {
                    folder.Name = nm;
                    SaveSidebarFolders();
                    RefreshSidebarFolders();
                }
                dlg.Close();
            };
            tb.KeyDown += (ks, ke) =>
            {
                if (ke.Key == Key.Enter) { ke.Handled = true; commit(); }
                else if (ke.Key == Key.Escape) { ke.Handled = true; dlg.Close(); }
            };
            btns.Children.Add(CreateQuietButton("Cancel", "Cancel", () => dlg.Close()));
            btns.Children.Add(CreatePillActionButton("Save", commit));
            root.Children.Add(btns);
            dlg.Content = root;
            dlg.Loaded += (ls, le) => { tb.Focus(); tb.SelectAll(); };
            dlg.ShowDialog();
        }

        private void AddPopupToggleRow(StackPanel stack, string title, string glyph, Action onClick)
        {
            var row = new Border
            {
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 6, 10, 6),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand
            };
            var dock = new DockPanel();
            var right = new TextBlock { Text = glyph, FontSize = 11, Foreground = Palette.MenuSecondary, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(right, Dock.Right);
            dock.Children.Add(right);
            dock.Children.Add(new TextBlock { Text = title, FontSize = 12.5, Foreground = Palette.Ink, VerticalAlignment = VerticalAlignment.Center });
            row.Child = dock;
            row.MouseEnter += (s, e) => row.Background = Palette.MenuHot;
            row.MouseLeave += (s, e) => row.Background = Brushes.Transparent;
            row.MouseLeftButtonUp += (s, e) => { e.Handled = true; onClick(); };
            stack.Children.Add(row);
        }

        private void EnsureDownloadPollTimer()
        {
            bool hasLive = Downloads.Any(d => d.Operation != null && (d.State == "Downloading..." || d.State == "Paused"));
            if (hasLive)
            {
                if (_downloadPollTimer == null)
                {
                    _downloadPollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
                    _downloadPollTimer.Tick += (s, e) =>
                    {
                        var live = Downloads.Where(d => d.Operation != null && (d.State == "Downloading..." || d.State == "Paused")).ToList();
                        if (live.Count == 0)
                        {
                            _downloadPollTimer.Stop();
                            return;
                        }
                        foreach (var rec in live)
                        {
                            SyncDownloadRecordState(rec, false);
                        }
                        UpdateFooterButtons();
                        UpdateDownloadLiveCard();
                        if (_isDownloadsDrawerOpen && _drawerPopup != null && _drawerPopup.IsOpen)
                        {
                            SyncDownloadsDrawerLive();
                        }
                    };
                }
                if (!_downloadPollTimer.IsEnabled) _downloadPollTimer.Start();
            }
            else if (_downloadPollTimer != null && _downloadPollTimer.IsEnabled)
            {
                _downloadPollTimer.Stop();
            }
        }

        private static string FormatDownloadSpeed(double bps)
        {
            if (bps < 1024) return "";
            double kb = bps / 1024.0;
            if (kb < 1024) return kb.ToString("0") + " KB/s";
            double mb = kb / 1024.0;
            return mb.ToString("0.0") + " MB/s";
        }

        private static string FormatDownloadEta(int sec)
        {
            if (sec <= 0) return "";
            if (sec < 60) return sec + "s left";
            int m = sec / 60;
            int s = sec % 60;
            if (m < 60) return m + "m " + s + "s left";
            int h = m / 60;
            return h + "h " + (m % 60) + "m left";
        }

        private static void ToggleDownloadPause(DownloadRecord rec)
        {
            if (rec == null || rec.Operation == null) return;
            try
            {
                if (rec.State == "Paused")
                {
                    rec.Operation.Resume();
                    rec.State = "Downloading...";
                    rec.LastSampleBytes = rec.ReceivedBytes;
                    rec.LastSampleTicks = DateTime.UtcNow.Ticks;
                    rec.InterruptReason = "";
                }
                else if (rec.State == "Downloading...")
                {
                    rec.Operation.Pause();
                    rec.State = "Paused";
                    rec.SpeedBps = 0;
                    rec.EtaSeconds = -1;
                    rec.InterruptReason = "Paused";
                }
            }
            catch { }
            if (DownloadsUpdated != null) DownloadsUpdated();
        }

        private static void CancelDownloadRecord(DownloadRecord rec)
        {
            if (rec == null) return;
            rec.IsCanceled = true;
            try { if (rec.Operation != null) rec.Operation.Cancel(); } catch { }
            rec.State = "Canceled";
            rec.InterruptReason = "Canceled";
            rec.SpeedBps = 0;
            rec.EtaSeconds = -1;
            rec.Operation = null;
            rec.TimestampTicks = DateTime.UtcNow.Ticks;
            SaveDownloadsHistory();
            if (DownloadsUpdated != null) DownloadsUpdated();
        }

        private void RetryDownloadRecord(DownloadRecord rec)
        {
            if (rec == null || string.IsNullOrWhiteSpace(rec.SourceUrl)) return;
            SetDrawerVisible(false);
            if (_activeTab != null)
                _activeTab.Navigate(rec.SourceUrl);
            else
                CreateAndSelectTab(rec.SourceUrl, false);
        }

        private static Border CreateMiniDownloadIconBtn(string pathData, string tip, Action onClick)
        {
            var btn = new Border
            {
                Width = 22,
                Height = 22,
                CornerRadius = new CornerRadius(6),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                ToolTip = tip,
                Child = VectorIcons.Draw(pathData, Palette.FrameMuted, 11.5, 1.55)
            };
            btn.MouseEnter += (s, e) =>
            {
                btn.Background = Palette.FrameHover;
                var vb = btn.Child as Viewbox;
                var p = vb != null ? vb.Child as System.Windows.Shapes.Path : null;
                if (p != null) p.Stroke = Palette.Ink;
            };
            btn.MouseLeave += (s, e) =>
            {
                btn.Background = Brushes.Transparent;
                var vb = btn.Child as Viewbox;
                var p = vb != null ? vb.Child as System.Windows.Shapes.Path : null;
                if (p != null) p.Stroke = Palette.FrameMuted;
            };
            btn.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                onClick();
            };
            return btn;
        }

        private static Geometry _cachedSquigglyWave;
        private const double WavePeriod = 18.0;
        private const double WaveAmp = 3.2;

        private static Geometry GetSquigglyWaveGeometry()
        {
            if (_cachedSquigglyWave != null) return _cachedSquigglyWave;
            var sg = new StreamGeometry();
            using (var ctx = sg.Open())
            {
                const int periods = 34;
                const int segsPerPeriod = 12;
                double midY = 6.0;
                ctx.BeginFigure(new Point(0, midY), false, false);
                var pts = new List<Point>(periods * segsPerPeriod);
                for (int i = 1; i <= periods * segsPerPeriod; i++)
                {
                    double x = (i / (double)segsPerPeriod) * WavePeriod;
                    double y = midY + Math.Sin((i / (double)segsPerPeriod) * Math.PI * 2.0) * WaveAmp;
                    pts.Add(new Point(x, y));
                }
                ctx.PolyLineTo(pts, true, true);
            }
            sg.Freeze();
            _cachedSquigglyWave = sg;
            return sg;
        }

        private static Brush GetUiAccentBrush()
        {
            try
            {
                var sp = (Store.Spaces != null && Store.Prefs != null)
                    ? Store.Spaces.FirstOrDefault(s => string.Equals(s.Id, Store.Prefs.ActiveSpaceId, StringComparison.OrdinalIgnoreCase))
                    : null;
                Color c1, c2;
                bool isGrad;
                if (sp != null && TryGetSpaceColorSpec(sp.ColorKey, out c1, out c2, out isGrad))
                {
                    Color la = Palette.IsDark ? LiftAccentForDark(c1) : c1;
                    Color lb = Palette.IsDark ? LiftAccentForDark(c2) : c2;
                    if (isGrad)
                    {
                        var gb = new LinearGradientBrush(la, lb, 0.0);
                        gb.Freeze();
                        return gb;
                    }
                    var sb = new SolidColorBrush(la);
                    sb.Freeze();
                    return sb;
                }

                string ht = Store.Prefs != null && !string.IsNullOrEmpty(Store.Prefs.HomeThemeId) ? Store.Prefs.HomeThemeId : "off";
                string tuning = Store.Prefs != null ? (Store.Prefs.HomeTuningJson ?? "") : "";
                if (ht == "solid")
                {
                    Color raw = ParseHexColor(ExtractJsonValue(tuning, "solid"), Palette.Ink.Color);
                    var sb = new SolidColorBrush(Palette.IsDark ? LiftAccentForDark(raw) : raw);
                    sb.Freeze();
                    return sb;
                }
                if (ht == "gradient")
                {
                    Color rawA = ParseHexColor(ExtractJsonValue(tuning, "gradientA"), Palette.Ink.Color);
                    Color rawB = ParseHexColor(ExtractJsonValue(tuning, "gradientB"), Palette.Ink.Color);
                    Color la = Palette.IsDark ? LiftAccentForDark(rawA) : rawA;
                    Color lb = Palette.IsDark ? LiftAccentForDark(rawB) : rawB;
                    var gb = new LinearGradientBrush(la, lb, 0.0);
                    gb.Freeze();
                    return gb;
                }
            }
            catch { }
            return Palette.Ink;
        }

        private static Color LiftAccentForDark(Color c)
        {
            double lum = 0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B;
            if (lum >= 135) return c;
            double mix = lum < 55 ? 0.58 : 0.36;
            byte r = (byte)Math.Min(255, Math.Round(c.R + (245 - c.R) * mix));
            byte g = (byte)Math.Min(255, Math.Round(c.G + (245 - c.G) * mix));
            byte b = (byte)Math.Min(255, Math.Round(c.B + (245 - c.B) * mix));
            return Color.FromRgb(r, g, b);
        }

        private static void ApplyThemedScrollBarStyle(FrameworkElement target)
        {
            if (target == null) return;
            try
            {
                string thumbHex = Palette.IsDark ? "#38FFFFFF" : "#3814181F";
                string thumbHoverHex = Palette.IsDark ? "#64FFFFFF" : "#6414181F";
                string thumbDragHex = Palette.IsDark ? "#88FFFFFF" : "#8814181F";
                string xaml =
                    "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                    "       xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' " +
                    "       TargetType='{x:Type ScrollBar}'>" +
                    "  <Setter Property='SnapsToDevicePixels' Value='True'/>" +
                    "  <Setter Property='OverridesDefaultStyle' Value='True'/>" +
                    "  <Setter Property='Background' Value='Transparent'/>" +
                    "  <Setter Property='Width' Value='9'/>" +
                    "  <Setter Property='MinWidth' Value='9'/>" +
                    "  <Setter Property='Template'>" +
                    "    <Setter.Value>" +
                    "      <ControlTemplate TargetType='{x:Type ScrollBar}'>" +
                    "        <Grid Background='Transparent' Width='9'>" +
                    "          <Track x:Name='PART_Track' IsDirectionReversed='True' Focusable='False'>" +
                    "            <Track.DecreaseRepeatButton>" +
                    "              <RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False' IsTabStop='False'/>" +
                    "            </Track.DecreaseRepeatButton>" +
                    "            <Track.IncreaseRepeatButton>" +
                    "              <RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False' IsTabStop='False'/>" +
                    "            </Track.IncreaseRepeatButton>" +
                    "            <Track.Thumb>" +
                    "              <Thumb Margin='2,4,2,4'>" +
                    "                <Thumb.Template>" +
                    "                  <ControlTemplate TargetType='{x:Type Thumb}'>" +
                    "                    <Border x:Name='thumbBd' CornerRadius='3' Background='" + thumbHex + "'/>" +
                    "                    <ControlTemplate.Triggers>" +
                    "                      <Trigger Property='IsMouseOver' Value='True'>" +
                    "                        <Setter TargetName='thumbBd' Property='Background' Value='" + thumbHoverHex + "'/>" +
                    "                      </Trigger>" +
                    "                      <Trigger Property='IsDragging' Value='True'>" +
                    "                        <Setter TargetName='thumbBd' Property='Background' Value='" + thumbDragHex + "'/>" +
                    "                      </Trigger>" +
                    "                    </ControlTemplate.Triggers>" +
                    "                  </ControlTemplate>" +
                    "                </Thumb.Template>" +
                    "              </Thumb>" +
                    "            </Track.Thumb>" +
                    "          </Track>" +
                    "        </Grid>" +
                    "      </ControlTemplate>" +
                    "    </Setter.Value>" +
                    "  </Setter>" +
                    "</Style>";
                var style = (Style)System.Windows.Markup.XamlReader.Parse(xaml);
                target.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)] = style;
            }
            catch { }
        }

        private static void StartWaveCruise(TranslateTransform tx, ScaleTransform sc)
        {
            if (sc != null)
            {
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                if (Store.Prefs != null && Store.Prefs.ReduceAnimations)
                    sc.ScaleY = 1.0;
                else
                    sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            }
            if (tx == null) return;
            if (Store.Prefs != null && Store.Prefs.ReduceAnimations)
            {
                tx.BeginAnimation(TranslateTransform.XProperty, null);
                tx.X = 0;
                return;
            }
            var anim = new DoubleAnimation(0, -WavePeriod, TimeSpan.FromMilliseconds(580))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            tx.BeginAnimation(TranslateTransform.XProperty, anim);
        }

        private static void StopWaveCruise(TranslateTransform tx, ScaleTransform sc)
        {
            if (tx != null) tx.BeginAnimation(TranslateTransform.XProperty, null);
            if (sc != null)
            {
                if (Store.Prefs != null && Store.Prefs.ReduceAnimations)
                {
                    sc.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    sc.ScaleY = 0.0;
                }
                else
                {
                    sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(200)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
                }
            }
        }

        private static void StartIndetWave(Border host, TranslateTransform hostTx, TranslateTransform cruiseTx, double trackW)
        {
            if (host == null || hostTx == null) return;
            host.Visibility = Visibility.Visible;
            double endX = Math.Max(80, trackW - host.Width + 4);
            if (Store.Prefs != null && Store.Prefs.ReduceAnimations)
            {
                hostTx.BeginAnimation(TranslateTransform.XProperty, null);
                hostTx.X = endX * 0.35;
                if (cruiseTx != null) cruiseTx.BeginAnimation(TranslateTransform.XProperty, null);
                return;
            }
            var glide = new DoubleAnimation(-4, endX, TimeSpan.FromMilliseconds(1050))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            };
            hostTx.BeginAnimation(TranslateTransform.XProperty, glide);
            if (cruiseTx != null)
            {
                cruiseTx.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, -WavePeriod, TimeSpan.FromMilliseconds(560)) { RepeatBehavior = RepeatBehavior.Forever });
            }
        }

        private static void StopIndetWave(Border host, TranslateTransform hostTx, TranslateTransform cruiseTx)
        {
            if (hostTx != null) hostTx.BeginAnimation(TranslateTransform.XProperty, null);
            if (cruiseTx != null) cruiseTx.BeginAnimation(TranslateTransform.XProperty, null);
            if (host != null) host.Visibility = Visibility.Collapsed;
        }

        private static void StartShimmerAnimation(Border shimmer, TranslateTransform tx, double trackW)
        {
            if (shimmer == null || tx == null) return;
            if (Store.Prefs != null && Store.Prefs.ReduceAnimations)
            {
                shimmer.Visibility = Visibility.Collapsed;
                return;
            }
            shimmer.Visibility = Visibility.Visible;
            double endX = Math.Max(140, trackW + 40);
            var anim = new DoubleAnimation(-72, endX, TimeSpan.FromMilliseconds(1250))
            {
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            tx.BeginAnimation(TranslateTransform.XProperty, anim);
        }

        private static void StopShimmerAnimation(Border shimmer, TranslateTransform tx)
        {
            if (tx != null) tx.BeginAnimation(TranslateTransform.XProperty, null);
            if (shimmer != null) shimmer.Visibility = Visibility.Collapsed;
        }

        private static void StartIndeterminateAnimation(Border shimmer, TranslateTransform tx, ScaleTransform fillScale, double trackW)
        {
            if (fillScale != null)
            {
                fillScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                fillScale.ScaleX = 0.0;
            }
            if (shimmer == null || tx == null) return;
            shimmer.Visibility = Visibility.Visible;
            double endX = Math.Max(120, trackW - 56);
            if (Store.Prefs != null && Store.Prefs.ReduceAnimations)
            {
                tx.BeginAnimation(TranslateTransform.XProperty, null);
                tx.X = endX * 0.35;
                return;
            }
            var anim = new DoubleAnimation(-10, endX, TimeSpan.FromMilliseconds(980))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            };
            tx.BeginAnimation(TranslateTransform.XProperty, anim);
        }

        private static Brush GetDownloadTypeAccent(string fileName, bool isDark)
        {
            string ext = "";
            try { ext = (Path.GetExtension(fileName ?? "") ?? "").ToLowerInvariant(); } catch { }
            Color c;
            if (ext == ".zip" || ext == ".rar" || ext == ".7z" || ext == ".tar" || ext == ".gz")
                c = isDark ? Color.FromRgb(251, 191, 36) : Color.FromRgb(180, 118, 12);
            else if (ext == ".exe" || ext == ".msi" || ext == ".appx" || ext == ".msix")
                c = isDark ? Color.FromRgb(129, 140, 248) : Color.FromRgb(79, 70, 229);
            else if (ext == ".mp4" || ext == ".mkv" || ext == ".mov" || ext == ".webm" || ext == ".mp3" || ext == ".wav" || ext == ".flac" || ext == ".m4a")
                c = isDark ? Color.FromRgb(244, 114, 182) : Color.FromRgb(190, 24, 93);
            else if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".webp" || ext == ".gif" || ext == ".svg")
                c = isDark ? Color.FromRgb(56, 189, 248) : Color.FromRgb(2, 132, 199);
            else if (ext == ".pdf" || ext == ".doc" || ext == ".docx" || ext == ".txt" || ext == ".csv" || ext == ".xlsx")
                c = isDark ? Color.FromRgb(74, 222, 128) : Color.FromRgb(22, 163, 74);
            else
                c = isDark ? Color.FromRgb(196, 196, 206) : Color.FromRgb(74, 83, 99);
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private static string GetDownloadTypeBadgeLabel(string fileName)
        {
            string ext = "";
            try { ext = (Path.GetExtension(fileName ?? "") ?? "").TrimStart('.').ToUpperInvariant(); } catch { }
            if (string.IsNullOrEmpty(ext)) return "FILE";
            if (ext.Length > 4) return ext.Substring(0, 4);
            return ext;
        }

        private void ScheduleDownloadLiveCardHide()
        {
            if (_downloadLiveHideTimer != null) _downloadLiveHideTimer.Stop();
            _downloadLiveHideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4.2) };
            _downloadLiveHideTimer.Tick += (s, e) =>
            {
                _downloadLiveHideTimer.Stop();
                if (_downloadLiveHovered) return;
                if (Downloads.Any(d => d.State == "Downloading..." || d.State == "Paused")) return;
                bool reduce = Store.Prefs != null && Store.Prefs.ReduceAnimations;
                if (reduce)
                {
                    _downloadLiveCard.Visibility = Visibility.Collapsed;
                    _downloadLiveCardShown = false;
                    StopWaveCruise(_downloadLiveWaveTx, _downloadLiveWaveScale);
                    StopIndetWave(_downloadLiveIndetHost, _downloadLiveIndetTx, _downloadLiveIndetCruiseTx);
                    _downloadLiveWaveActive = false;
                    _downloadLiveIndeterminateActive = false;
                    return;
                }
                var outDur = TimeSpan.FromMilliseconds(220);
                var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
                var fadeOut = new DoubleAnimation(0, outDur) { EasingFunction = ease };
                fadeOut.Completed += (fs, fe) =>
                {
                    if (!Downloads.Any(d => d.State == "Downloading..." || d.State == "Paused") && !_downloadLiveHovered)
                    {
                        _downloadLiveCard.Visibility = Visibility.Collapsed;
                        _downloadLiveCardShown = false;
                        StopWaveCruise(_downloadLiveWaveTx, _downloadLiveWaveScale);
                        StopIndetWave(_downloadLiveIndetHost, _downloadLiveIndetTx, _downloadLiveIndetCruiseTx);
                        _downloadLiveWaveActive = false;
                        _downloadLiveIndeterminateActive = false;
                    }
                };
                _downloadLiveCard.BeginAnimation(OpacityProperty, fadeOut);
                _downloadLiveTranslate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14, outDur) { EasingFunction = ease });
                _downloadLiveScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.97, outDur) { EasingFunction = ease });
                _downloadLiveScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.97, outDur) { EasingFunction = ease });
            };
            _downloadLiveHideTimer.Start();
        }

        private void UpdateDownloadLiveCard()
        {
            if (_downloadLiveCard == null) return;
            var activeList = Downloads.Where(d => d.State == "Downloading..." || d.State == "Paused").ToList();
            var target = activeList.FirstOrDefault(d => d.State == "Downloading...") ?? activeList.FirstOrDefault();
            if (target == null)
            {
                target = Downloads.FirstOrDefault(d =>
                    (d.State == "Completed" || d.State == "Interrupted") &&
                    (DateTime.UtcNow.Ticks - d.TimestampTicks) < TimeSpan.FromSeconds(5.0).Ticks);
            }
            if (target == null)
            {
                if (_downloadLiveCardShown)
                {
                    _downloadLiveCard.Visibility = Visibility.Collapsed;
                    _downloadLiveCardShown = false;
                }
                StopWaveCruise(_downloadLiveWaveTx, _downloadLiveWaveScale);
                StopIndetWave(_downloadLiveIndetHost, _downloadLiveIndetTx, _downloadLiveIndetCruiseTx);
                _downloadLiveWaveActive = false;
                _downloadLiveIndeterminateActive = false;
                return;
            }

            bool isNewTarget = (_downloadLiveTargetId != target.Id);
            _downloadLiveTargetId = target.Id;

            bool isDone = target.State == "Completed";
            bool isPaused = target.State == "Paused";
            bool isFailed = target.State == "Interrupted" || target.State == "Canceled";
            bool isActive = target.State == "Downloading...";
            bool isIndeterminate = isActive && target.TotalBytes <= 0;

            _downloadLiveName.Text = string.IsNullOrEmpty(target.FileName) ? "Download" : target.FileName;

            int extraCount = Math.Max(0, activeList.Count - 1);
            if (extraCount > 0)
            {
                _downloadLiveCountText.Text = "+" + extraCount;
                _downloadLiveCountBadge.Visibility = Visibility.Visible;
            }
            else
            {
                _downloadLiveCountBadge.Visibility = Visibility.Collapsed;
            }

            // Crisp vector icon state morphing
            string iconKey = isDone ? "done" : (isPaused ? "paused" : (isFailed ? "fail" : "dl"));
            if (_downloadLiveLastIconKey != iconKey)
            {
                _downloadLiveLastIconKey = iconKey;
                Brush uiAccent = GetUiAccentBrush();
                Brush iconColor = isDone ? Palette.Safe : (isFailed ? Palette.Unsafe : (isPaused ? Palette.UpdateDot : uiAccent));
                string iconPath = isDone ? VectorIcons.CheckPath : (isPaused ? VectorIcons.PausePath : (isFailed ? VectorIcons.AlertPath : VectorIcons.ArrowDownSmallPath));
                _downloadLiveIconHost.Content = VectorIcons.Draw(iconPath, iconColor, 13, 1.7);
                Brush barBrush = isDone ? Palette.Safe : (isFailed ? Palette.Unsafe : (isPaused ? Palette.UpdateDot : uiAccent));
                _downloadLiveFill.Background = barBrush;
                if (_downloadLiveWavePath != null) _downloadLiveWavePath.Stroke = barBrush;
                if (_downloadLiveIndetPath != null) _downloadLiveIndetPath.Stroke = barBrush;

                Color tint = isDone
                    ? (Palette.IsDark ? Color.FromArgb(36, 74, 222, 128) : Color.FromArgb(28, 18, 128, 61))
                    : (isFailed
                        ? (Palette.IsDark ? Color.FromArgb(38, 250, 191, 36) : Color.FromArgb(28, 181, 84, 10))
                        : (isPaused
                            ? (Palette.IsDark ? Color.FromArgb(36, 245, 185, 66) : Color.FromArgb(28, 181, 84, 10))
                            : (Palette.IsDark ? Color.FromArgb(24, 255, 255, 255) : Color.FromArgb(24, 20, 24, 31))));
                var tb = new SolidColorBrush(tint);
                tb.Freeze();
                _downloadLiveIconBadge.Background = tb;

                // Update inline buttons
                if (_downloadLivePauseBtn != null)
                {
                    _downloadLivePauseBtn.Visibility = (isActive || isPaused) && target.Operation != null ? Visibility.Visible : Visibility.Collapsed;
                    _downloadLivePauseBtn.ToolTip = isPaused ? "Resume download" : "Pause download";
                    _downloadLivePauseBtn.Child = VectorIcons.Draw(isPaused ? VectorIcons.PlayPath : VectorIcons.PausePath, Palette.FrameMuted, 10.5, 1.6);
                }
                if (_downloadLiveActionBtn != null)
                {
                    _downloadLiveActionBtn.Visibility = isFailed ? Visibility.Collapsed : Visibility.Visible;
                    _downloadLiveActionBtn.ToolTip = isDone ? "Show in folder" : "Cancel download";
                    _downloadLiveActionBtn.Child = VectorIcons.Draw(isDone ? VectorIcons.FolderPath : VectorIcons.CloseSmallPath, Palette.FrameMuted, 11, 1.55);
                }
            }

            // Live honest progress (zero artificial 6% clamp!)
            double frac = 0.0;
            if (isDone) frac = 1.0;
            else if (target.TotalBytes > 0) frac = Math.Max(0.0, Math.Min(1.0, (double)target.ReceivedBytes / target.TotalBytes));

            int pct = (int)Math.Round(frac * 100.0);
            string speedStr = isActive ? FormatDownloadSpeed(target.SpeedBps) : "";
            string etaStr = isActive ? FormatDownloadEta(target.EtaSeconds) : "";

            if (isDone)
            {
                _downloadLiveMeta.Text = target.TotalBytes > 0 ? "Saved · " + FormatDownloadBytes(target.TotalBytes) : "Saved";
                _downloadLiveSpeed.Text = "100%";
            }
            else if (isPaused)
            {
                _downloadLiveMeta.Text = target.TotalBytes > 0
                    ? "Paused · " + FormatDownloadBytes(target.ReceivedBytes) + " of " + FormatDownloadBytes(target.TotalBytes)
                    : "Paused · " + FormatDownloadBytes(target.ReceivedBytes);
                _downloadLiveSpeed.Text = target.TotalBytes > 0 ? pct + "%" : "";
            }
            else if (isFailed)
            {
                _downloadLiveMeta.Text = string.IsNullOrEmpty(target.InterruptReason) ? "Download interrupted" : target.InterruptReason;
                _downloadLiveSpeed.Text = "";
            }
            else if (isIndeterminate)
            {
                _downloadLiveMeta.Text = FormatDownloadBytes(target.ReceivedBytes) + (string.IsNullOrEmpty(speedStr) ? "" : " · " + speedStr);
                _downloadLiveSpeed.Text = "";
            }
            else
            {
                string rightBits = pct + "%";
                string leftBits = FormatDownloadBytes(target.ReceivedBytes) + " / " + FormatDownloadBytes(target.TotalBytes);
                if (!string.IsNullOrEmpty(etaStr)) leftBits += " · " + etaStr;
                _downloadLiveMeta.Text = leftBits;
                _downloadLiveSpeed.Text = string.IsNullOrEmpty(speedStr) ? rightBits : (speedStr + " · " + rightBits);
            }

            // Entrance animation
            bool reduce = Store.Prefs != null && Store.Prefs.ReduceAnimations;
            if (!_downloadLiveCardShown || _downloadLiveCard.Visibility != Visibility.Visible)
            {
                _downloadLiveCardShown = true;
                _downloadLiveCard.Visibility = Visibility.Visible;
                _downloadLiveVisualFrac = 0.0;
                _downloadLiveClipHost.BeginAnimation(FrameworkElement.WidthProperty, null);
                _downloadLiveClipHost.Width = 0;
                if (reduce)
                {
                    _downloadLiveCard.BeginAnimation(OpacityProperty, null);
                    _downloadLiveTranslate.BeginAnimation(TranslateTransform.YProperty, null);
                    _downloadLiveScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    _downloadLiveScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    _downloadLiveCard.Opacity = 1;
                    _downloadLiveTranslate.Y = 0;
                    _downloadLiveScale.ScaleX = 1;
                    _downloadLiveScale.ScaleY = 1;
                }
                else
                {
                    var dur = TimeSpan.FromMilliseconds(260);
                    var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                    _downloadLiveCard.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, dur) { EasingFunction = ease });
                    _downloadLiveTranslate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(18, 0, dur) { EasingFunction = ease });
                    _downloadLiveScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.96, 1.0, dur) { EasingFunction = ease });
                    _downloadLiveScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.96, 1.0, dur) { EasingFunction = ease });
                }
            }

            double trackW = _downloadLiveTrack.ActualWidth > 24 ? _downloadLiveTrack.ActualWidth : 196.0;
            if (isIndeterminate)
            {
                _downloadLiveClipHost.Visibility = Visibility.Collapsed;
                if (!_downloadLiveIndeterminateActive || isNewTarget)
                {
                    _downloadLiveIndeterminateActive = true;
                    _downloadLiveWaveActive = false;
                    StopWaveCruise(_downloadLiveWaveTx, _downloadLiveWaveScale);
                    StartIndetWave(_downloadLiveIndetHost, _downloadLiveIndetTx, _downloadLiveIndetCruiseTx, trackW);
                }
            }
            else
            {
                _downloadLiveClipHost.Visibility = Visibility.Visible;
                if (_downloadLiveIndeterminateActive)
                {
                    _downloadLiveIndeterminateActive = false;
                    StopIndetWave(_downloadLiveIndetHost, _downloadLiveIndetTx, _downloadLiveIndetCruiseTx);
                }
                if (isNewTarget)
                {
                    _downloadLiveVisualFrac = 0.0;
                    _downloadLiveClipHost.BeginAnimation(FrameworkElement.WidthProperty, null);
                    _downloadLiveClipHost.Width = 0;
                }
                double targetW = Math.Max(isActive && frac > 0 ? 6 : 0, trackW * frac);
                if (Math.Abs(frac - _downloadLiveVisualFrac) > 0.001 || isDone || isNewTarget)
                {
                    _downloadLiveVisualFrac = frac;
                    if (reduce)
                    {
                        _downloadLiveClipHost.BeginAnimation(FrameworkElement.WidthProperty, null);
                        _downloadLiveClipHost.Width = targetW;
                    }
                    else
                    {
                        var barAnim = new DoubleAnimation(targetW, TimeSpan.FromMilliseconds(isDone ? 220 : 190))
                        {
                            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                        };
                        _downloadLiveClipHost.BeginAnimation(FrameworkElement.WidthProperty, barAnim);
                    }
                }
                if (isActive)
                {
                    _downloadLiveWavePath.Visibility = Visibility.Visible;
                    _downloadLiveFill.Visibility = Visibility.Collapsed;
                    if (!_downloadLiveWaveActive)
                    {
                        _downloadLiveWaveActive = true;
                        StartWaveCruise(_downloadLiveWaveTx, _downloadLiveWaveScale);
                    }
                }
                else
                {
                    _downloadLiveFill.Visibility = Visibility.Visible;
                    if (_downloadLiveWaveActive)
                    {
                        _downloadLiveWaveActive = false;
                        StopWaveCruise(_downloadLiveWaveTx, _downloadLiveWaveScale);
                    }
                    _downloadLiveWavePath.Visibility = Visibility.Collapsed;
                }
            }

            if (_downloadLiveHideTimer != null) _downloadLiveHideTimer.Stop();
            if ((isDone || isFailed) && !_downloadLiveHovered)
            {
                ScheduleDownloadLiveCardHide();
            }
        }

        private void ApplyLayoutPreferences(bool reloadSettingsTabs = true)
        {
            Palette.ResolveTheme();
            SetWindowBorderColor();
            RefreshChromeIconBrushes();
            Background = Palette.Frame;
            _sidebarBorder.Background = Palette.Frame;
            if (_glidingTabPill != null)
            {
                _glidingTabPill.Background = Palette.FrameWash;
                _glidingTabPill.Height = Store.Prefs.RoomierTabs ? 36 : 28;
            }
            _topTabBarBorder.Background = Palette.Frame;
            ApplyChromeThemeBrush();
            _pageCardBorder.Background = Brushes.Transparent;
            _pageCardBorder.BorderBrush = Palette.CardEdge;
            if (_stageGrid != null) _stageGrid.Background = Brushes.Transparent;
            if (_leftPaneHost != null) _leftPaneHost.Background = Brushes.Transparent;
            if (_rightPaneHost != null) _rightPaneHost.Background = Brushes.Transparent;
            _omniboxCard.Background = Palette.CardSurface;
            _omniboxCard.BorderBrush = Palette.Hairline;
            _omniboxInput.Foreground = Palette.Ink;
            _omniboxInput.CaretBrush = Palette.Ink;
            _omniboxOffersBorder.Background = Palette.CardSurface;
            _omniboxOffersBorder.BorderBrush = Palette.CardEdge;
            _drawerCard.Background = Palette.CardSurface;
            _drawerCard.BorderBrush = Palette.Hairline;
            _drawerTitle.Foreground = Palette.Ink;
            _spaceTitleText.Foreground = Palette.Ink;

            bool isTop = string.Equals(Store.Prefs.TabLayout, "Top", StringComparison.OrdinalIgnoreCase);
            bool isRight = string.Equals(Store.Prefs.TabLayout, "Right", StringComparison.OrdinalIgnoreCase);
            bool isIconsOnly = string.Equals(Store.Prefs.TabLayout, "IconsOnly", StringComparison.OrdinalIgnoreCase);

            _topTabBarBorder.Visibility = _isFullScreen ? Visibility.Collapsed : Visibility.Visible;
            if (_rootGrid != null && _rootGrid.RowDefinitions.Count > 0)
                _rootGrid.RowDefinitions[0].Height = new GridLength(GetTopBarHeight());
            if (_sidebarFoldBtn != null) _sidebarFoldBtn.Visibility = Store.Prefs.ShowSidebarBtn ? Visibility.Visible : Visibility.Collapsed;
            if (_backBtn != null) _backBtn.Visibility = Store.Prefs.ShowBackBtn ? Visibility.Visible : Visibility.Collapsed;
            if (_forwardBtn != null) _forwardBtn.Visibility = Store.Prefs.ShowForwardBtn ? Visibility.Visible : Visibility.Collapsed;
            if (_reloadBtn != null) _reloadBtn.Visibility = Store.Prefs.ShowReloadBtn ? Visibility.Visible : Visibility.Collapsed;
            if (_homeBtn != null) _homeBtn.Visibility = Store.Prefs.ShowHomeBtn ? Visibility.Visible : Visibility.Collapsed;
            if (_settingsFooterBtn != null) _settingsFooterBtn.Child = VectorIcons.Draw(VectorIcons.SlidersPath, Palette.FrameMuted, 11.5, 1.45);
            ApplyCaptionButtonStyle();
            UpdateFooterButtons();
            UpdateHelmButtons();
            UpdateBookmarkDoorIcon();

            if (_alwaysAddressBar != null)
            {
                _alwaysAddressBar.Visibility = (Store.Prefs.AlwaysShowAddressBar && !isIconsOnly && !isTop) ? Visibility.Visible : Visibility.Collapsed;
                _alwaysAddressBar.Height = Store.Prefs.RoomierTabs ? 36 : 32;
                _alwaysAddressBar.Background = Palette.SearchPillBg;
                _alwaysAddressBar.BorderBrush = Palette.SearchPillBorder;
                _alwaysAddressInput.Background = Brushes.Transparent;
                _alwaysAddressInput.Foreground = _alwaysAddressInput.IsKeyboardFocused ? Palette.Ink : Palette.FrameMuted;
                _alwaysAddressInput.CaretBrush = Palette.Ink;
                if (_alwaysAddressSiteBtn != null)
                    _alwaysAddressSiteBtn.Child = VectorIcons.Draw(VectorIcons.SlidersPath, Palette.FrameMuted, 11.5, 1.45);
                UpdateAlwaysAddressLine();
            }
            if (_updateBanner != null)
            {
                _updateBanner.Background = Palette.FolderCardBg;
                _updateBanner.BorderBrush = Palette.FolderCardBorder;
                if (_updateBannerText != null) _updateBannerText.Foreground = Palette.Ink;
                if (_updateRestartBtn != null)
                {
                    _updateRestartBtn.Background = Palette.Ink;
                    var tb = _updateRestartBtn.Child as TextBlock;
                    if (tb != null) tb.Foreground = Palette.Ground;
                }
            }
            if (_bookmarksBar != null)
            {
                _bookmarksBar.Visibility = Store.Prefs.ShowBookmarksBar ? Visibility.Visible : Visibility.Collapsed;
                _bookmarksBar.Background = Palette.Ground;
                _bookmarksBar.BorderBrush = Palette.Hairline;
                RefreshBookmarksBar();
            }
            if (isTop)
            {
                _sidebarBorder.Visibility = Visibility.Collapsed;
                _sidebarHoverHotzone.Visibility = Visibility.Collapsed;
                _topTabsStack.Visibility = Visibility.Visible;
            }
            else
            {
                _topTabsStack.Visibility = Visibility.Collapsed;
                Grid.SetColumn(_sidebarBorder, isRight ? 2 : 0);
                if (_sidebarResizeGrip != null)
                    _sidebarResizeGrip.HorizontalAlignment = isRight ? HorizontalAlignment.Left : HorizontalAlignment.Right;
                _sidebarHoverHotzone.HorizontalAlignment = isRight ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                double w = Store.Prefs.SidebarWidth >= 176 && Store.Prefs.SidebarWidth <= 440 ? Store.Prefs.SidebarWidth : 232;
                _sidebarBorder.Width = isIconsOnly ? 52 : w;
                _sidebarBorder.Visibility = Store.Prefs.SidebarCollapsed ? Visibility.Collapsed : Visibility.Visible;
                _sidebarHoverHotzone.Visibility = Store.Prefs.SidebarCollapsed ? Visibility.Visible : Visibility.Collapsed;
            }

            bool showCard = Store.Prefs.PageAsCard && !isTop && (!_isFullScreen || Store.Prefs.KeepCardInFullScreen) && (!Store.Prefs.SidebarCollapsed || !Store.Prefs.SquareWhenFolded);
            if (showCard)
            {
                _pageCardBorder.CornerRadius = new CornerRadius(10);
                if (Store.Prefs.SidebarCollapsed)
                    _pageCardBorder.Margin = new Thickness(10, 0, 10, 10);
                else if (isRight)
                    _pageCardBorder.Margin = new Thickness(10, 0, 0, 10);
                else
                    _pageCardBorder.Margin = new Thickness(0, 0, 10, 10);
                _pageCardBorder.BorderThickness = new Thickness(1);
            }
            else
            {
                _pageCardBorder.CornerRadius = new CornerRadius(0);
                _pageCardBorder.Margin = new Thickness(0);
                _pageCardBorder.BorderThickness = new Thickness(0);
            }
            ApplyRoundedCornersToHost(_leftPaneHost);
            ApplyRoundedCornersToHost(_rightPaneHost);

            foreach (var t in _allTabs)
            {
                if (t.IsWebViewInitialized && t.WebView != null && t.WebView.CoreWebView2 != null)
                {
                    t.WebView.DefaultBackgroundColor = Palette.IsDark
                        ? System.Drawing.Color.FromArgb(255, 28, 28, 28)
                        : System.Drawing.Color.FromArgb(255, 255, 255, 255);
                    t.WebView.CoreWebView2.Profile.PreferredColorScheme = Palette.IsDark
                        ? CoreWebView2PreferredColorScheme.Dark
                        : CoreWebView2PreferredColorScheme.Light;
                    if (t.Url == "about:blank") t.RenderBlankWall();
                    else if (reloadSettingsTabs && t.Url != null && t.Url.StartsWith("find://settings", StringComparison.OrdinalIgnoreCase)) t.RenderSettingsTab();
                    else if (reloadSettingsTabs && t.Url != null && t.Url.StartsWith("find://history", StringComparison.OrdinalIgnoreCase)) t.RenderHistoryTab();
                    else if (t.Url != null && !t.Url.StartsWith("find://", StringComparison.OrdinalIgnoreCase)) { var _ = t.ApplySiteStyleSheetsAsync(); }
                }
            }

            RefreshNativeBlankStageVisuals(false);
            UpdateMediaPlayerCard();
            RefreshTabRows();
        }

        private static readonly Dictionary<string, BitmapImage> _faviconCache = new Dictionary<string, BitmapImage>(StringComparer.OrdinalIgnoreCase);

        private UIElement CreateFaviconOrGlyph(BrowserTab tab, double size, bool boxedLetter = false, Brush letterBrush = null)
        {
            if (tab.IsPrivate)
            {
                return VectorIcons.Draw(VectorIcons.EyeOffPath, Palette.FrameMuted, size * 0.86, 1.45);
            }
            bool preferLetters = string.Equals(Store.Prefs.TabsShowMode, "Letters", StringComparison.OrdinalIgnoreCase);
            if (!preferLetters)
            {
                var brandIcon = VectorIcons.TryDrawBrandIcon(tab.Url, size);
                if (brandIcon != null) return brandIcon;

                string icoUrl = tab.FaviconUrl;
                string host = Address.DisplayHost(tab.Url);
                string fallbackIco = (!string.IsNullOrEmpty(host) && tab.Url != null && tab.Url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                    ? ("https://www.google.com/s2/favicons?sz=64&domain=" + Uri.EscapeDataString(host))
                    : "";
                // For pinned tabs (or SVG/WebP/Cloudflare-protected favicons), always prefer Google's crisp 64px PNG favicon service
                if ((tab.Pinned || string.IsNullOrEmpty(icoUrl) || icoUrl.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) || icoUrl.EndsWith(".webp", StringComparison.OrdinalIgnoreCase) || icoUrl.IndexOf("aternos.org", StringComparison.OrdinalIgnoreCase) >= 0) && !string.IsNullOrEmpty(fallbackIco))
                {
                    icoUrl = fallbackIco;
                }
                if (!string.IsNullOrEmpty(icoUrl) && icoUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        BitmapImage bmp;
                        if (!_faviconCache.TryGetValue(icoUrl, out bmp))
                        {
                            if (_faviconCache.Count > 200) _faviconCache.Clear();
                            bmp = new BitmapImage();
                            bmp.BeginInit();
                            bmp.UriSource = new Uri(icoUrl);
                            bmp.DecodePixelWidth = 32;
                            bmp.CacheOption = BitmapCacheOption.OnLoad;
                            bmp.EndInit();
                            _faviconCache[icoUrl] = bmp;
                        }
                        var img = new Image
                        {
                            Source = bmp,
                            Width = size,
                            Height = size,
                            VerticalAlignment = VerticalAlignment.Center,
                            HorizontalAlignment = HorizontalAlignment.Center
                        };
                        string ddgFb = !string.IsNullOrEmpty(host) ? ("https://icons.duckduckgo.com/ip3/" + Uri.EscapeDataString(host) + ".ico") : "";
                        bmp.DownloadFailed += (ds, de) =>
                        {
                            try
                            {
                                string next = (!string.IsNullOrEmpty(fallbackIco) && !string.Equals(icoUrl, fallbackIco, StringComparison.OrdinalIgnoreCase)) ? fallbackIco : ddgFb;
                                if (!string.IsNullOrEmpty(next)) img.Source = new BitmapImage(new Uri(next));
                            }
                            catch { }
                        };
                        return img;
                    }
                    catch { }
                }
            }
            if (boxedLetter)
            {
                return new Border
                {
                    Width = size,
                    Height = size,
                    CornerRadius = new CornerRadius(3.3),
                    Background = Palette.InkMarkBg,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = tab.PinGlyph,
                        FontSize = size * 0.56,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = Palette.FrameMuted,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
            }
            return new TextBlock
            {
                Text = tab.PinGlyph,
                FontSize = size * 0.82,
                FontWeight = FontWeights.SemiBold,
                Foreground = letterBrush ?? Palette.FrameMuted,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        private static string ExtractUnreadBadge(string title)
        {
            if (string.IsNullOrEmpty(title)) return null;
            var m = Regex.Match(title, "^\\(([1-9][0-9]*)\\)\\s");
            if (!m.Success) return null;
            int n;
            if (int.TryParse(m.Groups[1].Value, out n) && n > 0)
                return n > 99 ? "99+" : n.ToString();
            return null;
        }

        private double GetDynamicPinCellWidth(int pinCount)
        {
            if (string.Equals(Store.Prefs.TabLayout, "IconsOnly", StringComparison.OrdinalIgnoreCase))
                return 32;
            double sbW = _sidebarBorder != null && _sidebarBorder.Width > 100 ? _sidebarBorder.Width : 232;
            double inner = Math.Max(140, sbW - 20); // 10px left + 10px right padding
            int cols = pinCount >= 4 ? 4 : 3;
            double gap = 4;
            // Every pin square has Margin(0,0,4,4), so all `cols` items contribute `gap * cols` horizontal margin
            return Math.Max(32, Math.Floor((inner - gap * cols - 2) / cols));
        }

        private UIElement CreateMiniDomainBadge(string url, double size)
        {
            UIElement brand = VectorIcons.TryDrawBrandIcon(url, size);
            if (brand != null) return brand;
            string host = Address.DisplayHost(url ?? "");
            string letter = string.IsNullOrEmpty(host) ? "•" : host.Substring(0, 1).ToUpperInvariant();
            Color[] colors = new[]
            {
                Color.FromRgb(110, 86, 207), Color.FromRgb(234, 118, 43),
                Color.FromRgb(59, 130, 246), Color.FromRgb(42, 143, 130),
                Color.FromRgb(214, 69, 107), Color.FromRgb(99, 102, 241)
            };
            int h = 0;
            foreach (char ch in host) h = (h * 31 + ch) & 0x7FFFFFFF;
            Color bg = colors[h % colors.Length];
            return new Border
            {
                Width = size,
                Height = size,
                CornerRadius = new CornerRadius(3.5),
                Background = new SolidColorBrush(bg),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = letter,
                    FontSize = Math.Max(7.5, size - 5.5),
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
        }

        private void RefreshTabRows()
        {
            _pinsPanel.Children.Clear();
            _tabsStack.Children.Clear();
            _topTabsStack.Children.Clear();

            var spaceTabs = GetTabsForActiveSpace();
            var pinned = spaceTabs.Where(t => t.Pinned).ToList();
            var unpinned = spaceTabs.Where(t => !t.Pinned).ToList();
            bool isIconsOnly = string.Equals(Store.Prefs.TabLayout, "IconsOnly", StringComparison.OrdinalIgnoreCase);

            // 1. Pinned squares in sidebar (ALWAYS visible at top so pins & drop-ghost are never hidden!)
            if (_pinsDivider != null)
            {
                _pinsDivider.Visibility = (pinned.Count > 0 && Store.Prefs.PinnedRows && !isIconsOnly) ? Visibility.Visible : Visibility.Collapsed;
            }

            _pinsPanel.Visibility = Visibility.Visible;
            double cellW = GetDynamicPinCellWidth(pinned.Count);
            foreach (var pin in pinned)
            {
                bool isLive = pin == _activeTab || (_isSplitView && (pin == _splitLeftTab || pin == _splitRightTab));
                bool isClosedPin = pin.IsSleeping && !isLive;
                Brush pinBg = isLive ? Palette.FramePinLive : (isClosedPin ? Palette.FrameTile : Palette.PinTileBg);
                Brush pinBorder = isLive ? Palette.FolderCardBorder : Palette.PinTileBorder;
                Brush pinFg = isLive ? Palette.Ink : (isClosedPin ? Palette.FrameFaint : Palette.FrameMuted);
                var sq = new Border
                {
                    Tag = pin,
                    Width = cellW,
                    Height = isIconsOnly ? 32 : 36,
                    Margin = new Thickness(0, 0, 4, 4),
                    CornerRadius = new CornerRadius(10),
                    Background = pinBg,
                    BorderBrush = pinBorder,
                    BorderThickness = new Thickness(1),
                    Cursor = Cursors.Hand,
                    ToolTip = pin.DisplayTitle + "\n" + pin.Url
                };
                var pinGrid = new Grid();
                pinGrid.Children.Add(CreateFaviconOrGlyph(pin, 16, false, pinFg));
                if (Store.Prefs.ShowCountsOnPins)
                {
                    string badge = ExtractUnreadBadge(pin.Title);
                    if (!string.IsNullOrEmpty(badge))
                    {
                        pinGrid.Children.Add(new Border
                        {
                            Background = Palette.UnreadRed,
                            CornerRadius = new CornerRadius(7),
                            Padding = new Thickness(4, 1, 4, 1),
                            HorizontalAlignment = HorizontalAlignment.Right,
                            VerticalAlignment = VerticalAlignment.Top,
                            Margin = new Thickness(0, 2, 2, 0),
                            Child = new TextBlock { Text = badge, FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Brushes.White }
                        });
                    }
                }
                sq.Child = pinGrid;

                var captured = pin;
                sq.MouseEnter += (s, e) => { if (captured != _activeTab) sq.Background = Palette.FrameHover; };
                sq.MouseLeave += (s, e) => { if (captured != _activeTab) sq.Background = pinBg; };
                sq.MouseLeftButtonDown += (s, e) =>
                {
                    if (e.ClickCount == 2 && !string.IsNullOrEmpty(captured.HomeUrl))
                    {
                        captured.Navigate(captured.HomeUrl);
                        e.Handled = true;
                        return;
                    }
                    if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && Store.Prefs.CtrlClickPinOpensNewTab)
                    {
                        CreateAndSelectTab(string.IsNullOrEmpty(captured.HomeUrl) ? captured.Url : captured.HomeUrl, false);
                        e.Handled = true;
                        return;
                    }
                    BeginPotentialCarry(captured, sq, e);
                };
                sq.MouseDown += (s, e) =>
                {
                    if (e.ChangedButton == MouseButton.Middle)
                    {
                        e.Handled = true;
                        CloseTab(captured, true);
                    }
                };
                sq.MouseRightButtonUp += (s, e) => { e.Handled = true; ShowTabContextMenu(captured); };
                if (_justPinnedTabId == pin.Id)
                {
                    _justPinnedTabId = null;
                    if (!Store.Prefs.ReduceAnimations)
                    {
                        var st = new ScaleTransform(0.8, 0.8);
                        sq.RenderTransformOrigin = new Point(0.5, 0.5);
                        sq.RenderTransform = st;
                        var anim = new DoubleAnimation(0.8, 1.0, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                        st.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
                        st.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
                    }
                }
                _pinsPanel.Children.Add(sq);
            }

            int tabNumCounter = 1;

            // 2. Collapsible Tab Groups / Folder Cards in current Space (matches reference translucent rounded cards)
            var spaceGroups = Store.TabGroups.Where(g => string.Equals(g.SpaceId, Store.Prefs.ActiveSpaceId, StringComparison.OrdinalIgnoreCase)).ToList();
            foreach (var grp in spaceGroups)
            {
                var grpTabs = unpinned.Where(t => t.GroupId == grp.Id).ToList();
                if (!isIconsOnly)
                {
                    var grpCard = new Border
                    {
                        CornerRadius = new CornerRadius(12),
                        Background = Palette.FolderCardBg,
                        BorderBrush = Palette.FolderCardBorder,
                        BorderThickness = new Thickness(1),
                        Margin = new Thickness(0, 5, 0, 4),
                        Padding = new Thickness(4, 4, 4, (!grp.Collapsed && grpTabs.Count > 0) ? 4 : 4)
                    };
                    var grpStack = new StackPanel { Orientation = Orientation.Vertical };

                    var hdr = new Border
                    {
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(6, 4, 6, 4),
                        Background = Brushes.Transparent,
                        Cursor = Cursors.Hand
                    };
                    hdr.MouseEnter += (hs, he) => hdr.Background = Palette.FrameHover;
                    hdr.MouseLeave += (hs, he) => hdr.Background = Brushes.Transparent;

                    var hdrDock = new DockPanel();
                    var folderIcon = VectorIcons.Draw(VectorIcons.FolderPath, Palette.FrameMuted, 13, 1.45);
                    var folderWrap = new Border { Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center, Child = folderIcon };
                    DockPanel.SetDock(folderWrap, Dock.Left);
                    hdrDock.Children.Add(folderWrap);

                    if (grp.Collapsed && grpTabs.Count > 0)
                    {
                        var miniStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                        foreach (var gtSample in grpTabs.Take(3))
                        {
                            var b = CreateMiniDomainBadge(gtSample.Url, 13);
                            var bw = new Border { Margin = new Thickness(2, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Child = b };
                            miniStack.Children.Add(bw);
                        }
                        miniStack.Children.Add(new TextBlock
                        {
                            Text = grpTabs.Count.ToString(),
                            FontSize = 11.5,
                            FontWeight = FontWeights.Medium,
                            Foreground = Palette.FrameMuted,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(5, 0, 1, 0)
                        });
                        DockPanel.SetDock(miniStack, Dock.Right);
                        hdrDock.Children.Add(miniStack);
                    }

                    var titleWrap = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                    titleWrap.Children.Add(new TextBlock
                    {
                        Text = grp.Name,
                        FontSize = 12.5,
                        FontWeight = FontWeights.Medium,
                        Foreground = Palette.Ink,
                        VerticalAlignment = VerticalAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });
                    var grpChev = VectorIcons.Draw(grp.Collapsed ? VectorIcons.ChevronDownPath : VectorIcons.ChevronUpPath, Palette.FrameMuted, 9.5, 1.65);
                    titleWrap.Children.Add(new Border { Margin = new Thickness(6, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center, Opacity = 0.75, Child = grpChev });
                    hdrDock.Children.Add(titleWrap);
                    hdr.Child = hdrDock;

                    var capGrp = grp;
                    hdr.MouseLeftButtonDown += (s, e) =>
                    {
                        capGrp.Collapsed = !capGrp.Collapsed;
                        Store.SaveGroups();
                        RefreshTabRows();
                    };
                    hdr.MouseRightButtonUp += (s, e) =>
                    {
                        e.Handled = true;
                        StackPanel menuStack;
                        var m = CreateThemedPopupMenu(null, System.Windows.Controls.Primitives.PlacementMode.MousePoint, out menuStack);
                        AddPopupMenuItem(m, menuStack, "New Tab in " + capGrp.Name, "", () => CreateAndSelectTab("about:blank", true, false, capGrp.Id));
                        AddPopupMenuItem(m, menuStack, "Rename Group…", "", () =>
                        {
                            string n = PromptForText("Rename Group", "Group name:", capGrp.Name);
                            if (!string.IsNullOrWhiteSpace(n)) { capGrp.Name = n.Trim(); Store.SaveGroups(); RefreshTabRows(); }
                        });
                        AddPopupSeparator(menuStack);
                        AddPopupMenuItem(m, menuStack, "Ungroup & Remove Folder", "", () =>
                        {
                            foreach (var gt in _allTabs.Where(x => x.GroupId == capGrp.Id)) gt.GroupId = "";
                            Store.TabGroups.Remove(capGrp);
                            Store.SaveGroups();
                            SaveCurrentSession();
                            RefreshTabRows();
                        });
                        m.IsOpen = true;
                    };
                    grpStack.Children.Add(hdr);

                    if (!grp.Collapsed)
                    {
                        foreach (var gt in grpTabs)
                        {
                            grpStack.Children.Add(CreateVerticalTabRow(gt, true, tabNumCounter++));
                        }
                    }

                    grpCard.Child = grpStack;
                    _tabsStack.Children.Add(grpCard);
                }
                else if (!grp.Collapsed)
                {
                    foreach (var gt in grpTabs)
                    {
                        _tabsStack.Children.Add(CreateVerticalTabRow(gt, false, tabNumCounter++));
                    }
                }
            }

            // 3. Ungrouped vertical rows in sidebar
            foreach (var tab in unpinned.Where(t => string.IsNullOrEmpty(t.GroupId) || !spaceGroups.Any(g => g.Id == t.GroupId)))
            {
                _tabsStack.Children.Add(CreateVerticalTabRow(tab, false, tabNumCounter++));
            }

            // 3b. "+ New tab" quiet row directly underneath the last tab in the column
            _tabsStack.Children.Add(CreateInlineNewTabRow(isIconsOnly));

            // 4. Horizontal pills in top bar (when in Top mode)
            foreach (var tab in spaceTabs)
            {
                _topTabsStack.Children.Add(CreateHorizontalTabPill(tab));
            }

            RefreshSpaceHeader();
            AnimateGlidingTabPill();
        }

        private UIElement CreateInlineNewTabRow(bool isIconsOnly = false)
        {
            var row = new Border
            {
                Height = Store.Prefs.RoomierTabs ? 36 : 28,
                CornerRadius = new CornerRadius(9),
                Margin = new Thickness(0, 1, 0, 1),
                Padding = isIconsOnly ? new Thickness(0) : new Thickness(10, 0, 10, 0),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                ToolTip = "New Tab   Ctrl+T"
            };
            if (isIconsOnly)
            {
                row.Child = VectorIcons.Draw(VectorIcons.PlusPath, Palette.FrameMuted, 12, 1.5);
            }
            else
            {
                var stack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                var plusBox = new Border
                {
                    Width = 15,
                    Height = 15,
                    Margin = new Thickness(0, 0, 8, 0),
                    Child = VectorIcons.Draw(VectorIcons.PlusPath, Palette.FrameMuted, 11, 1.5)
                };
                var lbl = new TextBlock
                {
                    Text = "New tab",
                    FontSize = Store.Prefs.RoomierTabs ? 13.5 : 12.5,
                    Foreground = Palette.FrameMuted,
                    Opacity = 0.72,
                    VerticalAlignment = VerticalAlignment.Center
                };
                stack.Children.Add(plusBox);
                stack.Children.Add(lbl);
                row.Child = stack;

                row.MouseEnter += (s, e) =>
                {
                    row.Background = Palette.FrameHover;
                    lbl.Foreground = Palette.InkHoverText;
                    lbl.Opacity = 0.9;
                };
                row.MouseLeave += (s, e) =>
                {
                    row.Background = Brushes.Transparent;
                    lbl.Foreground = Palette.FrameMuted;
                    lbl.Opacity = 0.72;
                };
            }
            row.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (Store.Prefs.NewTabInFloatingField) ShowOmnibox(false, true);
                else CreateAndSelectTab("about:blank", false);
            };
            return row;
        }

        private void AddIconPopupMenuItem(System.Windows.Controls.Primitives.Popup popup, StackPanel stack, bool isChecked, string iconPath, string title, string shortcut, Action action, bool enabled = true)
        {
            var row = new Border
            {
                Height = 26,
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(7, 0, 9, 0),
                Margin = new Thickness(0, 1, 0, 1),
                Background = Brushes.Transparent,
                Cursor = enabled ? Cursors.Hand : Cursors.Arrow,
                Opacity = enabled ? 1.0 : 0.42
            };
            var dock = new DockPanel();
            if (!string.IsNullOrEmpty(shortcut))
            {
                var sc = new TextBlock
                {
                    Text = shortcut,
                    FontSize = 11.5,
                    Foreground = Palette.MenuSecondary,
                    Margin = new Thickness(16, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(sc, Dock.Right);
                dock.Children.Add(sc);
            }
            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var chkBox = new Grid { Width = 14, Height = 14, Margin = new Thickness(0, 0, 4, 0) };
            if (isChecked) chkBox.Children.Add(VectorIcons.Draw(VectorIcons.CheckPath, Palette.Ink, 11, 1.6));
            left.Children.Add(chkBox);
            if (!string.IsNullOrEmpty(iconPath))
            {
                var icoBox = new Grid { Width = 15, Height = 15, Margin = new Thickness(0, 0, 7, 0) };
                icoBox.Children.Add(VectorIcons.Draw(iconPath, Palette.FrameMuted, 13, 1.45));
                left.Children.Add(icoBox);
            }
            left.Children.Add(new TextBlock { Text = title, FontSize = 13, Foreground = Palette.Ink, VerticalAlignment = VerticalAlignment.Center });
            dock.Children.Add(left);
            row.Child = dock;
            if (enabled)
            {
                row.MouseEnter += (s, e) => row.Background = Palette.MenuHot;
                row.MouseLeave += (s, e) => row.Background = Brushes.Transparent;
                row.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    popup.IsOpen = false;
                    action();
                };
            }
            stack.Children.Add(row);
        }

        private void ShowSpacesMenu(FrameworkElement anchor)
        {
            StackPanel stack;
            var popup = CreateThemedPopupMenu(anchor, System.Windows.Controls.Primitives.PlacementMode.Top, out stack);
            for (int i = 0; i < Store.Spaces.Count; i++)
            {
                var sp = Store.Spaces[i];
                int idx = i;
                bool isCur = string.Equals(sp.Id, Store.Prefs.ActiveSpaceId, StringComparison.OrdinalIgnoreCase);
                AddIconPopupMenuItem(popup, stack, isCur, VectorIcons.GetSpaceIconPath(sp.IconName), sp.Name, i < 9 ? "Alt+" + (i + 1) : "", () => CycleSpace(idx));
            }
            AddPopupSeparator(stack);
            AddIconPopupMenuItem(popup, stack, false, null, "New Space…", "", () =>
            {
                string name = PromptForText("New Space", "Enter a name for the new Space:", "Space " + (Store.Spaces.Count + 1));
                if (!string.IsNullOrWhiteSpace(name))
                {
                    var ns = new SpaceItem { Id = Guid.NewGuid().ToString("N").Substring(0, 8), Name = name.Trim(), AccentHex = "", IconName = "Home", ColorKey = "", ColorStrength = "Subtle", DownloadsFolder = "" };
                    Store.Spaces.Add(ns);
                    Store.SaveSpaces();
                    CycleSpace(Store.Spaces.Count - 1);
                }
            });

            int curIdx = Store.Spaces.FindIndex(s => string.Equals(s.Id, Store.Prefs.ActiveSpaceId, StringComparison.OrdinalIgnoreCase));
            var curSp = curIdx >= 0 ? Store.Spaces[curIdx] : (Store.Spaces.Count > 0 ? Store.Spaces[0] : null);
            if (curSp != null)
            {
                AddPopupSeparator(stack);
                AddIconPopupMenuItem(popup, stack, false, null, "Rename “" + curSp.Name + "”…", "", () =>
                {
                    string name = PromptForText("Rename Space", "Space name:", curSp.Name);
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        curSp.Name = name.Trim();
                        Store.SaveSpaces();
                        RefreshSpaceHeader();
                    }
                });
                AddIconPopupMenuItem(popup, stack, false, null, "Icon", "›", () => ShowSpaceIconPicker(anchor, curSp));
                AddIconPopupMenuItem(popup, stack, false, null, "Colour…", "", () => ShowSpaceColourPicker(anchor, curSp));
                if (curIdx > 0)
                {
                    AddIconPopupMenuItem(popup, stack, false, null, "Move Left", "", () =>
                    {
                        Store.Spaces.RemoveAt(curIdx);
                        Store.Spaces.Insert(curIdx - 1, curSp);
                        Store.SaveSpaces();
                        RefreshSpaceHeader();
                    });
                }
                if (curIdx >= 0 && curIdx < Store.Spaces.Count - 1)
                {
                    AddIconPopupMenuItem(popup, stack, false, null, "Move Right", "", () =>
                    {
                        Store.Spaces.RemoveAt(curIdx);
                        Store.Spaces.Insert(curIdx + 1, curSp);
                        Store.SaveSpaces();
                        RefreshSpaceHeader();
                    });
                }
                AddIconPopupMenuItem(popup, stack, false, null, "Downloads", "›", () => ShowSpaceDownloadsMenu(anchor, curSp));
                AddPopupSeparator(stack);
                AddIconPopupMenuItem(popup, stack, false, null, "Delete “" + curSp.Name + "”…", "", () =>
                {
                    if (Store.Spaces.Count <= 1) return;
                    if (MessageBox.Show("Delete space “" + curSp.Name + "” and close its tabs?", "Delete Space", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
                    var toClose = _allTabs.Where(t => string.Equals(t.SpaceId, curSp.Id, StringComparison.OrdinalIgnoreCase) && !t.KeepInEverySpace).ToList();
                    foreach (var t in toClose) CloseTab(t, true, true);
                    Store.Spaces.Remove(curSp);
                    Store.SaveSpaces();
                    CycleSpace(Math.Max(0, Math.Min(curIdx, Store.Spaces.Count - 1)));
                }, Store.Spaces.Count > 1);
            }
            popup.IsOpen = true;
        }



        private void ShowSpaceIconPicker(FrameworkElement anchor, SpaceItem sp)
        {
            StackPanel stack;
            var popup = CreateThemedPopupMenu(anchor, System.Windows.Controls.Primitives.PlacementMode.Top, out stack);
            string curIcon = string.IsNullOrEmpty(sp.IconName) ? "Home" : sp.IconName;
            foreach (var iconName in VectorIcons.SpaceIconNames)
            {
                string capName = iconName;
                bool isSel = string.Equals(curIcon, capName, StringComparison.OrdinalIgnoreCase);
                AddIconPopupMenuItem(popup, stack, isSel, VectorIcons.GetSpaceIconPath(capName), capName, "", () =>
                {
                    sp.IconName = capName;
                    Store.SaveSpaces();
                    RefreshSpaceHeader();
                });
            }
            popup.IsOpen = true;
        }



        private void ShowSpaceColourPicker(FrameworkElement anchor, SpaceItem sp)
        {
            StackPanel stack;
            var popup = CreateThemedPopupMenu(anchor, System.Windows.Controls.Primitives.PlacementMode.Top, out stack);
            stack.MinWidth = 220;
            stack.Margin = new Thickness(6, 4, 6, 4);

            string[] row1 = new[] { "", "blue", "green", "orange", "red", "purple" };
            string[] row2 = new[] { "sunset", "ocean", "mint", "berry", "sky", "amber" };
            string curKey = sp.ColorKey ?? "";
            string curStrength = string.IsNullOrEmpty(sp.ColorStrength) ? "Subtle" : sp.ColorStrength;

            Func<string, Border> makeSwatch = (key) =>
            {
                bool isSel = string.Equals(curKey, key, StringComparison.OrdinalIgnoreCase);
                Brush fill = Brushes.Transparent;
                Color c1, c2;
                bool isGrad;
                if (TryGetSpaceColorSpec(key, out c1, out c2, out isGrad))
                {
                    fill = isGrad ? (Brush)new LinearGradientBrush(c1, c2, 135.0) : new SolidColorBrush(c1);
                }
                var circle = new Border
                {
                    Width = 26,
                    Height = 26,
                    CornerRadius = new CornerRadius(13),
                    Margin = new Thickness(4),
                    Background = fill,
                    BorderBrush = isSel ? Palette.Ink : (string.IsNullOrEmpty(key) ? Palette.FrameFaint : Brushes.Transparent),
                    BorderThickness = new Thickness(isSel ? 2 : (string.IsNullOrEmpty(key) ? 1.5 : 0)),
                    Cursor = Cursors.Hand,
                    ToolTip = string.IsNullOrEmpty(key) ? "None" : (char.ToUpper(key[0]) + key.Substring(1))
                };
                if (string.IsNullOrEmpty(key))
                {
                    circle.Child = VectorIcons.Draw("M 3.5,12.5 L 12.5,3.5", Palette.FrameMuted, 13, 1.3);
                }
                circle.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    sp.ColorKey = key;
                    Store.SaveSpaces();
                    ApplyChromeThemeBrush();
                    popup.IsOpen = false;
                };
                return circle;
            };

            var r1Panel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            foreach (var k in row1) r1Panel.Children.Add(makeSwatch(k));
            stack.Children.Add(r1Panel);

            var r2Panel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 8) };
            foreach (var k in row2) r2Panel.Children.Add(makeSwatch(k));
            stack.Children.Add(r2Panel);

            var strengthRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            foreach (var stName in new[] { "Subtle", "Rich", "Vivid" })
            {
                string capSt = stName;
                bool isSel = string.Equals(curStrength, capSt, StringComparison.OrdinalIgnoreCase);
                var pill = new Border
                {
                    CornerRadius = new CornerRadius(13),
                    Padding = new Thickness(12, 5, 12, 5),
                    Margin = new Thickness(3, 0, 3, 2),
                    Background = isSel ? Palette.Ink : Palette.FrameWash,
                    Cursor = Cursors.Hand,
                    Child = new TextBlock
                    {
                        Text = capSt,
                        FontSize = 12,
                        FontWeight = isSel ? FontWeights.SemiBold : FontWeights.Normal,
                        Foreground = isSel ? Palette.Ground : Palette.Ink
                    }
                };
                pill.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    sp.ColorStrength = capSt;
                    Store.SaveSpaces();
                    ApplyChromeThemeBrush();
                    popup.IsOpen = false;
                };
                strengthRow.Children.Add(pill);
            }
            stack.Children.Add(strengthRow);
            popup.IsOpen = true;
        }



        private void ShowSpaceDownloadsMenu(FrameworkElement anchor, SpaceItem sp)
        {
            StackPanel stack;
            var popup = CreateThemedPopupMenu(anchor, System.Windows.Controls.Primitives.PlacementMode.Top, out stack);
            bool isDefault = string.IsNullOrWhiteSpace(sp.DownloadsFolder);
            AddIconPopupMenuItem(popup, stack, isDefault, null, "Same as Settings", "", () =>
            {
                sp.DownloadsFolder = "";
                Store.SaveSpaces();
            });
            if (!isDefault)
            {
                AddIconPopupMenuItem(popup, stack, true, null, Path.GetFileName(sp.DownloadsFolder), "", () => { }, false);
            }
            AddPopupSeparator(stack);
            AddIconPopupMenuItem(popup, stack, false, null, "Choose Folder…", "", () =>
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
                {
                    using (var fbd = new System.Windows.Forms.FolderBrowserDialog())
                    {
                        fbd.Description = "Choose Downloads folder for " + sp.Name + ":";
                        if (!string.IsNullOrWhiteSpace(sp.DownloadsFolder) && Directory.Exists(sp.DownloadsFolder))
                            fbd.SelectedPath = sp.DownloadsFolder;
                        if (fbd.ShowDialog(GetWin32Owner()) == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                        {
                            sp.DownloadsFolder = fbd.SelectedPath;
                            Store.SaveSpaces();
                        }
                    }
                }));
            });
            popup.IsOpen = true;
        }



        private System.Windows.Controls.Primitives.Popup CreateThemedPopupMenu(FrameworkElement anchor, System.Windows.Controls.Primitives.PlacementMode placement, out StackPanel stack)
        {
            stack = new StackPanel { Orientation = Orientation.Vertical, MinWidth = 210 };
            var card = new Border
            {
                Background = Palette.MenuBg,
                BorderBrush = Palette.MenuBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(5),
                Child = stack,
                Effect = new DropShadowEffect { BlurRadius = 22, ShadowDepth = 6, Opacity = 0.3 }
            };
            var popup = new System.Windows.Controls.Primitives.Popup
            {
                Child = card,
                AllowsTransparency = true,
                StaysOpen = false,
                PopupAnimation = System.Windows.Controls.Primitives.PopupAnimation.Fade
            };
            if (anchor != null)
            {
                popup.PlacementTarget = anchor;
                popup.Placement = placement;
            }
            else
            {
                popup.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
            }
            return popup;
        }

        private void AddPopupSeparator(StackPanel stack)
        {
            stack.Children.Add(new Border
            {
                Height = 1,
                Background = Palette.MenuSep,
                Margin = new Thickness(8, 5, 8, 5)
            });
        }

        private void AddPopupMenuItem(System.Windows.Controls.Primitives.Popup popup, StackPanel stack, string title, string shortcut, Action action, bool enabled = true)
        {
            var row = new Border
            {
                Height = 24,
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(9, 0, 9, 0),
                Margin = new Thickness(0, 1, 0, 1),
                Background = Brushes.Transparent,
                Cursor = enabled ? Cursors.Hand : Cursors.Arrow,
                Opacity = enabled ? 1.0 : 0.42
            };
            var dock = new DockPanel();
            if (!string.IsNullOrEmpty(shortcut))
            {
                var sc = new TextBlock
                {
                    Text = shortcut,
                    FontSize = 11.5,
                    Foreground = Palette.MenuSecondary,
                    Margin = new Thickness(16, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(sc, Dock.Right);
                dock.Children.Add(sc);
            }
            var lbl = new TextBlock
            {
                Text = title,
                FontSize = 13,
                Foreground = Palette.Ink,
                VerticalAlignment = VerticalAlignment.Center
            };
            dock.Children.Add(lbl);
            row.Child = dock;
            if (enabled)
            {
                row.MouseEnter += (s, e) => row.Background = Palette.MenuHot;
                row.MouseLeave += (s, e) => row.Background = Brushes.Transparent;
                row.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    popup.IsOpen = false;
                    action();
                };
            }
            stack.Children.Add(row);
        }

        private static string PromptForText(string title, string label, string defaultVal)
        {
            var win = new Window
            {
                Title = title,
                Width = 356,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                ResizeMode = ResizeMode.NoResize,
                Background = Brushes.Transparent,
                ShowInTaskbar = false,
                Topmost = true
            };

            var card = new Border
            {
                Background = Palette.MenuBg,
                BorderBrush = Palette.MenuBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(18, 16, 18, 16),
                Margin = new Thickness(10),
                Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 22, ShadowDepth = 6, Opacity = 0.38, Color = Colors.Black }
            };

            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = Palette.Ink, Margin = new Thickness(0, 0, 0, 4) });
            sp.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = Palette.Muted, Margin = new Thickness(0, 0, 0, 12) });

            var tbBorder = new Border
            {
                Background = Palette.Ground,
                BorderBrush = Palette.Hairline,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 5, 8, 5),
                Margin = new Thickness(0, 0, 0, 14)
            };
            var tb = new TextBox
            {
                Text = defaultVal ?? "",
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Palette.Ink,
                CaretBrush = Palette.Ink,
                FontSize = 13,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            tbBorder.Child = tb;
            sp.Children.Add(tbBorder);

            var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancelBtn = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 6, 14, 6),
                Margin = new Thickness(0, 0, 8, 0),
                Background = Palette.FrameWash,
                Cursor = Cursors.Hand,
                Child = new TextBlock { Text = "Cancel", FontSize = 12.5, Foreground = Palette.Ink }
            };
            cancelBtn.MouseEnter += (s, e) => cancelBtn.Background = Palette.MenuHot;
            cancelBtn.MouseLeave += (s, e) => cancelBtn.Background = Palette.FrameWash;
            cancelBtn.MouseLeftButtonUp += (s, e) => { win.DialogResult = false; win.Close(); };

            var okBtn = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 6, 16, 6),
                Background = Palette.Ink,
                Cursor = Cursors.Hand,
                Child = new TextBlock { Text = "OK", FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = Palette.Ground }
            };
            okBtn.MouseLeftButtonUp += (s, e) => { win.DialogResult = true; win.Close(); };

            btnRow.Children.Add(cancelBtn);
            btnRow.Children.Add(okBtn);
            sp.Children.Add(btnRow);

            card.Child = sp;
            win.Content = card;
            win.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) { e.Handled = true; win.DialogResult = true; win.Close(); }
                else if (e.Key == Key.Escape) { e.Handled = true; win.DialogResult = false; win.Close(); }
            };
            win.Loaded += (s, e) => { tb.Focus(); tb.SelectAll(); };
            return win.ShowDialog() == true ? tb.Text : null;
        }

        private void AnimateGlidingTabPill()
        {
            if (_glidingTabPill == null || _glidingPillTransform == null) return;
            Dispatcher.InvokeAsync(() =>
            {
                Border activeRow = null;
                foreach (var child in _tabsStack.Children)
                {
                    var b = child as Border;
                    if (b != null && b.Tag is BrowserTab && ((BrowserTab)b.Tag) == _activeTab)
                    {
                        activeRow = b;
                        break;
                    }
                }

                if (activeRow == null || (_activeTab != null && _activeTab.Pinned))
                {
                    _glidingTabPill.Visibility = Visibility.Collapsed;
                    return;
                }

                try
                {
                    Point pt = activeRow.TransformToAncestor(_tabsContainerGrid).Transform(new Point(0, 0));
                    _glidingTabPill.Margin = new Thickness(activeRow.Margin.Left, 0, 0, 0);
                    if (_glidingTabPill.Visibility != Visibility.Visible)
                    {
                        _glidingTabPill.Visibility = Visibility.Visible;
                        _glidingPillTransform.BeginAnimation(TranslateTransform.YProperty, null);
                        _glidingPillTransform.Y = pt.Y;
                    }
                    else if (Store.Prefs.ReduceAnimations)
                    {
                        _glidingPillTransform.BeginAnimation(TranslateTransform.YProperty, null);
                        _glidingPillTransform.Y = pt.Y;
                    }
                    else
                    {
                        var anim = new DoubleAnimation
                        {
                            To = pt.Y,
                            Duration = TimeSpan.FromMilliseconds(165),
                            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                        };
                        _glidingPillTransform.BeginAnimation(TranslateTransform.YProperty, anim);
                    }
                }
                catch { }
            }, DispatcherPriority.Loaded);
        }

        private UIElement CreateVerticalTabRow(BrowserTab tab, bool indented, int tabNumber = -1)
        {
            bool isLive = tab == _activeTab;
            bool isSecondarySplit = !isLive && _isSplitView && (tab == _splitLeftTab || tab == _splitRightTab);
            bool isBlank = tab.Url == "about:blank";
            bool isIconsOnly = string.Equals(Store.Prefs.TabLayout, "IconsOnly", StringComparison.OrdinalIgnoreCase);
            double rowHeight = Store.Prefs.RoomierTabs ? 36 : 28;
            double titleFontSize = Store.Prefs.RoomierTabs ? 14 : 12.5;

            var row = new Border
            {
                Tag = tab,
                Height = rowHeight,
                CornerRadius = new CornerRadius(9),
                Margin = new Thickness(indented ? 2 : 0, 1, indented ? 0 : 0, 1),
                Padding = isIconsOnly ? new Thickness(0) : new Thickness(8, 0, 8, 0),
                Background = (indented && isLive) ? Palette.FolderCardActiveRow : (isSecondarySplit ? Palette.FrameHover : Brushes.Transparent),
                Cursor = Cursors.Hand,
                AllowDrop = true,
                ClipToBounds = true,
                ToolTip = tab.DisplayTitle + "\n" + tab.Url + (tab.IsSleeping ? "\n(Sleeping — zero RAM used)" : "")
            };

            var rowScale = new ScaleTransform(1.0, 1.0);
            row.RenderTransformOrigin = new Point(0.5, 0.5);
            row.RenderTransform = rowScale;

            var outerLayer = new Grid();

            // Reading progress bar across active tab (Oriel ShowReadingProgress)
            if (isLive && Store.Prefs.ShowReadingProgress && tab.ReadProgress > 0.02)
            {
                var progGrid = new Grid { IsHitTestVisible = false };
                progGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(tab.ReadProgress, GridUnitType.Star) });
                progGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.001, 1.0 - tab.ReadProgress), GridUnitType.Star) });
                var progFill = new Border { Background = Palette.FrameTile, CornerRadius = new CornerRadius(9), Opacity = 0.75 };
                Grid.SetColumn(progFill, 0);
                progGrid.Children.Add(progFill);
                outerLayer.Children.Add(progGrid);
            }

            if (isIconsOnly)
            {
                var iconWrap = new Grid { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                iconWrap.Children.Add(CreateFaviconOrGlyph(tab, 16, true));
                outerLayer.Children.Add(iconWrap);
            }
            else
            {
                bool hideIcon = isBlank && !tab.IsPrivate && !indented;
                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = hideIcon ? new GridLength(0) : new GridLength(23) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                if (!hideIcon)
                {
                    UIElement iconEl;
                    if (tab.IsLoading)
                        iconEl = new TextBlock { Text = "◌", FontSize = 11, Foreground = Palette.FrameMuted, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
                    else if (tab.IsPrivate)
                        iconEl = VectorIcons.Draw(VectorIcons.EyeOffPath, Palette.FrameMuted, 12, 1.45);
                    else if (isBlank && indented)
                        iconEl = VectorIcons.Draw(VectorIcons.GlobeSmallPath, isLive ? Palette.Ink : Palette.FrameMuted, 13.5, 1.4);
                    else if (tab.Url != null && (tab.Url.StartsWith("find://settings", StringComparison.OrdinalIgnoreCase) || tab.Url.StartsWith("find://history", StringComparison.OrdinalIgnoreCase)))
                        iconEl = CreateFaviconOrGlyph(tab, 15, true);
                    else
                        iconEl = CreateFaviconOrGlyph(tab, 15, true);

                    var iconAlign = new Border { Width = 15, Height = 15, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Child = iconEl };
                    grid.Children.Add(iconAlign);
                }

                string normalLabel = tab.DisplayTitle;
                bool isInlineEdit = isLive && string.Equals(_editingTabId, tab.Id, StringComparison.OrdinalIgnoreCase);

                if (isInlineEdit)
                {
                    string initialEditable = Address.EditableAddress(tab.Url);
                    var inlineBox = new TextBox
                    {
                        Text = initialEditable,
                        FontSize = titleFontSize,
                        Background = Brushes.Transparent,
                        Foreground = Palette.Ink,
                        CaretBrush = Palette.Ink,
                        BorderThickness = new Thickness(0),
                        Padding = new Thickness(0),
                        VerticalContentAlignment = VerticalAlignment.Center
                    };
                    var editTab = tab;
                    bool editCommitted = false;
                    inlineBox.Loaded += (s, e) =>
                    {
                        inlineBox.Focus();
                        inlineBox.SelectAll();
                        if (!string.IsNullOrEmpty(editTab.Url) && editTab.Url != "about:blank")
                            ShowSiteCard(editTab, row, true);
                    };
                    inlineBox.TextChanged += (s, e) =>
                    {
                        if (!string.Equals(inlineBox.Text, initialEditable, StringComparison.Ordinal))
                            CloseSiteCard();
                    };
                    inlineBox.KeyDown += (s, e) =>
                    {
                        if (e.Key == Key.Enter)
                        {
                            editCommitted = true;
                            string dest = (inlineBox.Text ?? "").Trim();
                            _editingTabId = null;
                            CloseSiteCard();
                            if (!string.IsNullOrEmpty(dest)) editTab.Navigate(dest);
                            RefreshTabRows();
                            e.Handled = true;
                        }
                        else if (e.Key == Key.Escape)
                        {
                            editCommitted = true;
                            _editingTabId = null;
                            CloseSiteCard();
                            RefreshTabRows();
                            e.Handled = true;
                        }
                    };
                    inlineBox.LostKeyboardFocus += (s, e) =>
                    {
                        if (editCommitted) return;
                        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
                        {
                            if (_siteCardPopup != null && _siteCardPopup.IsOpen && _siteCardPopup.IsMouseOver) return;
                            if (string.Equals(_editingTabId, editTab.Id, StringComparison.OrdinalIgnoreCase))
                            {
                                _editingTabId = null;
                                CloseSiteCard();
                                RefreshTabRows();
                            }
                        }));
                    };
                    Grid.SetColumn(inlineBox, 1);
                    grid.Children.Add(inlineBox);
                    outerLayer.Children.Add(grid);
                    row.Child = outerLayer;
                    return row;
                }

                Address.AtRestInfo restInfo = (isLive && !isBlank) ? Address.GetAtRest(tab.Url) : null;
                bool showAtRest = restInfo != null && (Store.Prefs.ShowAddressOnActiveTab || restInfo.IsWarn);

                Brush restFg = isLive ? Palette.Ink : (Store.Prefs.HighContrastTabText ? Palette.Ink : Palette.FrameMuted);
                var titleBlock = new TextBlock
                {
                    FontSize = titleFontSize,
                    FontWeight = FontWeights.Normal,
                    Foreground = restFg,
                    Opacity = (tab.IsSleeping && !isLive && Store.Prefs.DimSleepingTabs) ? 0.45 : 1.0,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                Action applyRestText = () =>
                {
                    titleBlock.Inlines.Clear();
                    if (showAtRest && restInfo != null)
                    {
                        if (restInfo.Kind == Address.AtRestKind.NotSecure)
                            titleBlock.Inlines.Add(new System.Windows.Documents.Run("Not secure  ") { Foreground = Palette.Unsafe });
                        if (!string.IsNullOrEmpty(restInfo.Lead))
                            titleBlock.Inlines.Add(new System.Windows.Documents.Run(restInfo.Lead) { Foreground = Palette.FrameMuted });
                        titleBlock.Inlines.Add(new System.Windows.Documents.Run(restInfo.Name ?? normalLabel)
                        {
                            Foreground = Palette.Ink,
                            FontWeight = (restInfo.Kind == Address.AtRestKind.File || restInfo.Kind == Address.AtRestKind.Other)
                                ? FontWeights.Normal : FontWeights.Medium
                        });
                        if (!string.IsNullOrEmpty(restInfo.Tail))
                            titleBlock.Inlines.Add(new System.Windows.Documents.Run(restInfo.Tail) { Foreground = Palette.FrameMuted });
                    }
                    else
                    {
                        titleBlock.Inlines.Add(new System.Windows.Documents.Run(normalLabel) { Foreground = restFg });
                    }
                };
                applyRestText();
                Grid.SetColumn(titleBlock, 1);
                grid.Children.Add(titleBlock);
                outerLayer.Children.Add(grid);

                // Right-aligned crisp vector status glyphs (audio speaker / sleep / keep-awake)
                var rightStatusStack = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                    IsHitTestVisible = false,
                    Margin = new Thickness(0, 0, 2, 0)
                };
                if (tab.KeepAwake)
                {
                    rightStatusStack.Children.Add(new Border { Margin = new Thickness(0, 0, 4, 0), Child = VectorIcons.Draw(VectorIcons.BoltPath, Palette.FrameMuted, 11, 1.45) });
                }
                if (tab.IsSleeping && !isLive)
                {
                    rightStatusStack.Children.Add(new Border { Margin = new Thickness(0, 0, 3, 0), Opacity = 0.65, Child = VectorIcons.Draw(VectorIcons.MoonPath, Palette.FrameMuted, 11, 1.45) });
                }
                if (tab.IsAudible)
                {
                    rightStatusStack.Children.Add(VectorIcons.Draw(tab.IsMuted ? VectorIcons.SpeakerOffPath : VectorIcons.SpeakerOnPath, isLive ? Palette.Ink : Palette.FrameMuted, 12.5, 1.4));
                }
                if (rightStatusStack.Children.Count > 0)
                {
                    outerLayer.Children.Add(rightStatusStack);
                }

                // Floating circular 16x16 close disc overlaid on right on hover (or always visible on active folder tab)
                var closeBtn = new Border
                {
                    Width = 16,
                    Height = 16,
                    CornerRadius = new CornerRadius(8),
                    Background = (indented && isLive) ? Brushes.Transparent : Palette.InkCloseDisc,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                    Visibility = (indented && isLive) ? Visibility.Visible : Visibility.Hidden,
                    Child = VectorIcons.Draw(VectorIcons.CloseSmallPath, (indented && isLive) ? Palette.Ink : Palette.Ink, 8, 1.65)
                };
                var captured = tab;
                closeBtn.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    CloseTab(captured, true);
                };
                outerLayer.Children.Add(closeBtn);

                // Tab number badge while Ctrl is held (ShowTabNumbersOnCtrl)
                if (_isCtrlHeld && Store.Prefs.ShowTabNumbersOnCtrl && tabNumber >= 1 && tabNumber <= 9)
                {
                    outerLayer.Children.Add(new Border
                    {
                        Width = 16, Height = 16, CornerRadius = new CornerRadius(4),
                        Background = Palette.Ink,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Center,
                        Child = new TextBlock { Text = tabNumber.ToString(), FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Palette.Ground, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                    });
                }

                row.MouseEnter += (s, e) =>
                {
                    rightStatusStack.Visibility = Visibility.Hidden;
                    closeBtn.Visibility = Visibility.Visible;
                    titleBlock.Inlines.Clear();
                    titleBlock.Inlines.Add(new System.Windows.Documents.Run(normalLabel) { Foreground = isLive ? Palette.Ink : Palette.InkHoverText });
                    if (!isLive)
                    {
                        row.Background = Palette.FrameHover;
                    }
                };
                row.MouseLeave += (s, e) =>
                {
                    if (!(indented && isLive))
                        closeBtn.Visibility = Visibility.Hidden;
                    rightStatusStack.Visibility = (indented && isLive) ? Visibility.Hidden : Visibility.Visible;
                    applyRestText();
                    if (!isLive)
                    {
                        row.Background = isSecondarySplit ? Palette.FrameHover : Brushes.Transparent;
                    }
                    rowScale.ScaleX = 1.0;
                    rowScale.ScaleY = 1.0;
                };
            }

            row.Child = outerLayer;
            var capTab = tab;
            row.MouseLeftButtonDown += (s, e) =>
            {
                if (Store.Prefs.TabsGiveWhenPressed && !Store.Prefs.ReduceAnimations)
                {
                    rowScale.ScaleX = 0.97;
                    rowScale.ScaleY = 0.97;
                }
                BeginPotentialCarry(capTab, row, e);
            };
            row.MouseLeftButtonUp += (s, e) =>
            {
                rowScale.ScaleX = 1.0;
                rowScale.ScaleY = 1.0;
            };
            row.MouseDown += (s, e) =>
            {
                if (e.ChangedButton == MouseButton.Middle)
                {
                    e.Handled = true;
                    CloseTab(capTab, true);
                }
            };
            row.MouseRightButtonUp += (s, e) => { e.Handled = true; ShowTabContextMenu(capTab); };

            return row;
        }

        private void BeginPotentialCarry(BrowserTab tab, UIElement source, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            _carryTab = tab;
            _carrySource = source;
            _carryStartScreen = PointToScreen(e.GetPosition(this));
            _isCarrying = false;
            _carryOverPins = false;
            _carryOverTabs = false;
            _carryOverStage = false;
            _carryDropIndex = -1;
            source.CaptureMouse();
            source.MouseMove += OnCarryMouseMove;
            source.MouseLeftButtonUp += OnCarryMouseUp;
            e.Handled = true;
        }

        private void CancelCarry()
        {
            if (_carrySource != null)
            {
                _carrySource.MouseMove -= OnCarryMouseMove;
                _carrySource.MouseLeftButtonUp -= OnCarryMouseUp;
                _carrySource.ReleaseMouseCapture();
            }
            if (_carryPopup != null) { _carryPopup.IsOpen = false; _carryPopup = null; }
            if (_pinGhost != null) { _pinsPanel.Children.Remove(_pinGhost); _pinGhost = null; }
            if (_rowGhost != null) { _tabsStack.Children.Remove(_rowGhost); _rowGhost = null; }
            _carryTab = null;
            _carrySource = null;
            _isCarrying = false;
            _carryOverPins = false;
            _carryOverTabs = false;
            _carryOverStage = false;
            _carryDropIndex = -1;
        }

        private void OnCarryMouseMove(object sender, MouseEventArgs e)
        {
            if (_carryTab == null) return;
            Point curWin = e.GetPosition(this);
            Point curScreen = PointToScreen(curWin);
            double dx = curScreen.X - _carryStartScreen.X;
            double dy = curScreen.Y - _carryStartScreen.Y;

            if (!_isCarrying)
            {
                if (Math.Sqrt(dx * dx + dy * dy) < 5) return;
                _isCarrying = true;
                _carryVisual = _carryTab.Pinned
                    ? new Border
                    {
                        Width = 56, Height = 34, CornerRadius = new CornerRadius(9),
                        Background = Palette.FramePinLive, BorderBrush = Palette.InkPickedOutline, BorderThickness = new Thickness(1),
                        Child = CreateFaviconOrGlyph(_carryTab, 16, false),
                        Effect = new DropShadowEffect { BlurRadius = 14, ShadowDepth = 4, Opacity = 0.28 }
                    }
                    : new Border
                    {
                        Width = 208, Height = 28, CornerRadius = new CornerRadius(9), Padding = new Thickness(10, 0, 10, 0),
                        Background = Palette.FramePinLive, BorderBrush = Palette.InkPickedOutline, BorderThickness = new Thickness(1),
                        Child = new TextBlock { Text = _carryTab.DisplayTitle, FontSize = 12.5, Foreground = Palette.Ink, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis },
                        Effect = new DropShadowEffect { BlurRadius = 14, ShadowDepth = 4, Opacity = 0.28 }
                    };
                _carryPopup = new System.Windows.Controls.Primitives.Popup
                {
                    Child = _carryVisual,
                    AllowsTransparency = true,
                    IsHitTestVisible = false,
                    Placement = System.Windows.Controls.Primitives.PlacementMode.Absolute,
                    IsOpen = true
                };
            }

            if (_carryPopup != null)
            {
                var psrc = PresentationSource.FromVisual(this);
                double dpiX = psrc != null && psrc.CompositionTarget != null ? psrc.CompositionTarget.TransformToDevice.M11 : 1.0;
                double dpiY = psrc != null && psrc.CompositionTarget != null ? psrc.CompositionTarget.TransformToDevice.M22 : 1.0;
                _carryPopup.HorizontalOffset = (curScreen.X / dpiX) - (_carryTab.Pinned ? 28 : 80);
                _carryPopup.VerticalOffset = (curScreen.Y / dpiY) - 16;
            }

            Point inSidebar = e.GetPosition(_sidebarBorder);
            Point inStage = e.GetPosition(_pageCardBorder);
            double pinZoneBottom = Math.Max(52, _pinsPanel.ActualHeight + 22);
            bool inSidebarX = inSidebar.X >= -24 && inSidebar.X <= _sidebarBorder.ActualWidth + 24;
            bool overPins = !_carryTab.IsPrivate && inSidebarX && inSidebar.Y >= -16 && inSidebar.Y < pinZoneBottom;
            bool overTabs = inSidebarX && inSidebar.Y >= pinZoneBottom;
            _carryOverStage = !inSidebarX && inStage.X >= 0 && inStage.X <= _pageCardBorder.ActualWidth && inStage.Y >= 0 && inStage.Y <= _pageCardBorder.ActualHeight;

            if (overPins)
            {
                _carryOverPins = true;
                _carryOverTabs = false;
                if (_rowGhost != null) { _tabsStack.Children.Remove(_rowGhost); _rowGhost = null; }
                if (_carryVisual != null) _carryVisual.Opacity = 0.55;
                _pinsPanel.Visibility = Visibility.Visible;
                if (_pinGhost == null)
                {
                    double cw = GetDynamicPinCellWidth(_pinsPanel.Children.Count + 1);
                    _pinGhost = new Border
                    {
                        Width = cw, Height = 34, Margin = new Thickness(0, 0, 4, 4), CornerRadius = new CornerRadius(9),
                        Background = Palette.FrameWash, BorderBrush = Palette.InkGhostEdge, BorderThickness = new Thickness(1.5),
                        Opacity = 0.85, Child = CreateFaviconOrGlyph(_carryTab, 16, false)
                    };
                }
                int targetPinIdx = Math.Max(0, Math.Min(_pinsPanel.Children.Count, (int)(Math.Max(0, inSidebar.X - 10) / Math.Max(48, GetDynamicPinCellWidth(_pinsPanel.Children.Count) + 4))));
                _carryDropIndex = targetPinIdx;
                if (_pinsPanel.Children.Contains(_pinGhost)) _pinsPanel.Children.Remove(_pinGhost);
                _pinsPanel.Children.Insert(Math.Min(targetPinIdx, _pinsPanel.Children.Count), _pinGhost);
            }
            else if (overTabs)
            {
                _carryOverPins = false;
                _carryOverTabs = true;
                if (_pinGhost != null) { _pinsPanel.Children.Remove(_pinGhost); _pinGhost = null; }
                if (_carryVisual != null) _carryVisual.Opacity = 0.55;

                Point inTabs = e.GetPosition(_tabsStack);
                double rowH = (Store.Prefs.RoomierTabs ? 36 : 28) + 2;
                int maxTabRows = Math.Max(0, _tabsStack.Children.Count - 1); // keep "+ New tab" last
                int targetRowIdx = Math.Max(0, Math.Min(maxTabRows, (int)(Math.Max(0, inTabs.Y) / rowH)));
                _carryDropIndex = targetRowIdx;

                if (_rowGhost == null)
                {
                    var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                    sp.Children.Add(new Border { Width = 18, Margin = new Thickness(0, 0, 6, 0), Child = CreateFaviconOrGlyph(_carryTab, 15, true) });
                    sp.Children.Add(new TextBlock { Text = _carryTab.DisplayTitle, FontSize = 12.5, Foreground = Palette.Ink, Opacity = 0.75, VerticalAlignment = VerticalAlignment.Center });
                    _rowGhost = new Border
                    {
                        Height = Store.Prefs.RoomierTabs ? 36 : 28,
                        CornerRadius = new CornerRadius(9),
                        Margin = new Thickness(0, 1, 0, 1),
                        Padding = new Thickness(10, 0, 10, 0),
                        Background = Palette.FrameWash,
                        BorderBrush = Palette.InkGhostEdge,
                        BorderThickness = new Thickness(1.5),
                        Opacity = 0.85,
                        Child = sp
                    };
                }
                if (_tabsStack.Children.Contains(_rowGhost)) _tabsStack.Children.Remove(_rowGhost);
                _tabsStack.Children.Insert(Math.Min(targetRowIdx, Math.Max(0, _tabsStack.Children.Count - 1)), _rowGhost);
            }
            else
            {
                _carryOverPins = false;
                _carryOverTabs = false;
                if (_carryVisual != null) _carryVisual.Opacity = 0.92;
                if (_pinGhost != null) { _pinsPanel.Children.Remove(_pinGhost); _pinGhost = null; }
                if (_rowGhost != null) { _tabsStack.Children.Remove(_rowGhost); _rowGhost = null; }
            }
        }

        private async void OnCarryMouseUp(object sender, MouseButtonEventArgs e)
        {
            var tab = _carryTab;
            bool wasCarrying = _isCarrying;
            bool dropPin = _carryOverPins;
            bool dropTabs = _carryOverTabs;
            bool dropStage = _carryOverStage;
            int dropIdx = _carryDropIndex;
            Point stagePt = e.GetPosition(_pageCardBorder);
            CancelCarry();

            if (tab == null) return;
            if (wasCarrying && _foldersPanel != null && _foldersPanel.Visibility == Visibility.Visible)
            {
                foreach (UIElement child in _foldersPanel.Children)
                {
                    var fCard = child as Border;
                    var folder = fCard != null ? fCard.Tag as SidebarFolder : null;
                    if (folder != null)
                    {
                        Point fp = e.GetPosition(fCard);
                        if (fp.X >= 0 && fp.Y >= 0 && fp.X <= fCard.ActualWidth && fp.Y <= fCard.ActualHeight)
                        {
                            if (folder.Links == null) folder.Links = new List<SidebarFolderLink>();
                            if (!string.IsNullOrEmpty(tab.Url) && tab.Url != "about:blank")
                            {
                                folder.Links.Add(new SidebarFolderLink { Title = tab.DisplayTitle, Url = tab.Url });
                                folder.Expanded = true;
                                SaveSidebarFolders();
                                RefreshSidebarFolders();
                            }
                            return;
                        }
                    }
                }
            }
            if (!wasCarrying)
            {
                bool isIconsOnly = string.Equals(Store.Prefs.TabLayout, "IconsOnly", StringComparison.OrdinalIgnoreCase);
                if (tab == _activeTab && !tab.Pinned && !isIconsOnly && Store.Prefs.ClickActiveTabEditsAddress)
                {
                    if (!string.Equals(_editingTabId, tab.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        _editingTabId = tab.Id;
                        RefreshTabRows();
                    }
                    return;
                }
                _editingTabId = null;
                CloseSiteCard();
                await SelectTabAsync(tab);
                return;
            }
            if (dropStage && tab != _activeTab)
            {
                bool dropLeft = stagePt.X < (_pageCardBorder.ActualWidth / 2.0);
                await OpenTabInSplitViewAsync(tab, dropLeft);
                return;
            }
            if (dropPin && !tab.IsPrivate)
            {
                bool newlyPinned = !tab.Pinned;
                tab.Pinned = true;
                if (newlyPinned) tab.HomeUrl = tab.Url;
                _justPinnedTabId = tab.Id;

                var pinnedInSpace = GetTabsForActiveSpace().Where(t => t.Pinned && t != tab).ToList();
                _allTabs.Remove(tab);
                if (dropIdx >= 0 && dropIdx < pinnedInSpace.Count)
                {
                    int globalIdx = _allTabs.IndexOf(pinnedInSpace[dropIdx]);
                    _allTabs.Insert(Math.Max(0, globalIdx), tab);
                }
                else
                {
                    _allTabs.Add(tab);
                }
                RefreshTabRows();
                SaveCurrentSession();
            }
            else if (dropTabs)
            {
                tab.Pinned = false;
                var unpinnedInSpace = GetTabsForActiveSpace().Where(t => !t.Pinned && t != tab).ToList();
                _allTabs.Remove(tab);
                if (dropIdx >= 0 && dropIdx < unpinnedInSpace.Count)
                {
                    int globalIdx = _allTabs.IndexOf(unpinnedInSpace[dropIdx]);
                    _allTabs.Insert(Math.Max(0, globalIdx), tab);
                }
                else
                {
                    _allTabs.Add(tab);
                }
                RefreshTabRows();
                SaveCurrentSession();
            }
        }

        private UIElement CreateHorizontalTabPill(BrowserTab tab)
        {
            bool isLive = tab == _activeTab || (_isSplitView && (tab == _splitLeftTab || tab == _splitRightTab));
            var pill = new Border
            {
                Height = 30,
                MaxWidth = tab.Pinned ? 40 : 190,
                MinWidth = tab.Pinned ? 36 : 110,
                CornerRadius = new CornerRadius(7),
                Margin = new Thickness(2, 0, 2, 0),
                Padding = new Thickness(10, 0, 8, 0),
                Background = isLive ? Palette.FrameWash : Brushes.Transparent,
                Cursor = Cursors.Hand
            };

            var dock = new DockPanel();
            if (!tab.Pinned)
            {
                var closeBtn = new Border
                {
                    Width = 15, Height = 15, CornerRadius = new CornerRadius(7.5),
                    Background = Brushes.Transparent,
                    Margin = new Thickness(6, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = VectorIcons.Draw(VectorIcons.CloseSmallPath, Palette.FrameMuted, 7.5, 1.6)
                };
                var capturedClose = tab;
                closeBtn.MouseEnter += (s, e) => closeBtn.Background = Palette.InkCloseDisc;
                closeBtn.MouseLeave += (s, e) => closeBtn.Background = Brushes.Transparent;
                closeBtn.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    CloseTab(capturedClose, true);
                };
                DockPanel.SetDock(closeBtn, Dock.Right);
                dock.Children.Add(closeBtn);
            }

            if (tab.IsPrivate)
            {
                var privIcon = new Border
                {
                    Width = 14, Height = 14, Margin = new Thickness(0, 0, 6, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = VectorIcons.Draw(VectorIcons.EyeOffPath, Palette.FrameMuted, 12, 1.45)
                };
                DockPanel.SetDock(privIcon, Dock.Left);
                dock.Children.Add(privIcon);
            }

            var label = new TextBlock
            {
                Text = tab.Pinned ? tab.PinGlyph : tab.DisplayTitle,
                FontSize = 12.5,
                FontWeight = isLive ? FontWeights.Medium : FontWeights.Normal,
                Foreground = isLive ? Palette.Ink : (Store.Prefs.HighContrastTabText ? Palette.Ink : Palette.FrameMuted),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            dock.Children.Add(label);
            pill.Child = dock;

            var captured = tab;
            pill.MouseLeftButtonDown += async (s, e) =>
            {
                e.Handled = true;
                await SelectTabAsync(captured);
            };
            pill.MouseDown += (s, e) =>
            {
                if (e.ChangedButton == MouseButton.Middle) { e.Handled = true; CloseTab(captured, true); }
            };
            pill.MouseRightButtonUp += (s, e) => { e.Handled = true; ShowTabContextMenu(captured); };
            return pill;
        }

        private void ShowTabContextMenu(BrowserTab tab)
        {
            StackPanel stack;
            var popup = CreateThemedPopupMenu(null, System.Windows.Controls.Primitives.PlacementMode.MousePoint, out stack);
            string host = Address.DisplayHost(tab.Url);
            bool isWebUrl = !string.IsNullOrEmpty(tab.Url) && tab.Url.StartsWith("http", StringComparison.OrdinalIgnoreCase);

            if (!tab.IsPrivate)
            {
                if (tab.Pinned)
                {
                    AddPopupMenuItem(popup, stack, Store.Prefs.PinnedRows ? "Show as Square" : "Show as Row", "", () =>
                    {
                        Store.Prefs.PinnedRows = !Store.Prefs.PinnedRows;
                        Store.SavePrefs();
                        RefreshTabRows();
                    });
                    AddPopupMenuItem(popup, stack, "Change Letter", "", () =>
                    {
                        string letter = PromptForText("Change Pin Letter", "Enter a single letter (leave empty to reset):", tab.CustomLetter ?? tab.PinGlyph);
                        if (letter != null)
                        {
                            tab.CustomLetter = string.IsNullOrWhiteSpace(letter) ? "" : letter.Trim().Substring(0, 1).ToUpperInvariant();
                            RefreshTabRows();
                            SaveCurrentSession();
                        }
                    });
                    bool canReplace = !string.IsNullOrEmpty(tab.Url) && !string.Equals(tab.Url, tab.HomeUrl, StringComparison.OrdinalIgnoreCase);
                    AddPopupMenuItem(popup, stack, "Replace Pinned Page with Current URL", "", () =>
                    {
                        tab.HomeUrl = tab.Url;
                        SaveCurrentSession();
                    }, canReplace);
                    AddPopupMenuItem(popup, stack, tab.KeepInEverySpace ? "Keep in This Space Only" : "Keep in Every Space", "", () =>
                    {
                        tab.KeepInEverySpace = !tab.KeepInEverySpace;
                        RefreshTabRows();
                        SaveCurrentSession();
                    });
                    AddPopupMenuItem(popup, stack, "Unpin", "", () =>
                    {
                        tab.Pinned = false;
                        RefreshTabRows();
                        SaveCurrentSession();
                    });
                    AddPopupMenuItem(popup, stack, "Delete", "", () => CloseTab(tab, false, true));
                }
                else
                {
                    AddPopupMenuItem(popup, stack, "Pin", "", () =>
                    {
                        tab.Pinned = true;
                        tab.HomeUrl = tab.Url;
                        RefreshTabRows();
                        SaveCurrentSession();
                    });
                }

                if (Store.Spaces.Count > 1)
                {
                    AddPopupMenuItem(popup, stack, "Move to Space", "›", () =>
                    {
                        StackPanel spStack;
                        var spMenu = CreateThemedPopupMenu(null, System.Windows.Controls.Primitives.PlacementMode.MousePoint, out spStack);
                        foreach (var sp in Store.Spaces)
                        {
                            var capSp = sp;
                            bool isHere = string.Equals(tab.SpaceId, capSp.Id, StringComparison.OrdinalIgnoreCase);
                            AddPopupMenuItem(spMenu, spStack, (isHere ? "✓  " : "     ") + capSp.Name, "", () =>
                            {
                                tab.SpaceId = capSp.Id;
                                tab.KeepInEverySpace = false;
                                RefreshTabRows();
                                SaveCurrentSession();
                            }, !isHere);
                        }
                        spMenu.IsOpen = true;
                    });
                }
            }

            AddPopupMenuItem(popup, stack, "Open in Split View", "", async () =>
            {
                await OpenTabInSplitViewAsync(tab, false);
            }, tab != _activeTab);

            AddPopupSeparator(stack);

            AddPopupMenuItem(popup, stack, "Rename", "", () =>
            {
                string name = PromptForText("Rename Tab", "Tab title (leave empty to reset):", tab.CustomTitle ?? tab.DisplayTitle);
                if (name != null)
                {
                    tab.CustomTitle = name.Trim();
                    RefreshTabRows();
                    SaveCurrentSession();
                }
            });
            AddPopupMenuItem(popup, stack, "Duplicate", "", () =>
            {
                CreateAndSelectTab(tab.Url, false, tab.IsPrivate, tab.GroupId, tab);
            });
            AddPopupMenuItem(popup, stack, "Site Information…", "", () =>
            {
                ShowSiteCard(tab, null, false);
            }, isWebUrl && !tab.IsSleeping);
            AddPopupMenuItem(popup, stack, "Copy Address", "", () =>
            {
                SafeSetClipboardText(tab.Url ?? "");
            });
            AddPopupMenuItem(popup, stack, "Copy as Markdown Link", "", () =>
            {
                SafeSetClipboardText("[" + tab.DisplayTitle + "](" + (tab.Url ?? "") + ")");
            });
            string cleanUrl = CleanLink.Clean(tab.Url, true);
            AddPopupMenuItem(popup, stack, "Copy Clean Link", "", () =>
            {
                SafeSetClipboardText(cleanUrl);
            }, isWebUrl && !string.Equals(cleanUrl, tab.Url, StringComparison.Ordinal));
            AddPopupMenuItem(popup, stack, "Open in Side Panel", "", async () =>
            {
                if (tab != _activeTab) await OpenTabInSplitViewAsync(tab, false);
                else ToggleSplitView();
            });
            AddPopupMenuItem(popup, stack, tab.IsMuted ? "Unmute Tab" : "Mute Tab", "", () =>
            {
                tab.IsMuted = !tab.IsMuted;
                if (tab.WebView != null && tab.IsWebViewInitialized && tab.WebView.CoreWebView2 != null)
                    tab.WebView.CoreWebView2.IsMuted = tab.IsMuted;
                RefreshTabRows();
                UpdateMediaPlayerCard();
            });
            if (!string.IsNullOrEmpty(host))
            {
                bool shieldPaused = Shield.IsPaused(host);
                AddPopupMenuItem(popup, stack, shieldPaused ? "Block Ads on This Site" : "Stop Blocking Ads on This Site", "", () =>
                {
                    Shield.TogglePause(host);
                    if (tab.WebView != null && tab.IsWebViewInitialized) tab.WebView.CoreWebView2.Reload();
                });
            }
            AddPopupMenuItem(popup, stack, "Allow Copying on This Site", "", async () =>
            {
                if (tab.WebView != null && tab.IsWebViewInitialized)
                {
                    await tab.WebView.CoreWebView2.ExecuteScriptAsync(
                        "(function(){var s=document.createElement('style');s.textContent='*{user-select:text!important;-webkit-user-select:text!important;}';(document.head||document.documentElement).appendChild(s);['copy','cut','selectstart','contextmenu'].forEach(function(ev){window.addEventListener(ev,function(e){e.stopPropagation();},true);});})();");
                }
            }, isWebUrl && !tab.IsSleeping);
            bool isBookmarked = isWebUrl && Store.Bookmarks != null && Store.Bookmarks.Any(b => string.Equals(b.Url, tab.Url, StringComparison.OrdinalIgnoreCase));
            AddPopupMenuItem(popup, stack, isBookmarked ? "Remove Bookmark" : "Bookmark Tab", "", () =>
            {
                if (Store.Bookmarks == null) return;
                if (isBookmarked)
                {
                    Store.Bookmarks.RemoveAll(b => string.Equals(b.Url, tab.Url, StringComparison.OrdinalIgnoreCase));
                }
                else
                {
                    Store.Bookmarks.Insert(0, new BookmarkItem
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        Title = string.IsNullOrWhiteSpace(tab.Title) ? tab.Url : tab.Title,
                        Url = tab.Url
                    });
                }
                Store.SaveBookmarks();
            }, isWebUrl);
            AddPopupMenuItem(popup, stack, tab.KeepAwake ? "Allow Tab to Sleep" : "Keep This Site Awake", "", () =>
            {
                tab.KeepAwake = !tab.KeepAwake;
                RefreshTabRows();
                SaveCurrentSession();
            });
            AddPopupMenuItem(popup, stack, tab.IsSleeping ? "Wake Tab" : "Put to Sleep", "", async () =>
            {
                if (tab.IsSleeping)
                {
                    await SelectTabAsync(tab);
                    return;
                }
                tab.KeepAwake = false;
                tab.PutToSleep();
                RefreshTabRows();
                SaveCurrentSession();
            }, tab != _activeTab);

            AddPopupSeparator(stack);

            AddPopupMenuItem(popup, stack, "Close Tab", "", () => CloseTab(tab, true));
            var spaceUnpinned = GetTabsForActiveSpace().Where(t => !t.Pinned).ToList();
            AddPopupMenuItem(popup, stack, "Close Other Tabs", "", () =>
            {
                foreach (var ot in spaceUnpinned.Where(t => t != tab).ToList()) CloseTab(ot, true);
            }, spaceUnpinned.Count > 1);
            int curUnpinnedIdx = spaceUnpinned.IndexOf(tab);
            AddPopupMenuItem(popup, stack, "Close Tabs Below", "", () =>
            {
                if (curUnpinnedIdx >= 0)
                {
                    foreach (var bt in spaceUnpinned.Skip(curUnpinnedIdx + 1).ToList()) CloseTab(bt, true);
                }
            }, curUnpinnedIdx >= 0 && curUnpinnedIdx < spaceUnpinned.Count - 1);
            AddPopupMenuItem(popup, stack, "Reopen Closed Tab", "", () => ReopenClosedTab(), _closedTabs.Count > 0);

            popup.IsOpen = true;
        }



        private static void AddMenuItem(ContextMenu menu, string header, Action action)
        {
            var item = new MenuItem { Header = header };
            item.Click += (s, e) => action();
            menu.Items.Add(item);
        }

        // OMNIBOX ("One field." from Search README + Omnibox.swift 1:1)
        public void ShowOmnibox(bool tabSwitcherMode, bool newTabMode = false)
        {
            if (_peekPopup != null && _peekPopup.IsOpen) _peekPopup.IsOpen = false;
            // Ctrl+L / Ctrl+T toggles closed if already open in the same mode
            if (_omniboxPopup != null && _omniboxPopup.IsOpen &&
                _omniboxIsTabSwitcherMode == tabSwitcherMode && _omniboxIsNewTabMode == (newTabMode && !tabSwitcherMode))
            {
                HideOmnibox();
                return;
            }
            _omniboxIsTabSwitcherMode = tabSwitcherMode;
            _omniboxIsNewTabMode = newTabMode && !tabSwitcherMode;
            _activeSiteSearchName = null;
            _activeSiteSearchTemplate = null;
            _pendingSiteSearchName = null;
            _pendingSiteSearchTemplate = null;
            SetDrawerVisible(false);
            CloseSiteCard();

            // Size overlay to full page card (or full window if FieldInMiddleOfWindow is on) so the 74% dimming scrim covers everything!
            bool wholeWindow = Store.Prefs.FieldInMiddleOfWindow;
            FrameworkElement targetEl = wholeWindow ? (FrameworkElement)_rootGrid : (FrameworkElement)_pageCardBorder;
            double ow = (targetEl != null && targetEl.ActualWidth > 100) ? targetEl.ActualWidth : Math.Max(640, ActualWidth);
            double oh = (targetEl != null && targetEl.ActualHeight > 100) ? targetEl.ActualHeight : Math.Max(420, ActualHeight);
            _omniboxPopup.PlacementTarget = targetEl;
            _omniboxPopup.Placement = System.Windows.Controls.Primitives.PlacementMode.Relative;
            _omniboxPopup.HorizontalOffset = 0;
            _omniboxPopup.VerticalOffset = 0;
            _omniboxOverlay.Width = ow;
            _omniboxOverlay.Height = oh;
            _omniboxScrim.Background = Store.Prefs.FieldHidesPage ? (Brush)Palette.Ground : Palette.OverlayScrim;
            _omniboxScrim.CornerRadius = new CornerRadius((!wholeWindow && Store.Prefs.PageAsCard) ? 10 : 0);

            double fieldW = Math.Min(560, Math.Max(300, ow - 28));
            _omniboxContainer.Width = fieldW;
            // Official Omnibox.swift:70 & 120: 24% down when high/window-centered, or lifted 60px above dead center
            double topOffset = wholeWindow ? Math.Max(44, oh * 0.22) : Math.Max(48, (oh - 50) / 2.0 - 45);
            _omniboxContainer.Margin = new Thickness(0, topOffset, 0, 0);

            _omniboxCard.Background = Palette.Ground;
            _omniboxCard.BorderBrush = Palette.Hairline;
            _omniboxInput.Foreground = Palette.Ink;
            _omniboxInput.CaretBrush = Palette.Ink;
            _omniboxPlaceholder.Foreground = Palette.FrameFaint;
            _siteChipBorder.Background = Palette.Wash;
            _siteChipText.Foreground = Palette.Ink;
            _siteChipBorder.Visibility = Visibility.Collapsed;
            _omniboxOffersBorder.Background = Palette.Ground;
            _omniboxOffersBorder.BorderBrush = Palette.Hairline;

            if (tabSwitcherMode || _omniboxIsNewTabMode)
            {
                _omniboxInput.Text = "";
            }
            else
            {
                string currentUrl = _activeTab != null ? _activeTab.Url : "";
                _omniboxInput.Text = (currentUrl == "about:blank" || (currentUrl != null && currentUrl.StartsWith("find://"))) ? "" : Address.EditableAddress(currentUrl);
            }

            UpdateOmniboxPlaceholder();
            _omniboxPopup.IsOpen = true;
            StartOmniboxBreath();
            RefreshOmniboxOffers();
            FocusPopupControl(_omniboxInput, true);
        }

        private void HideOmnibox()
        {
            StopOmniboxBreath();
            _activeSiteSearchName = null;
            _activeSiteSearchTemplate = null;
            if (_omniboxPopup != null) _omniboxPopup.IsOpen = false;
            if (_activeTab != null && _activeTab.WebView != null)
                _activeTab.WebView.Focus();
        }

        private static readonly Tuple<string, string, string>[] BuiltInSiteSearches = new[]
        {
            Tuple.Create("youtube", "YouTube", "https://www.youtube.com/results?search_query=%s"),
            Tuple.Create("yt", "YouTube", "https://www.youtube.com/results?search_query=%s"),
            Tuple.Create("github", "GitHub", "https://github.com/search?q=%s"),
            Tuple.Create("gh", "GitHub", "https://github.com/search?q=%s"),
            Tuple.Create("google", "Google", "https://www.google.com/search?q=%s"),
            Tuple.Create("wikipedia", "Wikipedia", "https://en.wikipedia.org/w/index.php?search=%s"),
            Tuple.Create("wiki", "Wikipedia", "https://en.wikipedia.org/w/index.php?search=%s"),
            Tuple.Create("reddit", "Reddit", "https://www.reddit.com/search/?q=%s"),
            Tuple.Create("amazon", "Amazon", "https://www.amazon.com/s?k=%s"),
            Tuple.Create("spotify", "Spotify", "https://open.spotify.com/search/%s"),
            Tuple.Create("npm", "npm", "https://www.npmjs.com/search?q=%s"),
            Tuple.Create("mdn", "MDN", "https://developer.mozilla.org/en-US/search?q=%s"),
            Tuple.Create("maps", "Google Maps", "https://www.google.com/maps/search/%s")
        };

        private bool TryRunAddressBarCommand(string q)
        {
            if (!Store.Prefs.AddressBarCommands || string.IsNullOrWhiteSpace(q)) return false;
            string cmd = q.Trim().ToLowerInvariant();
            if (cmd == "settings" || cmd == "preferences") { HideOmnibox(); OpenOrSelectSettingsTab("general"); return true; }
            if (cmd == "new tab") { HideOmnibox(); CreateAndSelectTab("about:blank", false); return true; }
            if (cmd == "new private tab" || cmd == "private") { HideOmnibox(); CreateAndSelectTab("about:blank", false, true); return true; }
            if (cmd == "history") { HideOmnibox(); OpenOrSelectHistoryTab(); return true; }
            if (cmd == "downloads") { HideOmnibox(); ShowDownloadsDrawer(); return true; }
            if (cmd == "bookmarks") { HideOmnibox(); ShowBookmarksDrawer(); return true; }
            if (cmd == "passwords") { HideOmnibox(); OpenOrSelectSettingsTab("passwords"); return true; }
            if (cmd == "extensions") { HideOmnibox(); OpenOrSelectSettingsTab("extensions"); return true; }
            if (cmd == "reading mode" || cmd == "reader") { HideOmnibox(); var _ = ToggleReadingModeAsync(); return true; }
            if (cmd == "hide elements" || cmd == "curtain") { HideOmnibox(); var _ = ToggleVeilPickingAsync(); return true; }
            if (cmd == "split view" || cmd == "split") { HideOmnibox(); ToggleSplitView(); return true; }
            if (cmd == "dark mode" || cmd == "light mode")
            {
                HideOmnibox();
                Store.Prefs.Appearance = Palette.IsDark ? "Light" : "Dark";
                Store.SavePrefs();
                ApplyLayoutPreferences(true);
                return true;
            }
            return false;
        }

        private void AddMatchingCommandsToOmnibox(string q)
        {
            if (!Store.Prefs.AddressBarCommands || string.IsNullOrWhiteSpace(q) || q.Length < 2) return;
            string low = q.Trim().ToLowerInvariant();
            var cmds = new[]
            {
                Tuple.Create("Settings", "Ctrl+,", (Action)(() => { HideOmnibox(); OpenOrSelectSettingsTab("general"); })),
                Tuple.Create("History", "Ctrl+H", (Action)(() => { HideOmnibox(); OpenOrSelectHistoryTab(); })),
                Tuple.Create("Downloads", "Ctrl+J", (Action)(() => { HideOmnibox(); ShowDownloadsDrawer(); })),
                Tuple.Create("Bookmarks", "Ctrl+Shift+B", (Action)(() => { HideOmnibox(); ShowBookmarksDrawer(); })),
                Tuple.Create("Passwords", "", (Action)(() => { HideOmnibox(); OpenOrSelectSettingsTab("passwords"); })),
                Tuple.Create("Extensions", "", (Action)(() => { HideOmnibox(); OpenOrSelectSettingsTab("extensions"); })),
                Tuple.Create("New Private Tab", "Ctrl+Shift+N", (Action)(() => { HideOmnibox(); CreateAndSelectTab("about:blank", false, true); })),
                Tuple.Create("Reading Mode", "Ctrl+Shift+R", (Action)(() => { HideOmnibox(); var _ = ToggleReadingModeAsync(); })),
                Tuple.Create("Hide Elements", "Ctrl+Shift+H", (Action)(() => { HideOmnibox(); var _ = ToggleVeilPickingAsync(); })),
                Tuple.Create("Split View", "", (Action)(() => { HideOmnibox(); ToggleSplitView(); })),
                Tuple.Create(Palette.IsDark ? "Switch to Light Mode" : "Switch to Dark Mode", "", (Action)(() =>
                {
                    HideOmnibox();
                    Store.Prefs.Appearance = Palette.IsDark ? "Light" : "Dark";
                    Store.SavePrefs();
                    ApplyLayoutPreferences(true);
                }))
            };
            int added = 0;
            foreach (var c in cmds)
            {
                if (c.Item1.ToLowerInvariant().Contains(low))
                {
                    AddOmniboxOfferRow("⌘  " + c.Item1, c.Item2, c.Item3);
                    added++;
                    if (added >= 3) break;
                }
            }
        }

        private void RefreshOmniboxOffers()
        {
            _omniboxOffersStack.Children.Clear();
            _currentOfferActions.Clear();
            _selectedOfferIndex = -1;
            _pendingSiteSearchName = null;
            _pendingSiteSearchTemplate = null;

            string q = (_omniboxInput.Text ?? "").Trim();
            bool openInNew = _omniboxIsNewTabMode;

            // Active Site Search chip mode (e.g. [YouTube] cats)
            if (!string.IsNullOrEmpty(_activeSiteSearchTemplate))
            {
                if (!string.IsNullOrEmpty(q))
                {
                    string dest = Address.FormatSearch(_activeSiteSearchTemplate, q);
                    AddOmniboxOfferRow("⌕  Search " + _activeSiteSearchName + " for \"" + q + "\"", "Enter", () =>
                    {
                        HideOmnibox();
                        if (openInNew) CreateAndSelectTab(dest, false);
                        else if (_activeTab != null) _activeTab.Navigate(dest);
                    });
                }
                _omniboxOffersBorder.Visibility = _currentOfferActions.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
                if (_currentOfferActions.Count > 0) { _selectedOfferIndex = 0; HighlightSelectedOffer(); }
                return;
            }

            if (_omniboxIsTabSwitcherMode)
            {
                var matches = _allTabs.Where(t =>
                    string.IsNullOrEmpty(q) ||
                    t.DisplayTitle.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.Url.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                    .Take(9).ToList();

                foreach (var tab in matches)
                {
                    var captured = tab;
                    var spObj = Store.Spaces.FirstOrDefault(s => s.Id == tab.SpaceId);
                    string spaceName = (spObj != null ? spObj.Name : null) ?? "Personal";
                    AddOmniboxOfferRow("◰  " + tab.DisplayTitle, Address.DisplayHost(tab.Url) + " · " + spaceName, async () =>
                    {
                        HideOmnibox();
                        if (captured.SpaceId != Store.Prefs.ActiveSpaceId)
                        {
                            Store.Prefs.ActiveSpaceId = captured.SpaceId;
                            RefreshSpaceHeader();
                        }
                        await SelectTabAsync(captured);
                    });
                }
            }
            else
            {
                if (!string.IsNullOrEmpty(q))
                {
                    // Check Site Search Tab offer (SiteSearch.swift)
                    if (!q.Contains(" "))
                    {
                        string lowQ = q.ToLowerInvariant();
                        foreach (var ss in BuiltInSiteSearches)
                        {
                            if (ss.Item1.StartsWith(lowQ, StringComparison.OrdinalIgnoreCase) && lowQ.Length >= 2)
                            {
                                _pendingSiteSearchName = ss.Item2;
                                _pendingSiteSearchTemplate = ss.Item3;
                                string capName = ss.Item2;
                                string capTpl = ss.Item3;
                                AddOmniboxOfferRow("⌕  Search " + capName, "Press Tab", () =>
                                {
                                    LockSiteSearchChip(capName, capTpl);
                                });
                                break;
                            }
                        }
                    }

                    string parsedUrl = Address.TryParseUrl(q);
                    if (parsedUrl != null)
                    {
                        AddOmniboxOfferRow("→  Go to " + Address.Pretty(parsedUrl), "Open Address", () =>
                        {
                            HideOmnibox();
                            if (openInNew) CreateAndSelectTab(parsedUrl, false);
                            else if (_activeTab != null) _activeTab.Navigate(parsedUrl);
                        });
                    }
                    else
                    {
                        AddOmniboxOfferRow("⌕  Search " + Store.Prefs.SearchEngineName + " for \"" + q + "\"", "Web Search", () =>
                        {
                            HideOmnibox();
                            if (openInNew) CreateAndSelectTab(q, false);
                            else if (_activeTab != null) _activeTab.Navigate(q);
                        });
                    }

                    AddMatchingCommandsToOmnibox(q);

                    foreach (var tab in _allTabs.Where(t =>
                        t.DisplayTitle.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.Url.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).Take(3))
                    {
                        var captured = tab;
                        AddOmniboxOfferRow("◰  Switch to: " + tab.DisplayTitle, Address.DisplayHost(tab.Url), async () =>
                        {
                            HideOmnibox();
                            await SelectTabAsync(captured);
                        });
                    }

                    foreach (var bm in Store.Bookmarks.Where(b =>
                        b.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        b.Url.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).Take(3))
                    {
                        string u = bm.Url;
                        AddOmniboxOfferRow("★  " + bm.Title, Address.DisplayHost(u), () =>
                        {
                            HideOmnibox();
                            if (openInNew) CreateAndSelectTab(u, false);
                            else if (_activeTab != null) _activeTab.Navigate(u);
                        });
                    }

                    foreach (var h in Store.History.Where(x =>
                        x.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        x.Url.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).Take(4))
                    {
                        string u = h.Url;
                        AddOmniboxOfferRow("🕘  " + h.Title, Address.DisplayHost(u), () =>
                        {
                            HideOmnibox();
                            if (openInNew) CreateAndSelectTab(u, false);
                            else if (_activeTab != null) _activeTab.Navigate(u);
                        });
                    }
                }
                else
                {
                    string currentHost = _activeTab != null ? Address.DisplayHost(_activeTab.Url) : "";
                    var logins = Store.GetLoginsForHost(currentHost);
                    foreach (var login in logins)
                    {
                        var capLogin = login;
                        AddOmniboxOfferRow("🔑  Fill saved password for " + login.User, login.Host, async () =>
                        {
                            HideOmnibox();
                            if (Store.Prefs.WindowsHelloForVault && !WindowsHelloVerifier.VerifyUser(this)) return;
                            await FillSavedLoginAsync(capLogin);
                        });
                    }

                    foreach (var bm in Store.Bookmarks.Take(5))
                    {
                        string u = bm.Url;
                        AddOmniboxOfferRow("★  " + bm.Title, Address.DisplayHost(u), () =>
                        {
                            HideOmnibox();
                            if (openInNew) CreateAndSelectTab(u, false);
                            else if (_activeTab != null) _activeTab.Navigate(u);
                        });
                    }
                }
            }

            _omniboxOffersBorder.Visibility = _currentOfferActions.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (_currentOfferActions.Count > 0)
            {
                _selectedOfferIndex = (_pendingSiteSearchName != null && _currentOfferActions.Count > 1) ? 1 : 0;
                HighlightSelectedOffer();
            }
        }

        private void LockSiteSearchChip(string name, string template)
        {
            _activeSiteSearchName = name;
            _activeSiteSearchTemplate = template;
            _pendingSiteSearchName = null;
            _pendingSiteSearchTemplate = null;
            _siteChipText.Text = name;
            _siteChipBorder.Visibility = Visibility.Visible;
            _omniboxInput.Text = "";
            UpdateOmniboxPlaceholder();
            RefreshOmniboxOffers();
            _omniboxInput.Focus();
        }

        private void AddOmniboxOfferRow(string title, string subtitle, Action onPick)
        {
            var row = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8, 12, 8),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand
            };
            var dock = new DockPanel();
            var sub = new TextBlock
            {
                Text = subtitle,
                FontSize = 11.5,
                Foreground = Palette.Muted,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0)
            };
            DockPanel.SetDock(sub, Dock.Right);
            dock.Children.Add(sub);

            var main = new TextBlock
            {
                Text = title,
                FontSize = 13.5,
                Foreground = Palette.Ink,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            dock.Children.Add(main);
            row.Child = dock;

            int myIdx = _currentOfferActions.Count;
            _currentOfferActions.Add(onPick);
            row.MouseEnter += (s, e) =>
            {
                _selectedOfferIndex = myIdx;
                HighlightSelectedOffer();
            };
            row.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                onPick();
            };
            _omniboxOffersStack.Children.Add(row);
        }

        private void HighlightSelectedOffer()
        {
            for (int i = 0; i < _omniboxOffersStack.Children.Count; i++)
            {
                var b = _omniboxOffersStack.Children[i] as Border;
                if (b != null)
                {
                    b.Background = (i == _selectedOfferIndex) ? Palette.Wash : Brushes.Transparent;
                }
            }
        }

        private void OnOmniboxPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                if (!string.IsNullOrEmpty(_activeSiteSearchName))
                {
                    _activeSiteSearchName = null;
                    _activeSiteSearchTemplate = null;
                    _siteChipBorder.Visibility = Visibility.Collapsed;
                    UpdateOmniboxPlaceholder();
                    RefreshOmniboxOffers();
                    e.Handled = true;
                    return;
                }
                HideOmnibox();
                e.Handled = true;
            }
            else if (e.Key == Key.Tab && !string.IsNullOrEmpty(_pendingSiteSearchName) && !string.IsNullOrEmpty(_pendingSiteSearchTemplate))
            {
                LockSiteSearchChip(_pendingSiteSearchName, _pendingSiteSearchTemplate);
                e.Handled = true;
            }
            else if (e.Key == Key.Back && string.IsNullOrEmpty(_omniboxInput.Text) && !string.IsNullOrEmpty(_activeSiteSearchName))
            {
                _activeSiteSearchName = null;
                _activeSiteSearchTemplate = null;
                _siteChipBorder.Visibility = Visibility.Collapsed;
                UpdateOmniboxPlaceholder();
                RefreshOmniboxOffers();
                e.Handled = true;
            }
            else if (e.Key == Key.Down)
            {
                if (_currentOfferActions.Count > 0)
                {
                    _selectedOfferIndex = (_selectedOfferIndex + 1) % _currentOfferActions.Count;
                    HighlightSelectedOffer();
                }
                e.Handled = true;
            }
            else if (e.Key == Key.Up)
            {
                if (_currentOfferActions.Count > 0)
                {
                    _selectedOfferIndex = (_selectedOfferIndex - 1 + _currentOfferActions.Count) % _currentOfferActions.Count;
                    HighlightSelectedOffer();
                }
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                string txt = (_omniboxInput.Text ?? "").Trim();
                bool shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
                bool alt = Keyboard.Modifiers.HasFlag(ModifierKeys.Alt);
                bool isNew = _omniboxIsNewTabMode;

                if (!_omniboxIsTabSwitcherMode && TryRunAddressBarCommand(txt))
                {
                    e.Handled = true;
                    return;
                }

                // Shift+Enter searches with secondary ShiftReturnEngine if configured
                if (!_omniboxIsTabSwitcherMode && shift && !string.IsNullOrEmpty(txt) &&
                    !string.Equals(Store.Prefs.ShiftReturnEngine, "Off", StringComparison.OrdinalIgnoreCase))
                {
                    string altUrl = Address.SearchUrl(txt, Store.Prefs.ShiftReturnEngine);
                    HideOmnibox();
                    if (isNew || alt) CreateAndSelectTab(altUrl, false, false, null, _activeTab, alt);
                    else if (_activeTab != null) _activeTab.Navigate(altUrl);
                    e.Handled = true;
                    return;
                }

                // Alt+Enter opens in a background tab
                if (!_omniboxIsTabSwitcherMode && alt && !string.IsNullOrEmpty(txt))
                {
                    HideOmnibox();
                    CreateAndSelectTab(txt, false, false, null, _activeTab, true);
                    e.Handled = true;
                    return;
                }

                if (_selectedOfferIndex >= 0 && _selectedOfferIndex < _currentOfferActions.Count)
                {
                    _currentOfferActions[_selectedOfferIndex]();
                }
                else if (!_omniboxIsTabSwitcherMode)
                {
                    HideOmnibox();
                    if (isNew) CreateAndSelectTab(string.IsNullOrWhiteSpace(txt) ? "about:blank" : txt, false);
                    else if (_activeTab != null) _activeTab.Navigate(txt);
                }
                e.Handled = true;
            }
        }

        private async Task FillSavedLoginAsync(VaultLogin login)
        {
            if (_activeTab == null || !_activeTab.IsWebViewInitialized || _activeTab.WebView == null || login == null) return;
            // Strict origin & host re-check right before injecting credentials (prevents redirect race)
            string curUrl = _activeTab.Url ?? "";
            bool isSecureOrigin = curUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                || curUrl.StartsWith("http://localhost", StringComparison.OrdinalIgnoreCase)
                || curUrl.StartsWith("http://127.0.0.1", StringComparison.OrdinalIgnoreCase);
            if (!isSecureOrigin) return;
            string curHost = Store.NormalizeHost(Address.DisplayHost(curUrl));
            if (!string.Equals(curHost, Store.NormalizeHost(login.Host), StringComparison.OrdinalIgnoreCase)) return;

            string plain = Store.DecryptPassword(login);
            if (string.IsNullOrEmpty(plain)) return;
            string uEsc = login.User.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\u2028", "\\u2028").Replace("\u2029", "\\u2029");
            string pEsc = plain.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\u2028", "\\u2028").Replace("\u2029", "\\u2029");
            string script = @"
(function() {
  var nativeSetter = Object.getOwnPropertyDescriptor(window.HTMLInputElement.prototype, 'value').set;
  function setVal(el, v) {
    if (!el) return;
    el.focus();
    if (nativeSetter) nativeSetter.call(el, v); else el.value = v;
    el.dispatchEvent(new Event('input', {bubbles:true}));
    el.dispatchEvent(new Event('change', {bubbles:true}));
  }
  var pw = document.querySelector('input[type=""password""]');
  if (pw) setVal(pw, '" + pEsc + @"');
  var inputs = document.querySelectorAll('input[type=""email""], input[type=""text""], input[autocomplete=""username""], input:not([type])');
  for (var i = 0; i < inputs.length; i++) {
    if (inputs[i].offsetParent !== null && !inputs[i].readOnly && !inputs[i].disabled) {
      setVal(inputs[i], '" + uEsc + @"');
      break;
    }
  }
})();";
            await _activeTab.WebView.CoreWebView2.ExecuteScriptAsync(script);
        }

        private bool HandleEscapeKey()
        {
            if (_isCarrying)
            {
                CancelCarry();
                return true;
            }
            if (_switcherPopup != null && _switcherPopup.IsOpen)
            {
                _switcherPopup.IsOpen = false;
                return true;
            }
            if (_omniboxPopup != null && _omniboxPopup.IsOpen)
            {
                HideOmnibox();
                return true;
            }
            if (_peekPopup != null && _peekPopup.IsOpen)
            {
                ClosePeekCard();
                return true;
            }
            if (_extPopup != null && _extPopup.IsOpen)
            {
                CloseExtensionPopup();
                return true;
            }
            if (_drawerPopup != null && _drawerPopup.IsOpen)
            {
                SetDrawerVisible(false);
                return true;
            }
            if (_findPopup != null && _findPopup.IsOpen)
            {
                HideFindBar();
                return true;
            }
            if (_activeTab != null && _activeTab.IsVeilPicking)
            {
                StopVeilPicking();
                return true;
            }
            if (_isFullScreen)
            {
                if (Store.Prefs.EscTwiceLeavesFullScreen)
                {
                    if ((DateTime.UtcNow - _lastFullScreenEscUtc).TotalMilliseconds < 1500)
                    {
                        _lastFullScreenEscUtc = DateTime.MinValue;
                        ToggleFullScreen();
                    }
                    else
                    {
                        _lastFullScreenEscUtc = DateTime.UtcNow;
                        ShowSpaceToast("Press Esc again to leave full screen");
                    }
                }
                else
                {
                    ToggleFullScreen();
                }
                return true;
            }
            return false;
        }

        private void StepMruSwitcher(bool backwards)
        {
            var spaceTabs = GetTabsForActiveSpace();
            var candidates = _mruTabs.Where(t => spaceTabs.Contains(t)).ToList();
            foreach (var st in spaceTabs)
            {
                if (!candidates.Contains(st)) candidates.Add(st);
            }
            if (Store.Prefs.CtrlTabSkipsPinned)
                candidates = candidates.Where(t => !t.Pinned).ToList();
            if (candidates.Count < 2) return;

            if (_switcherPopup == null || !_switcherPopup.IsOpen)
            {
                _switcherList = candidates.Take(8).ToList();
                _switcherIndex = backwards ? (_switcherList.Count - 1) : 1;
            }
            else
            {
                _switcherIndex = backwards
                    ? (_switcherIndex - 1 + _switcherList.Count) % _switcherList.Count
                    : (_switcherIndex + 1) % _switcherList.Count;
            }

            _switcherStack.Children.Clear();
            _switcherCard.Background = Palette.MenuBg;
            _switcherCard.BorderBrush = Palette.MenuBorder;
            for (int i = 0; i < _switcherList.Count; i++)
            {
                var t = _switcherList[i];
                bool sel = i == _switcherIndex;
                var tile = new Border
                {
                    Width = 112,
                    Height = 76,
                    Margin = new Thickness(4, 0, 4, 0),
                    Padding = new Thickness(8),
                    CornerRadius = new CornerRadius(10),
                    Background = sel ? Palette.MenuHot : Brushes.Transparent,
                    BorderBrush = sel ? Palette.InkPickedOutline : Brushes.Transparent,
                    BorderThickness = new Thickness(1)
                };
                var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
                sp.Children.Add(new Border { Width = 24, Height = 24, Margin = new Thickness(0, 0, 0, 6), Child = CreateFaviconOrGlyph(t, 20, true) });
                sp.Children.Add(new TextBlock
                {
                    Text = t.DisplayTitle,
                    FontSize = 11.5,
                    Foreground = sel ? Palette.Ink : Palette.MenuSecondary,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    MaxWidth = 96
                });
                tile.Child = sp;
                _switcherStack.Children.Add(tile);
            }
            if (_switcherPopup != null) _switcherPopup.IsOpen = true;
        }

        private async Task CommitMruSwitcherAsync()
        {
            if (_switcherPopup == null || !_switcherPopup.IsOpen) return;
            _switcherPopup.IsOpen = false;
            if (_switcherIndex >= 0 && _switcherIndex < _switcherList.Count)
            {
                await SelectTabAsync(_switcherList[_switcherIndex]);
            }
        }

        private async Task StepAdjacentTabAsync(bool prev)
        {
            var spaceTabs = GetTabsForActiveSpace();
            if (spaceTabs.Count > 1 && _activeTab != null)
            {
                int cur = spaceTabs.IndexOf(_activeTab);
                int next = prev
                    ? (cur - 1 + spaceTabs.Count) % spaceTabs.Count
                    : (cur + 1) % spaceTabs.Count;
                await SelectTabAsync(spaceTabs[next]);
            }
        }

        private async void OnWindowPreviewKeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.LeftCtrl || e.Key == Key.RightCtrl)
            {
                if (_isCtrlHeld)
                {
                    _isCtrlHeld = false;
                    if (Store.Prefs.ShowTabNumbersOnCtrl) RefreshTabRows();
                }
                if (_switcherPopup != null && _switcherPopup.IsOpen)
                {
                    await CommitMruSwitcherAsync();
                }
            }
        }

        // KEYBOARD SHORTCUTS
        private void OnThreadPreprocessMessage(ref System.Windows.Interop.MSG msg, ref bool handled)
        {
            if (handled || !IsActive) return;
            if (msg.message != 0x0104 && msg.message != 0x0100) return; // WM_SYSKEYDOWN or WM_KEYDOWN

            int vk = msg.wParam.ToInt32();
            var mods = Keyboard.Modifiers;
            bool ctrl = mods.HasFlag(ModifierKeys.Control);
            bool shift = mods.HasFlag(ModifierKeys.Shift);
            bool alt = mods.HasFlag(ModifierKeys.Alt) || msg.message == 0x0104;

            // 1. Alt+1..9 (and NumPad 1..9) — instant Space switching with zero Windows beep
            if (alt && !ctrl && !shift)
            {
                int spIdx = -1;
                if (vk >= 0x31 && vk <= 0x39) spIdx = vk - 0x31;
                else if (vk >= 0x61 && vk <= 0x69) spIdx = vk - 0x61;
                if (spIdx >= 0)
                {
                    handled = true;
                    if (!ShouldRunShortcutOnce("A:" + (spIdx + 1))) return;
                    if (Store.Prefs.CtrlNumbersSwitchSpaces)
                    {
                        var spaceTabs = GetTabsForActiveSpace();
                        if (spIdx == 8 && spaceTabs.Count > 0) spIdx = spaceTabs.Count - 1;
                        if (spIdx < spaceTabs.Count) { var _ = SelectTabAsync(spaceTabs[spIdx]); }
                    }
                    else if (spIdx < Store.Spaces.Count)
                    {
                        CycleSpace(spIdx);
                    }
                    return;
                }
            }

            // 2. High-frequency browser Ctrl shortcuts intercepted at Win32 loop (0ms latency, works even mid-load)
            if (ctrl && !alt)
            {
                string keyStr = null;
                if (!shift)
                {
                    if (vk == 0x48) keyStr = "h";        // Ctrl+H (History)
                    else if (vk == 0x59) keyStr = "y";   // Ctrl+Y (History)
                    else if (vk == 0xBC) keyStr = ",";   // Ctrl+, (Settings)
                    else if (vk == 0x54) keyStr = "t";   // Ctrl+T (New Tab)
                    else if (vk == 0x57) keyStr = "w";   // Ctrl+W (Close Tab)
                    else if (vk == 0x4C) keyStr = "l";   // Ctrl+L (Address)
                    else if (vk == 0x4B) keyStr = "k";   // Ctrl+K (Switcher)
                    else if (vk == 0x53) keyStr = "s";   // Ctrl+S (Fold Sidebar)
                    else if (vk == 0x46) keyStr = "f";   // Ctrl+F (Find)
                    else if (vk == 0x4A) keyStr = "j";   // Ctrl+J (Downloads)
                    else if (vk == 0x52) keyStr = "r";   // Ctrl+R (Reload)
                    else if (vk == 0xDB) keyStr = "[";   // Ctrl+[ (Back)
                    else if (vk == 0xDD) keyStr = "]";   // Ctrl+] (Forward)
                    else if (vk >= 0x31 && vk <= 0x39)
                    {
                        int idx = vk - 0x31;
                        handled = true;
                        if (!ShouldRunShortcutOnce("C:" + (idx + 1))) return;
                        if (Store.Prefs.CtrlNumbersSwitchSpaces && idx < Store.Spaces.Count) { CycleSpace(idx); return; }
                        var spaceTabs = GetTabsForActiveSpace();
                        if (idx == 8 && spaceTabs.Count > 0) idx = spaceTabs.Count - 1;
                        if (idx < spaceTabs.Count) { var _ = SelectTabAsync(spaceTabs[idx]); }
                        return;
                    }
                }
                else
                {
                    if (vk == 0x54) keyStr = "t";        // Ctrl+Shift+T (Reopen Closed)
                    else if (vk == 0x4E) keyStr = "n";   // Ctrl+Shift+N (Private Tab)
                    else if (vk == 0x53) keyStr = "s";   // Ctrl+Shift+S (Top/Left Bar)
                    else if (vk == 0x42) keyStr = "b";   // Ctrl+Shift+B (Bookmark)
                    else if (vk == 0x52) keyStr = "r";   // Ctrl+Shift+R (Reader)
                    else if (vk == 0x48) keyStr = "h";   // Ctrl+Shift+H (Curtain)
                    else if (vk == 0x50) keyStr = "p";   // Ctrl+Shift+P (PiP)
                    else if (vk == 0x4A) keyStr = "j";   // Ctrl+Shift+J (Downloads)
                }

                if (keyStr != null)
                {
                    handled = true;
                    string sig = "C" + (shift ? "S" : "") + ":" + keyStr;
                    if (!ShouldRunShortcutOnce(sig)) return;
                    var _ = HandleShortcutKeyAsync(keyStr, shift);
                    return;
                }
            }
        }

        private async void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
        {
            var mods = Keyboard.Modifiers;
            bool ctrl = mods.HasFlag(ModifierKeys.Control);
            bool shift = mods.HasFlag(ModifierKeys.Shift);
            bool alt = mods.HasFlag(ModifierKeys.Alt);
            // CRITICAL on Windows WPF: when Alt is held, e.Key is Key.System and the real key is e.SystemKey!
            Key k = (e.Key == Key.System) ? e.SystemKey : e.Key;

            if ((k == Key.LeftCtrl || k == Key.RightCtrl) && !_isCtrlHeld)
            {
                _isCtrlHeld = true;
                if (Store.Prefs.ShowTabNumbersOnCtrl) RefreshTabRows();
            }

            if (k == Key.Escape)
            {
                if (HandleEscapeKey())
                {
                    e.Handled = true;
                    return;
                }
            }

            if (k == Key.F11)
            {
                ToggleFullScreen();
                e.Handled = true;
                return;
            }
            if (k == Key.F12 || (ctrl && shift && !alt && k == Key.I))
            {
                if (_activeTab != null && _activeTab.IsWebViewInitialized && _activeTab.WebView != null)
                    _activeTab.WebView.CoreWebView2.OpenDevToolsWindow();
                e.Handled = true;
                return;
            }
            if (k == Key.F5)
            {
                if (_activeTab != null && _activeTab.IsWebViewInitialized && _activeTab.WebView != null)
                {
                    if (ctrl || shift) await _activeTab.WebView.CoreWebView2.ExecuteScriptAsync("location.reload(true)");
                    else _activeTab.WebView.CoreWebView2.Reload();
                }
                e.Handled = true;
                return;
            }
            if (k == Key.F6 || (alt && !ctrl && !shift && k == Key.D))
            {
                ShowOmnibox(false, false);
                e.Handled = true;
                return;
            }
            if (k == Key.F3)
            {
                if (_findPopup != null && _findPopup.IsOpen && !string.IsNullOrEmpty(_findInput.Text))
                    await ExecuteFindOnPageAsync(_findInput.Text, !shift);
                else
                    ShowFindBar();
                e.Handled = true;
                return;
            }
            if (ctrl && !alt && k == Key.F4)
            {
                if (_activeTab != null) CloseTab(_activeTab);
                e.Handled = true;
                return;
            }
            if (alt && !ctrl && !shift && k == Key.Home)
            {
                if (_activeTab != null && _activeTab.Pinned && !string.IsNullOrEmpty(_activeTab.HomeUrl))
                    _activeTab.Navigate(_activeTab.HomeUrl);
                e.Handled = true;
                return;
            }
            if (alt && shift && !ctrl && (k == Key.Left || k == Key.Right))
            {
                FocusSplitPane(k == Key.Left);
                e.Handled = true;
                return;
            }
            if (alt && !ctrl && !shift && (k == Key.Left || k == Key.Right))
            {
                if (_activeTab != null && _activeTab.WebView != null)
                {
                    if (k == Key.Left && _activeTab.WebView.CanGoBack) _activeTab.WebView.GoBack();
                    else if (k == Key.Right && _activeTab.WebView.CanGoForward) _activeTab.WebView.GoForward();
                }
                e.Handled = true;
                return;
            }
            if (alt && shift && !ctrl && k == Key.N)
            {
                ToggleSplitView();
                e.Handled = true;
                return;
            }
            if (alt && shift && !ctrl && k == Key.L)
            {
                OpenOrSelectSettingsTab("passwords");
                e.Handled = true;
                return;
            }
            if (alt && shift && !ctrl && k == Key.C)
            {
                if (_activeTab != null && !string.IsNullOrEmpty(_activeTab.Url))
                    SafeSetClipboardText(CleanLink.Clean(_activeTab.Url, true));
                e.Handled = true;
                return;
            }
            if (alt && shift && !ctrl && k == Key.D)
            {
                if (_activeTab != null)
                {
                    PageFeatures.ToggleDuskForSite(Address.DisplayHost(_activeTab.Url));
                    await _activeTab.ApplySiteStyleSheetsAsync();
                }
                e.Handled = true;
                return;
            }
            if (alt && !ctrl && !shift && ((k >= Key.D1 && k <= Key.D9) || (k >= Key.NumPad1 && k <= Key.NumPad9)))
            {
                int spIdx = (k >= Key.NumPad1 && k <= Key.NumPad9) ? (int)(k - Key.NumPad1) : (int)(k - Key.D1);
                if (Store.Prefs.CtrlNumbersSwitchSpaces)
                {
                    var spaceTabs = GetTabsForActiveSpace();
                    if (spIdx == 8 && spaceTabs.Count > 0) spIdx = spaceTabs.Count - 1;
                    if (spIdx < spaceTabs.Count) { await SelectTabAsync(spaceTabs[spIdx]); e.Handled = true; return; }
                }
                else if (spIdx < Store.Spaces.Count)
                {
                    CycleSpace(spIdx);
                    e.Handled = true;
                    return;
                }
            }

            if (ctrl && !alt)
            {
                if (!shift && (k >= Key.D1 && k <= Key.D9))
                {
                    int idx = (int)(k - Key.D1);
                    if (Store.Prefs.CtrlNumbersSwitchSpaces && idx < Store.Spaces.Count)
                    {
                        CycleSpace(idx);
                        e.Handled = true;
                        return;
                    }
                    var spaceTabs = GetTabsForActiveSpace();
                    if (idx == 8 && spaceTabs.Count > 0) idx = spaceTabs.Count - 1;
                    if (idx < spaceTabs.Count)
                    {
                        await SelectTabAsync(spaceTabs[idx]);
                        e.Handled = true;
                        return;
                    }
                }
                if (k == Key.Tab)
                {
                    StepMruSwitcher(shift);
                    e.Handled = true;
                    return;
                }
                if (k == Key.PageDown || k == Key.PageUp)
                {
                    await StepAdjacentTabAsync(k == Key.PageUp);
                    e.Handled = true;
                    return;
                }

                // Never intercept standard text-editing shortcuts (Ctrl+C/V/X/A/Z) without Shift
                if (!shift && (k == Key.C || k == Key.V || k == Key.X || k == Key.A || k == Key.Z))
                    return;

                string keyStr = KeyToShortcutString(k);
                if (!string.IsNullOrEmpty(keyStr))
                {
                    string sig = "C" + (shift ? "S" : "") + ":" + keyStr;
                    if (!ShouldRunShortcutOnce(sig)) { e.Handled = true; return; }
                    bool handled = await HandleShortcutKeyAsync(keyStr, shift);
                    if (handled) e.Handled = true;
                }
            }
        }

        private static string KeyToShortcutString(Key k)
        {
            switch (k)
            {
                case Key.L: return "l";
                case Key.K: return "k";
                case Key.T: return "t";
                case Key.W: return "w";
                case Key.R: return "r";
                case Key.H: return "h";
                case Key.U: return "u";
                case Key.P: return "p";
                case Key.S: return "s";
                case Key.B: return "b";
                case Key.Y: return "y";
                case Key.J: return "j";
                case Key.D: return "d";
                case Key.N: return "n";
                case Key.F: return "f";
                case Key.Z: return "z";
                case Key.C: return "c";
                case Key.V: return "v";
                case Key.O: return "o";
                case Key.M: return "m";
                case Key.Q: return "q";
                case Key.Delete: return "delete";
                case Key.OemComma: return ",";
                case Key.OemOpenBrackets: return "[";
                case Key.OemCloseBrackets: return "]";
                case Key.OemPlus: return "=";
                case Key.Add: return "=";
                case Key.OemMinus: return "-";
                case Key.Subtract: return "-";
                case Key.D0: return "0";
                case Key.G: return "g";
                default: return "";
            }
        }

        private async Task<bool> HandleShortcutKeyAsync(string key, bool shift)
        {
            if (!shift)
            {
                switch (key)
                {
                    case "l":
                        ShowOmnibox(false, false);
                        return true;
                    case "k":
                        ShowOmnibox(true, false);
                        return true;
                    case "t":
                        if (Store.Prefs.NewTabInFloatingField) ShowOmnibox(false, true);
                        else CreateAndSelectTab("about:blank", false);
                        return true;
                    case "w":
                        if (_activeTab != null) CloseTab(_activeTab);
                        return true;
                    case "n":
                        try { Process.Start(System.Reflection.Assembly.GetExecutingAssembly().Location); } catch { }
                        return true;
                    case "o":
                        if (_peekPopup != null && _peekPopup.IsOpen && _peekTab != null)
                        {
                            var keep = _peekTab;
                            _peekTab = null;
                            _peekWebHost.Child = null;
                            _peekPopup.IsOpen = false;
                            AttachTabEvents(keep);
                            InsertNewTab(keep, _activeTab);
                            await SelectTabAsync(keep);
                            RefreshTabRows();
                            return true;
                        }
                        using (var ofd = new System.Windows.Forms.OpenFileDialog())
                        {
                            ofd.Filter = "Web files|*.html;*.htm;*.pdf;*.svg;*.png;*.jpg;*.txt|All files|*.*";
                            if (ofd.ShowDialog() == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(ofd.FileName))
                                CreateAndSelectTab(new Uri(ofd.FileName).AbsoluteUri, false);
                        }
                        return true;
                    case "p":
                        if (_activeTab != null && _activeTab.IsWebViewInitialized && _activeTab.WebView != null)
                            await _activeTab.WebView.CoreWebView2.ExecuteScriptAsync("window.print()");
                        return true;
                    case "r":
                        if (_activeTab != null && _activeTab.IsWebViewInitialized && _activeTab.WebView != null)
                            _activeTab.WebView.CoreWebView2.Reload();
                        return true;
                    case "s":
                        ToggleSidebarFold();
                        return true;
                    case "h":
                    case "y":
                        OpenOrSelectHistoryTab();
                        return true;
                    case "j":
                        ShowDownloadsDrawer();
                        return true;
                    case "d":
                        if (_activeTab != null) CreateAndSelectTab(_activeTab.Url, false, _activeTab.IsPrivate, _activeTab.GroupId, _activeTab);
                        return true;
                    case "f":
                        ShowFindBar();
                        return true;
                    case "g":
                        if (_findPopup != null && _findPopup.IsOpen && !string.IsNullOrEmpty(_findInput.Text))
                            await ExecuteFindOnPageAsync(_findInput.Text, true);
                        else
                            ShowFindBar();
                        return true;
                    case "=":
                    case "+":
                        if (_activeTab != null && _activeTab.WebView != null)
                            _activeTab.WebView.ZoomFactor = Math.Min(3.0, _activeTab.WebView.ZoomFactor + 0.1);
                        return true;
                    case "-":
                        if (_activeTab != null && _activeTab.WebView != null)
                            _activeTab.WebView.ZoomFactor = Math.Max(0.25, _activeTab.WebView.ZoomFactor - 0.1);
                        return true;
                    case "0":
                        if (_activeTab != null && _activeTab.WebView != null)
                            _activeTab.WebView.ZoomFactor = Store.Prefs.DefaultZoomPercent / 100.0;
                        return true;
                    case ",":
                        OpenOrSelectSettingsTab("general");
                        return true;
                    case "[":
                        if (_activeTab != null && _activeTab.WebView != null && _activeTab.WebView.CanGoBack)
                            _activeTab.WebView.GoBack();
                        return true;
                    case "]":
                        if (_activeTab != null && _activeTab.WebView != null && _activeTab.WebView.CanGoForward)
                            _activeTab.WebView.GoForward();
                        return true;
                    case "z":
                        if (_activeTab != null && _activeTab.IsVeilPicking)
                        {
                            string host = Address.DisplayHost(_activeTab.Url);
                            var veils = PageFeatures.GetVeils(host);
                            if (veils.Count > 0)
                            {
                                PageFeatures.RemoveVeil(host, veils[veils.Count - 1].Selector);
                                await _activeTab.ApplySiteStyleSheetsAsync();
                            }
                            return true;
                        }
                        if (Store.Prefs.CtrlZReopensClosedTab)
                        {
                            ReopenClosedTab();
                            return true;
                        }
                        break;
                }
            }
            else
            {
                switch (key)
                {
                    case "t":
                        ReopenClosedTab();
                        return true;
                    case "n":
                        OpenOrCreatePrivateWorkspace();
                        return true;
                    case "w":
                        Close();
                        return true;
                    case "q":
                        Application.Current.Shutdown();
                        return true;
                    case "m":
                        if (_activeTab != null)
                        {
                            _activeTab.IsMuted = !_activeTab.IsMuted;
                            if (_activeTab.WebView != null && _activeTab.IsWebViewInitialized && _activeTab.WebView.CoreWebView2 != null)
                                _activeTab.WebView.CoreWebView2.IsMuted = _activeTab.IsMuted;
                            RefreshTabRows();
                            UpdateMediaPlayerCard();
                        }
                        return true;
                    case "o":
                        ShowBookmarksDrawer();
                        return true;
                    case "delete":
                        OpenOrSelectSettingsTab("privacy");
                        return true;
                    case "[":
                        await StepAdjacentTabAsync(true);
                        return true;
                    case "]":
                        await StepAdjacentTabAsync(false);
                        return true;
                    case "g":
                        if (_findPopup != null && _findPopup.IsOpen && !string.IsNullOrEmpty(_findInput.Text))
                            await ExecuteFindOnPageAsync(_findInput.Text, false);
                        else
                            ShowFindBar();
                        return true;
                    case "s":
                        Store.Prefs.TabLayout = string.Equals(Store.Prefs.TabLayout, "Top", StringComparison.OrdinalIgnoreCase) ? "Left" : "Top";
                        Store.SavePrefs();
                        ApplyLayoutPreferences();
                        return true;
                    case "r":
                        await ToggleReadingModeAsync();
                        return true;
                    case "h":
                        await ToggleVeilPickingAsync();
                        return true;
                    case "u":
                        ShowHiddenElementsDrawer();
                        return true;
                    case "p":
                        await TogglePictureInPictureAsync();
                        return true;
                    case "b":
                        BookmarkCurrentPageAndShowCard();
                        return true;
                    case "j":
                        ShowDownloadsDrawer();
                        return true;
                    case "d":
                        if (_activeTab != null)
                        {
                            string host = Address.DisplayHost(_activeTab.Url);
                            PageFeatures.ToggleDuskForSite(host);
                            await _activeTab.ApplySiteStyleSheetsAsync();
                        }
                        return true;
                    case "c":
                        if (_activeTab != null && !string.IsNullOrEmpty(_activeTab.Url))
                        {
                            SafeSetClipboardText(CleanLink.Clean(_activeTab.Url, true));
                        }
                        return true;
                    case "v":
                        if (_activeTab != null && Clipboard.ContainsText())
                        {
                            string clip = Clipboard.GetText();
                            if (!string.IsNullOrWhiteSpace(clip))
                                _activeTab.Navigate(clip.Trim());
                        }
                        return true;
                }
            }
            return false;
        }

        private async Task ToggleReadingModeAsync()
        {
            if (_activeTab == null || !_activeTab.IsWebViewInitialized || _activeTab.WebView == null) return;
            await _activeTab.WebView.CoreWebView2.ExecuteScriptAsync(PageFeatures.GetReaderToggleScript(Palette.IsDark));
        }

        private async Task ToggleVeilPickingAsync()
        {
            if (_activeTab == null || !_activeTab.IsWebViewInitialized || _activeTab.WebView == null) return;
            if (_activeTab.IsVeilPicking)
            {
                StopVeilPicking();
            }
            else
            {
                _activeTab.IsVeilPicking = true;
                _veilBannerText.Text = "Point and click any banner, overlay, or clutter to hide it permanently on this site · ↑/↓ expand/narrow · Esc to finish";
                _veilBanner.Visibility = Visibility.Visible;
                await _activeTab.WebView.CoreWebView2.ExecuteScriptAsync("if(window.__officeVeil) window.__officeVeil.on();");
            }
        }

        private async void StopVeilPicking()
        {
            if (_activeTab == null) return;
            _activeTab.IsVeilPicking = false;
            _veilBanner.Visibility = Visibility.Collapsed;
            if (_activeTab.IsWebViewInitialized && _activeTab.WebView != null)
            {
                await _activeTab.WebView.CoreWebView2.ExecuteScriptAsync("if(window.__officeVeil) window.__officeVeil.off();");
            }
        }

        private async Task TogglePictureInPictureAsync()
        {
            if (_activeTab == null || !_activeTab.IsWebViewInitialized || _activeTab.WebView == null) return;
            await _activeTab.WebView.CoreWebView2.ExecuteScriptAsync(PageFeatures.PictureInPictureToggleScript);
        }

        private async Task ToggleTranslatePageAsync()
        {
            if (_activeTab == null || !_activeTab.IsWebViewInitialized || _activeTab.WebView == null) return;
            await _activeTab.WebView.CoreWebView2.ExecuteScriptAsync(PageFeatures.GetInPageTranslateScript(Store.Prefs.TranslateTargetLang));
        }

        private void BookmarkCurrentPageAndShowCard()
        {
            if (_activeTab == null || string.IsNullOrWhiteSpace(_activeTab.Url) || _activeTab.Url == "about:blank" || _activeTab.Url.StartsWith("find://"))
            {
                ShowBookmarksPopover(_bmDoor, false);
                return;
            }
            var existing = Store.Bookmarks.FirstOrDefault(b => string.Equals(b.Url, _activeTab.Url, StringComparison.OrdinalIgnoreCase));
            if (existing == null)
            {
                existing = new BookmarkItem
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Title = _activeTab.DisplayTitle,
                    Url = _activeTab.Url,
                    DateIso = DateTime.UtcNow.ToString("o")
                };
                Store.Bookmarks.Insert(0, existing);
                Store.SaveBookmarks();
                if (Store.Prefs.SyncEnabled) FolderSync.PushToSyncFolder();
                RefreshBookmarksBar();
                UpdateBookmarkDoorIcon();
            }
            ShowBookmarksPopover(_bmDoor, true);
        }

        // Exact 1:1 port of oriel-ref/src/ui/data/BookmarkDoor.tsx + data.css:
        // 280px rounded 12px Ground card + rotated diamond arrow, 27px rows with 15x15 r=3.3 monogram marks,
        // middle-click background open, right-click Open/Rename/Remove, hairline rule, Add/Edit foot row, and inline Bookmarked Card.
        private void ShowBookmarksPopover(FrameworkElement anchor, bool openCardDirectly = false)
        {
            bool canBookmark = _activeTab != null && !string.IsNullOrWhiteSpace(_activeTab.Url) && _activeTab.Url != "about:blank" && !_activeTab.Url.StartsWith("find://");
            var existing = canBookmark ? Store.Bookmarks.FirstOrDefault(b => string.Equals(b.Url, _activeTab.Url, StringComparison.OrdinalIgnoreCase)) : null;

            var cardHost = new Border
            {
                Width = 280,
                Background = Palette.Ground,
                BorderBrush = Palette.CardEdge,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Effect = new DropShadowEffect { BlurRadius = 20, ShadowDepth = 6, Opacity = 0.24 }
            };

            // Diamond pointer arrow at top right pointing directly at the bookmark door
            var wrapper = new Grid { Margin = new Thickness(8, 6, 8, 12) };
            var arrow = new Border
            {
                Width = 12,
                Height = 12,
                Background = Palette.Ground,
                BorderBrush = Palette.CardEdge,
                BorderThickness = new Thickness(1, 1, 0, 0),
                CornerRadius = new CornerRadius(2),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, -5, 16, 0),
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new RotateTransform(45)
            };
            wrapper.Children.Add(cardHost);
            wrapper.Children.Add(arrow);

            var popup = new System.Windows.Controls.Primitives.Popup
            {
                Child = wrapper,
                PlacementTarget = anchor ?? _bmDoor,
                Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom,
                HorizontalOffset = -236,
                VerticalOffset = 4,
                AllowsTransparency = true,
                StaysOpen = false,
                PopupAnimation = System.Windows.Controls.Primitives.PopupAnimation.Fade
            };

            Action renderCard = null;
            Action renderList = null;

            renderCard = () =>
            {
                if (!canBookmark) { renderList(); return; }
                var curBm = Store.Bookmarks.FirstOrDefault(b => string.Equals(b.Url, _activeTab.Url, StringComparison.OrdinalIgnoreCase));
                if (curBm == null)
                {
                    curBm = new BookmarkItem
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        Title = _activeTab.DisplayTitle,
                        Url = _activeTab.Url,
                        DateIso = DateTime.UtcNow.ToString("o")
                    };
                    Store.Bookmarks.Insert(0, curBm);
                    Store.SaveBookmarks();
                    if (Store.Prefs.SyncEnabled) FolderSync.PushToSyncFolder();
                    RefreshBookmarksBar();
                    UpdateBookmarkDoorIcon();
                }

                var panel = new StackPanel { Margin = new Thickness(14) };
                panel.Children.Add(new TextBlock
                {
                    Text = "Bookmarked",
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Palette.Ink,
                    Margin = new Thickness(0, 0, 0, 12)
                });

                var nameRow = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
                var lbl = new TextBlock
                {
                    Text = "Name",
                    Width = 44,
                    FontSize = 11.5,
                    Foreground = Palette.Muted,
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(lbl, Dock.Left);
                nameRow.Children.Add(lbl);

                var nameBox = new TextBox
                {
                    Text = curBm.Title ?? "",
                    Height = 26,
                    FontSize = 12.5,
                    Background = Palette.Wash,
                    Foreground = Palette.Ink,
                    CaretBrush = Palette.Ink,
                    BorderThickness = new Thickness(0),
                    Padding = new Thickness(8, 4, 8, 4),
                    VerticalContentAlignment = VerticalAlignment.Center
                };
                var nameWrap = new Border { CornerRadius = new CornerRadius(8), Background = Palette.Wash, ClipToBounds = true, Child = nameBox };
                var capBm = curBm;
                nameBox.TextChanged += (s, e) =>
                {
                    capBm.Title = nameBox.Text;
                    Store.SaveBookmarks();
                    RefreshBookmarksBar();
                };
                nameBox.KeyDown += (s, e) =>
                {
                    if (e.Key == Key.Enter || e.Key == Key.Escape) { popup.IsOpen = false; e.Handled = true; }
                };
                nameRow.Children.Add(nameWrap);
                panel.Children.Add(nameRow);

                var btnsDock = new DockPanel();
                var rmBtn = new Border
                {
                    Padding = new Thickness(6, 4, 6, 4),
                    CornerRadius = new CornerRadius(6),
                    Background = Brushes.Transparent,
                    Cursor = Cursors.Hand,
                    Child = new TextBlock { Text = "Remove", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(229, 72, 77)) }
                };
                rmBtn.MouseEnter += (s, e) => rmBtn.Background = Palette.Hover;
                rmBtn.MouseLeave += (s, e) => rmBtn.Background = Brushes.Transparent;
                rmBtn.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    Store.Bookmarks.Remove(capBm);
                    Store.SaveBookmarks();
                    RefreshBookmarksBar();
                    UpdateBookmarkDoorIcon();
                    popup.IsOpen = false;
                };
                DockPanel.SetDock(rmBtn, Dock.Left);
                btnsDock.Children.Add(rmBtn);

                var doneBtn = new Border
                {
                    Padding = new Thickness(14, 5, 14, 5),
                    CornerRadius = new CornerRadius(999),
                    Background = Palette.Ink,
                    Cursor = Cursors.Hand,
                    Child = new TextBlock { Text = "Done", FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Palette.Ground }
                };
                doneBtn.MouseLeftButtonUp += (s, e) => { e.Handled = true; popup.IsOpen = false; };
                DockPanel.SetDock(doneBtn, Dock.Right);
                btnsDock.Children.Add(doneBtn);
                btnsDock.Children.Add(new Grid());
                panel.Children.Add(btnsDock);

                cardHost.Child = panel;
                FocusPopupControl(nameBox, true);
            };

            renderList = () =>
            {
                var outer = new StackPanel();
                if (Store.Bookmarks.Count == 0)
                {
                    outer.Children.Add(new TextBlock
                    {
                        Text = "No bookmarks yet",
                        FontSize = 12.5,
                        Foreground = Palette.Muted,
                        Margin = new Thickness(14, 14, 14, 14)
                    });
                }
                else
                {
                    var scroll = new ScrollViewer
                    {
                        MaxHeight = 360,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
                    };
                    var rowsStack = new StackPanel { Margin = new Thickness(6) };
                    foreach (var bm in Store.Bookmarks.ToList())
                    {
                        var cap = bm;
                        var row = new Border
                        {
                            Height = 27,
                            CornerRadius = new CornerRadius(8),
                            Padding = new Thickness(10, 0, 10, 0),
                            Margin = new Thickness(0, 0.5, 0, 0.5),
                            Background = Brushes.Transparent,
                            Cursor = Cursors.Hand,
                            ToolTip = cap.Url
                        };
                        var rowDock = new DockPanel();
                        string letter = string.IsNullOrEmpty(cap.Title) ? "•" : cap.Title.Substring(0, 1).ToUpperInvariant();
                        var mark = new Border
                        {
                            Width = 15, Height = 15, CornerRadius = new CornerRadius(3.3),
                            Background = Palette.InkMarkBg, Margin = new Thickness(0, 0, 8, 0),
                            VerticalAlignment = VerticalAlignment.Center,
                            Child = new TextBlock { Text = letter, FontSize = 8.4, FontWeight = FontWeights.Medium, Foreground = Palette.Muted, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                        };
                        DockPanel.SetDock(mark, Dock.Left);
                        rowDock.Children.Add(mark);
                        rowDock.Children.Add(new TextBlock
                        {
                            Text = string.IsNullOrWhiteSpace(cap.Title) ? Address.DisplayHost(cap.Url) : cap.Title,
                            FontSize = 12.5,
                            Foreground = Palette.Ink,
                            VerticalAlignment = VerticalAlignment.Center,
                            TextTrimming = TextTrimming.CharacterEllipsis
                        });
                        row.Child = rowDock;
                        row.MouseEnter += (s, e) => row.Background = Palette.Wash;
                        row.MouseLeave += (s, e) => row.Background = Brushes.Transparent;
                        row.MouseDown += (s, e) =>
                        {
                            if (e.ChangedButton == MouseButton.Middle)
                            {
                                e.Handled = true;
                                popup.IsOpen = false;
                                CreateAndSelectTab(cap.Url, false, false, null, _activeTab, true);
                            }
                        };
                        row.MouseLeftButtonUp += (s, e) =>
                        {
                            e.Handled = true;
                            popup.IsOpen = false;
                            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) CreateAndSelectTab(cap.Url, false);
                            else if (_activeTab != null) _activeTab.Navigate(cap.Url);
                        };
                        row.MouseRightButtonUp += (s, e) =>
                        {
                            e.Handled = true;
                            StackPanel ms;
                            var cm = CreateThemedPopupMenu(null, System.Windows.Controls.Primitives.PlacementMode.MousePoint, out ms);
                            AddPopupMenuItem(cm, ms, "Open", "", () => { popup.IsOpen = false; if (_activeTab != null) _activeTab.Navigate(cap.Url); });
                            AddPopupMenuItem(cm, ms, "Open in New Tab", "", () => { popup.IsOpen = false; CreateAndSelectTab(cap.Url, false); });
                            AddPopupSeparator(ms);
                            AddPopupMenuItem(cm, ms, "Rename…", "", () =>
                            {
                                string n = PromptForText("Rename Bookmark", "Bookmark name:", cap.Title);
                                if (n != null) { cap.Title = n.Trim(); Store.SaveBookmarks(); RefreshBookmarksBar(); renderList(); }
                            });
                            AddPopupMenuItem(cm, ms, "Remove", "", () =>
                            {
                                Store.Bookmarks.Remove(cap); Store.SaveBookmarks(); RefreshBookmarksBar(); UpdateBookmarkDoorIcon(); renderList();
                            });
                            cm.IsOpen = true;
                        };
                        rowsStack.Children.Add(row);
                    }
                    scroll.Content = rowsStack;
                    outer.Children.Add(scroll);
                }

                outer.Children.Add(new Border { Height = 1, Background = Palette.Hairline });

                var foot = new StackPanel { Margin = new Thickness(6) };
                var addRow = new Border
                {
                    Height = 27,
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 0, 10, 0),
                    Background = Brushes.Transparent,
                    Opacity = canBookmark ? 1.0 : 0.4,
                    Cursor = canBookmark ? Cursors.Hand : Cursors.Arrow
                };
                var addStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                addStack.Children.Add(new Border
                {
                    Width = 14, Height = 14, Margin = new Thickness(0, 0, 8, 0),
                    Child = existing != null
                        ? VectorIcons.DrawFilled(VectorIcons.BookmarkPath, Palette.Ink, 12)
                        : VectorIcons.Draw(VectorIcons.BookmarkPath, Palette.Muted, 12, 1.45)
                });
                addStack.Children.Add(new TextBlock
                {
                    Text = existing != null ? "Edit This Bookmark…" : "Add This Page",
                    FontSize = 12.5,
                    Foreground = Palette.Ink,
                    VerticalAlignment = VerticalAlignment.Center
                });
                addRow.Child = addStack;
                if (canBookmark)
                {
                    addRow.MouseEnter += (s, e) => addRow.Background = Palette.Wash;
                    addRow.MouseLeave += (s, e) => addRow.Background = Brushes.Transparent;
                    addRow.MouseLeftButtonUp += (s, e) => { e.Handled = true; renderCard(); };
                }
                foot.Children.Add(addRow);

                var importRow = new Border
                {
                    Height = 27,
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 0, 10, 0),
                    Background = Brushes.Transparent,
                    Cursor = Cursors.Hand
                };
                importRow.Child = new TextBlock { Text = "Import Bookmarks…", FontSize = 12, Foreground = Palette.Muted, VerticalAlignment = VerticalAlignment.Center };
                importRow.MouseEnter += (s, e) => importRow.Background = Palette.Wash;
                importRow.MouseLeave += (s, e) => importRow.Background = Brushes.Transparent;
                importRow.MouseLeftButtonUp += (s, e) => { e.Handled = true; popup.IsOpen = false; ShowImportDrawer(); };
                foot.Children.Add(importRow);

                outer.Children.Add(foot);
                cardHost.Child = outer;
            };

            if (openCardDirectly && canBookmark) renderCard();
            else renderList();
            popup.IsOpen = true;
        }

        private void UpdateAlwaysAddressLine()
        {
            if (_alwaysAddressInput == null) return;
            if (!_alwaysAddressInput.IsKeyboardFocused)
            {
                string shown = (_activeTab != null && !string.IsNullOrEmpty(_activeTab.Url) && _activeTab.Url != "about:blank")
                    ? Address.ShownAddress(_activeTab.Url)
                    : "Search or enter address";
                _alwaysAddressInput.Text = shown;
                _alwaysAddressInput.Foreground = (_activeTab == null || string.IsNullOrEmpty(_activeTab.Url) || _activeTab.Url == "about:blank")
                    ? Palette.FrameFaint : Palette.FrameMuted;
            }
            if (_alwaysAddressSiteBtn != null)
            {
                bool isWeb = _activeTab != null && !string.IsNullOrEmpty(_activeTab.Url) &&
                    (_activeTab.Url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                     _activeTab.Url.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
                _alwaysAddressSiteBtn.Visibility = isWeb ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void CloseSiteCard()
        {
            if (_siteCardPopup != null)
            {
                _siteCardPopup.IsOpen = false;
                _siteCardPopup = null;
            }
        }

        // Exact 1:1 Windows port of driceroland/Search SiteCard.swift (floats over WebView2 via WPF Popup)
        private void ShowSiteCard(BrowserTab tab, UIElement anchor, bool keepOpenForInlineEdit)
        {
            if (tab == null) return;
            CloseSiteCard();

            string url = tab.Url ?? "";
            string host = Address.DisplayHost(url);
            bool isHttp = url.StartsWith("http://", StringComparison.OrdinalIgnoreCase);
            bool isHttps = url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            bool isWeb = isHttp || isHttps;
            bool isLocal = isHttp && Address.IsLocalHost(host);
            bool isSecure = isHttps || isLocal;
            string siteTitle = !string.IsNullOrEmpty(host) ? host : (url.StartsWith("file://", StringComparison.OrdinalIgnoreCase) ? "File" : "Search");

            var popup = new System.Windows.Controls.Primitives.Popup
            {
                AllowsTransparency = true,
                StaysOpen = keepOpenForInlineEdit,
                Placement = anchor != null
                    ? System.Windows.Controls.Primitives.PlacementMode.Bottom
                    : System.Windows.Controls.Primitives.PlacementMode.MousePoint,
                PlacementTarget = anchor,
                VerticalOffset = anchor != null ? 6 : 0,
                HorizontalOffset = anchor != null ? -4 : 0
            };
            _siteCardPopup = popup;

            Action finishAndClose = () =>
            {
                CloseSiteCard();
                if (!string.IsNullOrEmpty(_editingTabId))
                {
                    _editingTabId = null;
                    RefreshTabRows();
                }
            };

            var stack = new StackPanel { Orientation = Orientation.Vertical };

            // 1. Site header
            stack.Children.Add(new TextBlock
            {
                Text = siteTitle,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Palette.Ink,
                Margin = new Thickness(12, 6, 12, 4),
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 240
            });

            // 2. Connection security row (click to expand deeper security info, matching SiteCard.swift)
            if (isWeb)
            {
                var detailPanel = new Border
                {
                    Background = Palette.FrameHover,
                    CornerRadius = new CornerRadius(7),
                    Margin = new Thickness(8, 2, 8, 6),
                    Padding = new Thickness(9, 7, 9, 7),
                    Visibility = Visibility.Collapsed
                };
                var detailStack = new StackPanel();
                detailStack.Children.Add(new TextBlock
                {
                    Text = isSecure
                        ? (isLocal ? "Local server on this PC." : "Your connection to " + siteTitle + " is encrypted with HTTPS.")
                        : "This page arrived over plain HTTP. Anyone on the network can read or alter it.",
                    FontSize = 11,
                    Foreground = Palette.MenuSecondary,
                    TextWrapping = TextWrapping.Wrap,
                    MaxWidth = 220
                });
                detailPanel.Child = detailStack;

                var secRow = new Border
                {
                    Height = 28,
                    CornerRadius = new CornerRadius(6),
                    Margin = new Thickness(4, 0, 4, 0),
                    Padding = new Thickness(8, 0, 8, 0),
                    Background = Brushes.Transparent,
                    Cursor = Cursors.Hand
                };
                var secDock = new DockPanel();
                var secChev = new TextBlock { Text = "›", FontSize = 13, Foreground = Palette.MenuSecondary, VerticalAlignment = VerticalAlignment.Center };
                DockPanel.SetDock(secChev, Dock.Right);
                secDock.Children.Add(secChev);
                var secLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                secLeft.Children.Add(new Border
                {
                    Width = 7, Height = 7, CornerRadius = new CornerRadius(3.5),
                    Background = isSecure ? Palette.Safe : Palette.Unsafe,
                    Margin = new Thickness(0, 0, 8, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
                secLeft.Children.Add(new TextBlock
                {
                    Text = isSecure ? "Connection is secure" : "Connection is not secure",
                    FontSize = 12,
                    Foreground = isSecure ? Palette.Ink : Palette.Unsafe,
                    VerticalAlignment = VerticalAlignment.Center
                });
                secDock.Children.Add(secLeft);
                secRow.Child = secDock;
                secRow.MouseEnter += (s, e) => secRow.Background = Palette.MenuHot;
                secRow.MouseLeave += (s, e) => secRow.Background = Brushes.Transparent;
                secRow.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    bool show = detailPanel.Visibility != Visibility.Visible;
                    detailPanel.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                    secChev.Text = show ? "⌄" : "›";
                };
                stack.Children.Add(secRow);
                stack.Children.Add(detailPanel);
            }

            // 3. Copy Address (+ Copy Clean Link when trackers present)
            AddSiteCardActionRow(stack, "Copy Address", "Ctrl+Shift+C", () =>
            {
                SafeSetClipboardText(url);
                finishAndClose();
            });
            string cleanUrl = CleanLink.Clean(url, true);
            if (isWeb && !string.Equals(cleanUrl, url, StringComparison.Ordinal))
            {
                AddSiteCardActionRow(stack, "Copy Clean Link", "", () =>
                {
                    SafeSetClipboardText(cleanUrl);
                    finishAndClose();
                });
            }

            AddPopupSeparator(stack);

            // 4. Print
            AddSiteCardActionRow(stack, "Print…", "Ctrl+P", async () =>
            {
                finishAndClose();
                if (tab.WebView != null && tab.IsWebViewInitialized && tab.WebView.CoreWebView2 != null)
                {
                    try { await tab.WebView.CoreWebView2.ExecuteScriptAsync("window.print()"); } catch { }
                }
            });

            // 5. Zoom stepper (Zoom   [ - ]  100%  [ + ])
            if (tab.WebView != null && tab.IsWebViewInitialized)
            {
                var zoomRow = new DockPanel
                {
                    Height = 30,
                    Margin = new Thickness(12, 0, 8, 0)
                };
                var zoomControls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                var zoomPctText = new TextBlock
                {
                    Text = Math.Round(tab.WebView.ZoomFactor * 100).ToString() + "%",
                    FontSize = 12,
                    Foreground = Palette.MenuSecondary,
                    Width = 42,
                    TextAlignment = TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Cursor = Cursors.Hand,
                    ToolTip = "Reset to Actual Size"
                };
                zoomPctText.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    tab.WebView.ZoomFactor = Store.Prefs.DefaultZoomPercent / 100.0;
                    zoomPctText.Text = Math.Round(tab.WebView.ZoomFactor * 100).ToString() + "%";
                };
                var zoomOutBtn = CreateSiteCardStepButton(VectorIcons.MinusSmallPath, "Zoom Out", () =>
                {
                    tab.WebView.ZoomFactor = Math.Max(0.25, Math.Round((tab.WebView.ZoomFactor - 0.1) * 100) / 100.0);
                    zoomPctText.Text = Math.Round(tab.WebView.ZoomFactor * 100).ToString() + "%";
                });
                var zoomInBtn = CreateSiteCardStepButton(VectorIcons.PlusPath, "Zoom In", () =>
                {
                    tab.WebView.ZoomFactor = Math.Min(3.0, Math.Round((tab.WebView.ZoomFactor + 0.1) * 100) / 100.0);
                    zoomPctText.Text = Math.Round(tab.WebView.ZoomFactor * 100).ToString() + "%";
                });
                zoomControls.Children.Add(zoomOutBtn);
                zoomControls.Children.Add(zoomPctText);
                zoomControls.Children.Add(zoomInBtn);
                DockPanel.SetDock(zoomControls, Dock.Right);
                zoomRow.Children.Add(zoomControls);
                zoomRow.Children.Add(new TextBlock
                {
                    Text = "Zoom",
                    FontSize = 12,
                    Foreground = Palette.Ink,
                    VerticalAlignment = VerticalAlignment.Center
                });
                stack.Children.Add(zoomRow);
            }

            // 6. Per-site toggle switches (Blocker, Dusk, Mute Sound, Keep This Site Awake)
            if (isWeb && !tab.IsPrivate && Store.Prefs.ShieldEnabled && !string.IsNullOrEmpty(host))
            {
                bool blocking = !Shield.IsPaused(host);
                AddSiteCardToggleRow(stack, "Block Ads and Trackers", blocking, next =>
                {
                    Shield.TogglePause(host);
                    if (tab.WebView != null && tab.IsWebViewInitialized && tab.WebView.CoreWebView2 != null)
                        tab.WebView.CoreWebView2.Reload();
                });
            }
            if (isWeb && Palette.IsDark && Store.Prefs.DuskEnabled && !string.IsNullOrEmpty(host))
            {
                bool duskOn = !PageFeatures.IsDuskDisabledForSite(host);
                AddSiteCardToggleRow(stack, "Darken This Site", duskOn, async next =>
                {
                    PageFeatures.ToggleDuskForSite(host);
                    await tab.ApplySiteStyleSheetsAsync();
                });
            }
            if (isWeb)
            {
                AddSiteCardToggleRow(stack, "Mute Tab Sound", tab.IsMuted, next =>
                {
                    tab.IsMuted = next;
                    if (tab.WebView != null && tab.IsWebViewInitialized && tab.WebView.CoreWebView2 != null)
                        tab.WebView.CoreWebView2.IsMuted = tab.IsMuted;
                    RefreshTabRows();
                    UpdateMediaPlayerCard();
                });
            }
            if (isWeb)
            {
                AddSiteCardToggleRow(stack, "Keep This Site Awake", tab.KeepAwake, next =>
                {
                    tab.KeepAwake = next;
                    RefreshTabRows();
                    SaveCurrentSession();
                });
            }

            if (isWeb)
            {
                AddPopupSeparator(stack);
                AddSiteCardActionRow(stack, "Hide Elements…", "Ctrl+Shift+H", async () =>
                {
                    finishAndClose();
                    if (tab == _activeTab) await ToggleVeilPickingAsync();
                });
                AddSiteCardActionRow(stack, "Edit Site Style…", "", () =>
                {
                    finishAndClose();
                    ShowSiteStylesDrawer();
                });
            }

            var card = new Border
            {
                MinWidth = 252,
                Background = Palette.MenuBg,
                BorderBrush = Palette.MenuBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(0, 6, 0, 6),
                Margin = new Thickness(10, 4, 14, 14),
                Effect = new DropShadowEffect { BlurRadius = 22, ShadowDepth = 6, Opacity = 0.28, Color = Colors.Black },
                Child = stack
            };
            popup.Child = card;
            popup.Closed += (s, e) =>
            {
                if (_siteCardPopup == popup) _siteCardPopup = null;
            };
            popup.IsOpen = true;
        }

        private void AddSiteCardActionRow(StackPanel stack, string title, string shortcut, Action onClick)
        {
            var row = new Border
            {
                Height = 28,
                CornerRadius = new CornerRadius(6),
                Margin = new Thickness(4, 0, 4, 0),
                Padding = new Thickness(8, 0, 8, 0),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand
            };
            var dock = new DockPanel();
            if (!string.IsNullOrEmpty(shortcut))
            {
                var keyTxt = new TextBlock
                {
                    Text = shortcut,
                    FontSize = 11,
                    Foreground = Palette.MenuSecondary,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(16, 0, 0, 0)
                };
                DockPanel.SetDock(keyTxt, Dock.Right);
                dock.Children.Add(keyTxt);
            }
            dock.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 12,
                Foreground = Palette.Ink,
                VerticalAlignment = VerticalAlignment.Center
            });
            row.Child = dock;
            row.MouseEnter += (s, e) => row.Background = Palette.MenuHot;
            row.MouseLeave += (s, e) => row.Background = Brushes.Transparent;
            row.MouseLeftButtonUp += (s, e) => { e.Handled = true; onClick(); };
            stack.Children.Add(row);
        }

        private Border CreateSiteCardStepButton(string pathData, string tooltip, Action onClick)
        {
            var b = new Border
            {
                Width = 22,
                Height = 22,
                CornerRadius = new CornerRadius(6),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                ToolTip = tooltip,
                Child = VectorIcons.Draw(pathData, Palette.Ink, 10, 1.55)
            };
            b.MouseEnter += (s, e) => b.Background = Palette.MenuHot;
            b.MouseLeave += (s, e) => b.Background = Brushes.Transparent;
            b.MouseLeftButtonUp += (s, e) => { e.Handled = true; onClick(); };
            return b;
        }

        private void AddSiteCardToggleRow(StackPanel stack, string label, bool initialState, Action<bool> onToggle)
        {
            bool state = initialState;
            var row = new Border
            {
                Height = 30,
                CornerRadius = new CornerRadius(6),
                Margin = new Thickness(4, 0, 4, 0),
                Padding = new Thickness(8, 0, 8, 0),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand
            };
            var dock = new DockPanel();
            var knob = new Border
            {
                Width = 12,
                Height = 12,
                CornerRadius = new CornerRadius(6),
                Background = Palette.Ground,
                HorizontalAlignment = state ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            var track = new Border
            {
                Width = 28,
                Height = 16,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(2),
                Background = state ? Palette.Ink : Palette.Faint,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(16, 0, 0, 0),
                Child = knob
            };
            DockPanel.SetDock(track, Dock.Right);
            dock.Children.Add(track);
            dock.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 12,
                Foreground = Palette.Ink,
                VerticalAlignment = VerticalAlignment.Center
            });
            row.Child = dock;
            row.MouseEnter += (s, e) => row.Background = Palette.MenuHot;
            row.MouseLeave += (s, e) => row.Background = Brushes.Transparent;
            row.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                state = !state;
                track.Background = state ? Palette.Ink : Palette.Faint;
                knob.HorizontalAlignment = state ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                onToggle(state);
            };
            stack.Children.Add(row);
        }

        private void RefreshBookmarksBar()
        {
            if (_bookmarksBarStack == null) return;
            _bookmarksBarStack.Children.Clear();
            if (Store.Bookmarks.Count == 0)
            {
                _bookmarksBarStack.Children.Add(new TextBlock
                {
                    Text = "No bookmarks yet: Ctrl+Shift+B keeps the page you're on",
                    FontSize = 11.5,
                    Foreground = Palette.Muted,
                    VerticalAlignment = VerticalAlignment.Center
                });
                return;
            }
            foreach (var bm in Store.Bookmarks.Take(18).ToList())
            {
                var cap = bm;
                string letter = string.IsNullOrEmpty(cap.Title) ? "•" : cap.Title.Substring(0, 1).ToUpperInvariant();
                var rowStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                rowStack.Children.Add(new Border
                {
                    Width = 13, Height = 13, CornerRadius = new CornerRadius(3),
                    Background = Palette.InkMarkBg, Margin = new Thickness(0, 0, 6, 0),
                    Child = new TextBlock { Text = letter, FontSize = 8, FontWeight = FontWeights.SemiBold, Foreground = Palette.Muted, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                });
                rowStack.Children.Add(new TextBlock
                {
                    Text = cap.Title,
                    MaxWidth = 150,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    FontSize = 12,
                    Foreground = Palette.Ink,
                    VerticalAlignment = VerticalAlignment.Center
                });
                var btn = new Border
                {
                    Height = 22,
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(7, 0, 7, 0),
                    Margin = new Thickness(0, 0, 4, 0),
                    Background = Brushes.Transparent,
                    Cursor = Cursors.Hand,
                    ToolTip = cap.Title + "\n" + cap.Url,
                    Child = rowStack
                };
                btn.MouseEnter += (s, e) => btn.Background = Palette.Hover;
                btn.MouseLeave += (s, e) => btn.Background = Brushes.Transparent;
                btn.MouseDown += (s, e) =>
                {
                    if (e.ChangedButton == MouseButton.Middle)
                    {
                        e.Handled = true;
                        CreateAndSelectTab(cap.Url, false, false, null, _activeTab, true);
                    }
                };
                btn.MouseLeftButtonUp += (s, e) =>
                {
                    if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) CreateAndSelectTab(cap.Url, false);
                    else if (_activeTab != null) _activeTab.Navigate(cap.Url);
                };
                _bookmarksBarStack.Children.Add(btn);
            }
        }

        private void ToggleBookmarkCurrentPage(bool openDrawer = true)
        {
            if (_activeTab == null || string.IsNullOrWhiteSpace(_activeTab.Url) || _activeTab.Url == "about:blank" || _activeTab.Url.StartsWith("find://")) return;
            var existing = Store.Bookmarks.FirstOrDefault(b => string.Equals(b.Url, _activeTab.Url, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                Store.Bookmarks.Remove(existing);
            }
            else
            {
                Store.Bookmarks.Insert(0, new BookmarkItem
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Title = _activeTab.DisplayTitle,
                    Url = _activeTab.Url,
                    DateIso = DateTime.UtcNow.ToString("o")
                });
            }
            Store.SaveBookmarks();
            if (Store.Prefs.SyncEnabled) FolderSync.PushToSyncFolder();
            RefreshBookmarksBar();
            UpdateBookmarkDoorIcon();
            if (openDrawer) ShowBookmarksDrawer();
        }

        // BENCH SERVER COMMAND HANDLER (Bench.swift parity for CLI & AI agents)
        public async Task<string> ExecuteBenchCommandAsync(string cmdLine)
        {
            return await await Dispatcher.InvokeAsync(async () =>
            {
                string[] parts = cmdLine.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) return "ERROR: empty command";
                string verb = parts[0].ToLowerInvariant();
                string arg = parts.Length > 1 ? parts[1].Trim() : "";

                if (verb == "open" || verb == "newtab")
                {
                    string u = string.IsNullOrEmpty(arg) ? "https://example.com" : arg;
                    if (u.StartsWith("find://settings", StringComparison.OrdinalIgnoreCase))
                    {
                        string sec = u.Length > "find://settings/".Length ? u.Substring("find://settings/".Length) : "general";
                        OpenOrSelectSettingsTab(sec);
                    }
                    else if (u.StartsWith("find://history", StringComparison.OrdinalIgnoreCase))
                    {
                        OpenOrSelectHistoryTab();
                    }
                    else
                    {
                        var tab = new BrowserTab(u, Address.DisplayHost(u), false, false, Store.Prefs.ActiveSpaceId);
                        AttachTabEvents(tab);
                        _allTabs.Add(tab);
                        await SelectTabAsync(tab);
                        RefreshTabRows();
                    }
                }
                else if (verb == "go")
                {
                    if (_activeTab != null && !string.IsNullOrEmpty(arg))
                    {
                        _activeTab.Navigate(arg);
                    }
                }
                else if (verb == "eval")
                {
                    if (_activeTab != null && _activeTab.IsWebViewInitialized && _activeTab.WebView != null && !string.IsNullOrEmpty(arg))
                    {
                        return await _activeTab.WebView.CoreWebView2.ExecuteScriptAsync(arg);
                    }
                    return "ERROR: not initialized";
                }
                else if (verb == "probe")
                {
                    return "tabs=" + _allTabs.Count + " active=" + (_activeTab != null ? _activeTab.Url : "none") + " split=" + _isSplitView + " shieldBlocked=" + Shield.BlockedCountTotal;
                }
                else if (verb == "text")
                {
                    if (_activeTab != null && _activeTab.IsWebViewInitialized && _activeTab.WebView != null)
                    {
                        string res = await _activeTab.WebView.CoreWebView2.ExecuteScriptAsync("document.body ? document.body.innerText : ''");
                        return res;
                    }
                    return "";
                }
                else if (verb == "close" && arg == "all")
                {
                    while (_allTabs.Count > 1) CloseTab(_allTabs[_allTabs.Count - 1]);
                    return "OK";
                }
                return "OK: " + verb;
            });
        }

        // DRAWERS: Settings, Shield, Dusk, SiteStyles, Importer, Curtain, Bookmarks, History, Vault, Extensions, Downloads
        private void ShowMenuDrawer()
        {
            _drawerTitle.Text = "Find — Controls & Settings";
            _drawerContent.Children.Clear();
            SetDrawerVisible(true);

            // Quick Actions row
            var quickPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };
            quickPanel.Children.Add(CreatePillActionButton("📖 Reading Mode (Ctrl+Shift+R)", async () => { SetDrawerVisible(false); await ToggleReadingModeAsync(); }));
            quickPanel.Children.Add(CreatePillActionButton("🪄 Hide Element (Ctrl+Shift+H)", async () => { SetDrawerVisible(false); await ToggleVeilPickingAsync(); }));
            quickPanel.Children.Add(CreatePillActionButton("🌙 Dusk Site Dark Mode (Ctrl+Shift+D)", async () =>
            {
                if (_activeTab != null)
                {
                    PageFeatures.ToggleDuskForSite(Address.DisplayHost(_activeTab.Url));
                    await _activeTab.ApplySiteStyleSheetsAsync();
                }
                SetDrawerVisible(false);
            }));
            quickPanel.Children.Add(CreatePillActionButton("🌐 Translate Page", async () => { SetDrawerVisible(false); await ToggleTranslatePageAsync(); }));
            quickPanel.Children.Add(CreatePillActionButton("🎨 Custom Site CSS", () => ShowSiteStylesDrawer()));
            quickPanel.Children.Add(CreatePillActionButton("📺 Float Video PiP (Ctrl+Shift+P)", async () => { SetDrawerVisible(false); await TogglePictureInPictureAsync(); }));
            quickPanel.Children.Add(CreatePillActionButton("🔗 Copy Clean Link (Ctrl+Shift+C)", () =>
            {
                if (_activeTab != null) SafeSetClipboardText(CleanLink.Clean(_activeTab.Url));
                SetDrawerVisible(false);
            }));
            quickPanel.Children.Add(CreatePillActionButton("◫ Split View (Alt+Ctrl+N)", () => { SetDrawerVisible(false); ToggleSplitView(); }));
            quickPanel.Children.Add(CreatePillActionButton("🕶 Private Tab (Ctrl+Shift+N)", () => { SetDrawerVisible(false); CreateAndSelectTab("about:blank", true, true); }));
            _drawerContent.Children.Add(quickPanel);

            // Navigation to dedicated panels
            var panelsRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 16) };
            panelsRow.Children.Add(CreatePillActionButton("★ Bookmarks (" + Store.Bookmarks.Count + ")", () => ShowBookmarksDrawer()));
            panelsRow.Children.Add(CreatePillActionButton("🕘 History (" + Store.History.Count + ")", () => ShowHistoryDrawer()));
            panelsRow.Children.Add(CreatePillActionButton("🔑 Passwords Vault (" + Store.Logins.Count + ")", () => ShowVaultDrawer()));
            panelsRow.Children.Add(CreatePillActionButton("🧩 Chrome Extensions (" + Store.Extensions.Count + ")", () => ShowExtensionsDrawer()));
            panelsRow.Children.Add(CreatePillActionButton("🙈 Hidden Clutter", () => ShowHiddenElementsDrawer()));
            panelsRow.Children.Add(CreatePillActionButton("📥 1-Click Browser Import", () => ShowImportDrawer()));
            panelsRow.Children.Add(CreatePillActionButton("⬇ Downloads (" + Downloads.Count + ")", () => ShowDownloadsDrawer()));
            _drawerContent.Children.Add(panelsRow);

            // Shield Ad & Tracker Blocker section
            string currentHost = _activeTab != null ? Address.DisplayHost(_activeTab.Url) : "";
            bool pausedHere = Shield.IsPaused(currentHost);
            AddSectionHeader("Shield — Network Ad & Tracker Blocker");
            AddSettingRow(
                "Block third-party ads, trackers & YouTube ads (" + Shield.BlockedCountTotal + " blocked this session)",
                Store.Prefs.ShieldEnabled ? "Enabled" : "Disabled",
                () =>
                {
                    Store.Prefs.ShieldEnabled = !Store.Prefs.ShieldEnabled;
                    Store.SavePrefs();
                    ShowMenuDrawer();
                });

            if (!string.IsNullOrEmpty(currentHost))
            {
                AddSettingRow(
                    "Shield on " + currentHost,
                    pausedHere ? "Paused on this site" : "Active on this site",
                    () =>
                    {
                        Shield.TogglePause(currentHost);
                        if (_activeTab != null && _activeTab.WebView != null && _activeTab.IsWebViewInitialized)
                            _activeTab.WebView.CoreWebView2.Reload();
                        ShowMenuDrawer();
                    });
            }

            // Appearance, Dusk & Layout section
            AddSectionHeader("Look, Dusk & Layout");
            AddSettingRow("Appearance (Light, Dark, System)", Store.Prefs.Appearance, () =>
            {
                string cur = Store.Prefs.Appearance;
                Store.Prefs.Appearance = cur == "System" ? "Light" : (cur == "Light" ? "Dark" : "System");
                Store.SavePrefs();
                ApplyLayoutPreferences();
                ShowMenuDrawer();
            });
            AddSettingRow("Dusk — Automatic Dark Mode for light websites (Ctrl+Shift+D per site)", Store.Prefs.DuskEnabled ? "Enabled" : "Disabled", () =>
            {
                Store.Prefs.DuskEnabled = !Store.Prefs.DuskEnabled;
                Store.SavePrefs();
                ApplyLayoutPreferences();
                ShowMenuDrawer();
            });
            AddSettingRow("Link Peek on Shift+Click & External Pinned Links", Store.Prefs.PeekEnabled ? "Enabled" : "Disabled", () =>
            {
                Store.Prefs.PeekEnabled = !Store.Prefs.PeekEnabled;
                Store.Prefs.PinsOpenExternalInPeek = Store.Prefs.PeekEnabled;
                Store.SavePrefs();
                ShowMenuDrawer();
            });
            AddSettingRow("Tab Bar Position (Ctrl+Shift+S)", Store.Prefs.TabLayout == "Top" ? "Across the Top" : "Down the Left", () =>
            {
                Store.Prefs.TabLayout = Store.Prefs.TabLayout == "Top" ? "Left" : "Top";
                Store.SavePrefs();
                ApplyLayoutPreferences();
                ShowMenuDrawer();
            });
            AddSettingRow("Blank Tab Wall Theme", Store.Prefs.BlankWallTheme, () =>
            {
                string[] walls = new[] { "Clean", "Dusk Gradient", "Warm Paper", "Forest Mist" };
                int idx = Array.IndexOf(walls, Store.Prefs.BlankWallTheme);
                Store.Prefs.BlankWallTheme = walls[(idx + 1) % walls.Length];
                Store.SavePrefs();
                if (_activeTab != null && _activeTab.Url == "about:blank") _activeTab.RenderBlankWall();
                ShowMenuDrawer();
            });
            AddSettingRow("Search Engine", Store.Prefs.SearchEngineName, () =>
            {
                if (Store.Prefs.SearchEngineName == "DuckDuckGo")
                {
                    Store.Prefs.SearchEngineName = "Google";
                    Store.Prefs.SearchEngineUrl = "https://www.google.com/search?q=";
                }
                else if (Store.Prefs.SearchEngineName == "Google")
                {
                    Store.Prefs.SearchEngineName = "Brave Search";
                    Store.Prefs.SearchEngineUrl = "https://search.brave.com/search?q=";
                }
                else
                {
                    Store.Prefs.SearchEngineName = "DuckDuckGo";
                    Store.Prefs.SearchEngineUrl = "https://duckduckgo.com/?q=";
                }
                Store.SavePrefs();
                ShowMenuDrawer();
            });

            // Memory, Sync & Default Browser section
            int awakeCount = _allTabs.Count(t => !t.IsSleeping);
            long memMb = Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024);
            AddSectionHeader("Default Browser, Mac/PC Folder Sync & Memory (" + awakeCount + " of " + _allTabs.Count + " tabs awake · App shell " + memMb + " MB)");
            bool isDef = DefaultBrowserRegistrar.IsDefaultBrowser();
            AddSettingRow(
                "Default Web Browser in Windows 11 (http, https, .html, .svg, .webp)",
                isDef ? "✓ Find is your Default Browser" : "Make Find Default Browser →",
                () =>
                {
                    DefaultBrowserRegistrar.OpenWindowsDefaultAppsSettings();
                });

            string syncPath = string.IsNullOrWhiteSpace(Store.Prefs.SyncFolderPath) ? "Off (Click to choose OneDrive / Dropbox / iCloud folder)" : Store.Prefs.SyncFolderPath;
            AddSettingRow(
                "Find Sync Folder (Syncs Spaces, Pins & Bookmarks across devices)",
                syncPath,
                () =>
                {
                    using (var fbd = new System.Windows.Forms.FolderBrowserDialog())
                    {
                        fbd.Description = "Choose a shared folder (e.g. inside OneDrive, Dropbox, or iCloud Drive) to sync Spaces, Pins, and Bookmarks across your computers:";
                        if (fbd.ShowDialog() == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                        {
                            Store.Prefs.SyncFolderPath = fbd.SelectedPath;
                            Store.SavePrefs();
                            FolderSync.InitializeWatcher(() => Dispatcher.InvokeAsync(() =>
                            {
                                RefreshSpaceHeader();
                                RefreshTabRows();
                            }));
                            ShowMenuDrawer();
                        }
                    }
                });

            AddSettingRow("Protect saved Passwords in Vault with Windows Security / Windows Hello", Store.Prefs.WindowsHelloForVault ? "Enabled" : "Disabled", () =>
            {
                Store.Prefs.WindowsHelloForVault = !Store.Prefs.WindowsHelloForVault;
                Store.SavePrefs();
                ShowMenuDrawer();
            });
            AddSettingRow("Auto-sleep inactive background tabs after", Store.Prefs.AutoSleepMinutes + " minutes", () =>
            {
                int[] choices = new[] { 5, 15, 30, 60 };
                int idx = Array.IndexOf(choices, Store.Prefs.AutoSleepMinutes);
                Store.Prefs.AutoSleepMinutes = choices[(idx + 1) % choices.Length];
                Store.SavePrefs();
                ShowMenuDrawer();
            });
            AddSettingRow("Sleep all background tabs right now", "Free RAM", () =>
            {
                foreach (var t in _allTabs)
                {
                    if (t != _activeTab && t != _splitLeftTab && t != _splitRightTab && !t.KeepAwake)
                        t.PutToSleep();
                }
                RefreshTabRows();
                ShowMenuDrawer();
            });
            AddSettingRow("Let scripts & coding agents drive Search (./bench pipe)", Store.Prefs.BenchServerEnabled ? "Listening on \\\\.\\pipe\\search-bench" : "Off", () =>
            {
                Store.Prefs.BenchServerEnabled = !Store.Prefs.BenchServerEnabled;
                Store.SavePrefs();
                if (Store.Prefs.BenchServerEnabled) BenchServer.Start(this);
                else BenchServer.Stop();
                ShowMenuDrawer();
            });
        }

        private void ShowSiteStylesDrawer()
        {
            string host = _activeTab != null ? Address.DisplayHost(_activeTab.Url) : "";
            _drawerTitle.Text = "Site Styles — Custom CSS Boost" + (string.IsNullOrEmpty(host) ? "" : " for " + host);
            _drawerContent.Children.Clear();
            SetDrawerVisible(true);

            if (string.IsNullOrEmpty(host))
            {
                _drawerContent.Children.Add(CreateMutedNote("Open any website first to write custom CSS for it."));
                return;
            }

            _drawerContent.Children.Add(CreateMutedNote("Write custom CSS rules for " + host + ". Applied live as you type and injected before the first frame on every future visit:"));
            var cssBox = new TextBox
            {
                Text = PageFeatures.GetSiteStyleCss(host),
                AcceptsReturn = true,
                Height = 180,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 12.5,
                Padding = new Thickness(10),
                Background = Palette.Ground,
                Foreground = Palette.Ink,
                CaretBrush = Palette.Ink,
                BorderBrush = Palette.Hairline,
                BorderThickness = new Thickness(1),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            cssBox.TextChanged += async (s, e) =>
            {
                PageFeatures.SetSiteStyleCss(host, cssBox.Text);
                if (_activeTab != null) await _activeTab.ApplySiteStyleSheetsAsync();
            };
            _drawerContent.Children.Add(cssBox);

            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
            row.Children.Add(CreatePillActionButton("Clear Site CSS", async () =>
            {
                cssBox.Text = "";
                PageFeatures.SetSiteStyleCss(host, "");
                if (_activeTab != null) await _activeTab.ApplySiteStyleSheetsAsync();
            }));
            row.Children.Add(CreatePillActionButton("← Back to Settings", () => ShowMenuDrawer()));
            _drawerContent.Children.Add(row);
        }

        private void ShowImportDrawer()
        {
            _drawerTitle.Text = "Bring Your Bookmarks & Passwords into Search";
            _drawerContent.Children.Clear();
            SetDrawerVisible(true);

            var statusNote = CreateMutedNote("Import bookmarks directly from Chrome, Edge, Brave, Arc, or Opera in one click — nothing leaves your PC.");
            _drawerContent.Children.Add(statusNote);

            var btnRow = new WrapPanel { Margin = new Thickness(0, 8, 0, 14) };
            btnRow.Children.Add(CreatePillActionButton("📥 1-Click Import Bookmarks from Installed Browsers", () =>
            {
                var results = BrowserImporter.ImportFromInstalledBrowsers();
                if (results.Count == 0)
                {
                    statusNote.Text = "No new bookmarks found (or all bookmarks were already imported).";
                }
                else
                {
                    statusNote.Text = "Imported: " + string.Join(", ", results.Select(r => r.BookmarksImported + " bookmarks from " + r.BrowserName)) + "!";
                }
            }));

            btnRow.Children.Add(CreatePillActionButton("🔑 Import Passwords from CSV File...", () =>
            {
                var dlg = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = "CSV Password Export (*.csv)|*.csv|All Files (*.*)|*.*",
                    Title = "Select Exported Passwords CSV (Chrome / Edge / Brave / 1Password / Bitwarden)"
                };
                if (dlg.ShowDialog() == true)
                {
                    int count = BrowserImporter.ImportPasswordsFromCsv(dlg.FileName);
                    statusNote.Text = "Encrypted & imported " + count + " logins into Windows DPAPI Vault!";
                }
            }));
            btnRow.Children.Add(CreatePillActionButton("← Back to Settings", () => ShowMenuDrawer()));
            _drawerContent.Children.Add(btnRow);
        }

        private void ShowBookmarksDrawer()
        {
            _drawerTitle.Text = "Bookmarks (Ctrl+Shift+B to bookmark current page)";
            _drawerContent.Children.Clear();
            SetDrawerVisible(true);

            var topBar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            topBar.Children.Add(CreatePillActionButton("+ Bookmark Current Page", () => ToggleBookmarkCurrentPage()));
            topBar.Children.Add(CreatePillActionButton("📥 Import from Chrome / Edge / Brave", () => ShowImportDrawer()));
            topBar.Children.Add(CreatePillActionButton("← Back", () => ShowMenuDrawer()));
            _drawerContent.Children.Add(topBar);

            if (Store.Bookmarks.Count == 0)
            {
                _drawerContent.Children.Add(CreateMutedNote("No bookmarks yet. Press Ctrl+Shift+B on any page or click Import above."));
                return;
            }

            foreach (var bm in Store.Bookmarks.ToList())
            {
                var captured = bm;
                AddListRow(bm.Title, bm.Url, "Open", () =>
                {
                    SetDrawerVisible(false);
                    if (_activeTab != null) _activeTab.Navigate(captured.Url);
                }, "Remove", () =>
                {
                    Store.Bookmarks.Remove(captured);
                    Store.SaveBookmarks();
                    ShowBookmarksDrawer();
                });
            }
        }

        private void ShowHistoryDrawer()
        {
            _drawerTitle.Text = "History (Local only — never leaves your PC)";
            _drawerContent.Children.Clear();
            SetDrawerVisible(true);

            var topBar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            topBar.Children.Add(CreatePillActionButton("Clear All History", () =>
            {
                Store.History.Clear();
                Store.SaveHistory();
                ShowHistoryDrawer();
            }));
            topBar.Children.Add(CreatePillActionButton("← Back to Settings", () => ShowMenuDrawer()));
            _drawerContent.Children.Add(topBar);

            if (Store.History.Count == 0)
            {
                _drawerContent.Children.Add(CreateMutedNote("Your browsing history is empty."));
                return;
            }

            foreach (var h in Store.History.Take(100))
            {
                var captured = h;
                AddListRow(h.Title, h.Url, "Open", () =>
                {
                    SetDrawerVisible(false);
                    if (_activeTab != null) _activeTab.Navigate(captured.Url);
                });
            }
        }

        private void ShowHiddenElementsDrawer()
        {
            string host = _activeTab != null ? Address.DisplayHost(_activeTab.Url) : "";
            _drawerTitle.Text = "Curtain — Hidden Clutter" + (string.IsNullOrEmpty(host) ? "" : " on " + host);
            _drawerContent.Children.Clear();
            SetDrawerVisible(true);

            var topBar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            topBar.Children.Add(CreatePillActionButton("🪄 Point & Hide Element on Page (Ctrl+Shift+H)", async () =>
            {
                SetDrawerVisible(false);
                await ToggleVeilPickingAsync();
            }));
            if (!string.IsNullOrEmpty(host) && PageFeatures.GetVeils(host).Count > 0)
            {
                topBar.Children.Add(CreatePillActionButton("Restore All on " + host, async () =>
                {
                    PageFeatures.RestoreAllVeils(host);
                    if (_activeTab != null) await _activeTab.ApplySiteStyleSheetsAsync();
                    ShowHiddenElementsDrawer();
                }));
            }
            topBar.Children.Add(CreatePillActionButton("← Back", () => ShowMenuDrawer()));
            _drawerContent.Children.Add(topBar);

            var veils = PageFeatures.GetVeils(host);
            if (veils.Count == 0)
            {
                _drawerContent.Children.Add(CreateMutedNote("Nothing hidden on this site yet. Press Ctrl+Shift+H and click any cookie banner, overlay, or sidebar to vanish it permanently."));
                return;
            }

            foreach (var v in veils.ToList())
            {
                var captured = v;
                AddListRow(v.Label, v.Selector + (string.IsNullOrEmpty(v.Note) ? "" : "  (" + v.Note + ")"), "Restore", async () =>
                {
                    PageFeatures.RemoveVeil(host, captured.Selector);
                    if (_activeTab != null) await _activeTab.ApplySiteStyleSheetsAsync();
                    ShowHiddenElementsDrawer();
                });
            }
        }

        private void FocusDrawerInput(Control ctrl)
        {
            if (ctrl == null) return;
            try
            {
                var src = PresentationSource.FromVisual(ctrl) as System.Windows.Interop.HwndSource;
                if (src != null && src.Handle != IntPtr.Zero) SetFocus(src.Handle);
            }
            catch { }
            ctrl.Focus();
            Keyboard.Focus(ctrl);
        }

        private void CopySecretWithAutoClear(string secret)
        {
            if (string.IsNullOrEmpty(secret)) return;
            SafeSetClipboardText(secret);
            string copiedSecret = secret;
            var clearTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            clearTimer.Tick += (ts, te) =>
            {
                clearTimer.Stop();
                try
                {
                    if (Clipboard.ContainsText() && Clipboard.GetText() == copiedSecret)
                        Clipboard.Clear();
                }
                catch { }
            };
            clearTimer.Start();
        }

        private void ShowSetupWizard()
        {
            _drawerTitle.Text = "Setup";
            _drawerContent.Children.Clear();
            SetDrawerVisible(true);

            // Header: small fancy cursive "welcome to" above bold "A Simpler Browser"
            var hero = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 18) };
            hero.Children.Add(new TextBlock
            {
                Text = "welcome to",
                FontFamily = new FontFamily("Segoe Script, Georgia, Serif"),
                FontStyle = FontStyles.Italic,
                FontSize = 15,
                Foreground = Palette.Muted,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            hero.Children.Add(new TextBlock
            {
                Text = "A Simpler Browser",
                FontSize = 24,
                FontWeight = FontWeights.Bold,
                Foreground = Palette.Ink,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 4)
            });
            hero.Children.Add(new TextBlock
            {
                Text = "Tailor Search in a few clicks — optional, change anytime in Settings.",
                FontSize = 12,
                Foreground = Palette.Muted,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            _drawerContent.Children.Add(hero);

            // 1. Appearance
            AddSectionHeader("1. APPEARANCE & WINDOW BUTTONS");
            var appRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            foreach (string mode in new[] { "Light", "Dark", "System" })
            {
                string m = mode;
                string lbl = (Store.Prefs.Appearance == m ? "✓ " : "") + m;
                appRow.Children.Add(CreatePillActionButton(lbl, () =>
                {
                    Store.Prefs.Appearance = m;
                    Store.SavePrefs();
                    ApplyLayoutPreferences();
                    ShowSetupWizard();
                }));
            }
            foreach (var wb in new[] { Tuple.Create("TrafficLights", "Traffic lights (Left)"), Tuple.Create("Inline", "Windows (Right)") })
            {
                var cap = wb;
                bool active = (Store.Prefs.WindowButtonsStyle ?? "TrafficLights") == cap.Item1;
                appRow.Children.Add(CreatePillActionButton((active ? "✓ " : "") + cap.Item2, () =>
                {
                    Store.Prefs.WindowButtonsStyle = cap.Item1;
                    Store.SavePrefs();
                    ApplyCaptionButtonStyle();
                    ShowSetupWizard();
                }));
            }
            _drawerContent.Children.Add(appRow);

            // 2. Tab Layout & Search Engine
            AddSectionHeader("2. TAB LAYOUT & SEARCH ENGINE");
            var layRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            foreach (string lay in new[] { "Left", "Right", "Top", "IconsOnly" })
            {
                string l = lay;
                bool active = string.Equals(Store.Prefs.TabLayout, l, StringComparison.OrdinalIgnoreCase);
                layRow.Children.Add(CreatePillActionButton((active ? "✓ " : "") + (l == "IconsOnly" ? "Icons only" : l), () =>
                {
                    Store.Prefs.TabLayout = l;
                    Store.SavePrefs();
                    ApplyLayoutPreferences();
                    ShowSetupWizard();
                }));
            }
            var engines = new[]
            {
                Tuple.Create("Google", "https://www.google.com/search?q="),
                Tuple.Create("DuckDuckGo", "https://duckduckgo.com/?q="),
                Tuple.Create("Bing", "https://www.bing.com/search?q="),
                Tuple.Create("Perplexity", "https://www.perplexity.ai/search?q="),
                Tuple.Create("Kagi", "https://kagi.com/search?q=")
            };
            foreach (var eng in engines)
            {
                var cap = eng;
                bool active = string.Equals(Store.Prefs.SearchEngineName, cap.Item1, StringComparison.OrdinalIgnoreCase);
                layRow.Children.Add(CreatePillActionButton((active ? "✓ " : "") + cap.Item1, () =>
                {
                    Store.Prefs.SearchEngineName = cap.Item1;
                    Store.Prefs.SearchEngineUrl = cap.Item2;
                    Store.SavePrefs();
                    ShowSetupWizard();
                }));
            }
            _drawerContent.Children.Add(layRow);

            // 3. Import from another browser
            AddSectionHeader("3. BRING YOUR BOOKMARKS FROM ANOTHER BROWSER");
            var importStatus = CreateMutedNote("Supports Arc, Ardia, Opera GX, Google Chrome, Microsoft Edge, Zen, and Firefox.");
            var importRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 6) };
            importRow.Children.Add(CreatePillActionButton("Import from Installed Browsers", () =>
            {
                var list = BrowserImporter.ImportFromInstalledBrowsers();
                if (list.Count == 0)
                    importStatus.Text = "No new bookmarks found in installed browser profiles.";
                else
                    importStatus.Text = "Imported: " + string.Join(", ", list.Select(x => x.BrowserName + " (" + x.BookmarksImported + ")"));
            }));
            _drawerContent.Children.Add(importRow);
            _drawerContent.Children.Add(importStatus);

            // Footer: Skip / Done
            var footRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            footRow.Children.Add(CreateQuietButton("Skip for now", "Close setup", () =>
            {
                Store.Prefs.SetupCompleted = true;
                Store.SavePrefs();
                SetDrawerVisible(false);
            }));
            footRow.Children.Add(CreatePillActionButton("Start Browsing", () =>
            {
                Store.Prefs.SetupCompleted = true;
                Store.SavePrefs();
                SetDrawerVisible(false);
            }));
            _drawerContent.Children.Add(footRow);
        }

        private void ShowVaultDrawer()
        {
            _drawerTitle.Text = "Vault — Encrypted Local Passwords (DPAPI)";
            _drawerContent.Children.Clear();
            SetDrawerVisible(true);

            var addBox = new Border
            {
                Background = Palette.Wash,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 14)
            };
            var addStack = new StackPanel();
            addStack.Children.Add(new TextBlock
            {
                Text = "Save an Account to Windows Encrypted Vault (Offered automatically under password fields on the site)",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Palette.Ink,
                Margin = new Thickness(0, 0, 0, 8)
            });

            var fieldsGrid = new Grid();
            fieldsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fieldsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fieldsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fieldsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            string rawUrl = _activeTab != null ? (_activeTab.Url ?? "") : "";
            string defaultHost = (rawUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || rawUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                ? Address.DisplayHost(rawUrl)
                : "";
            var hostBox = CreateDrawerTextBox(string.IsNullOrEmpty(defaultHost) ? "example.com" : defaultHost);
            var userBox = CreateDrawerTextBox("username@email.com");
            var passBox = new PasswordBox
            {
                Height = 32,
                Padding = new Thickness(8, 5, 8, 5),
                Margin = new Thickness(0, 0, 8, 0),
                Background = Palette.Ground,
                Foreground = Palette.Ink,
                BorderBrush = Palette.Hairline,
                BorderThickness = new Thickness(1),
                CaretBrush = Palette.Ink,
                FontSize = 13,
                ToolTip = "Password (masked)"
            };
            hostBox.PreviewMouseDown += (s, e) => FocusDrawerInput(hostBox);
            userBox.PreviewMouseDown += (s, e) => FocusDrawerInput(userBox);
            passBox.PreviewMouseDown += (s, e) => FocusDrawerInput(passBox);

            Grid.SetColumn(hostBox, 0);
            Grid.SetColumn(userBox, 1);
            Grid.SetColumn(passBox, 2);
            fieldsGrid.Children.Add(hostBox);
            fieldsGrid.Children.Add(userBox);
            fieldsGrid.Children.Add(passBox);

            var saveBtn = CreatePillActionButton("Save", async () =>
            {
                string h = (hostBox.Text ?? "").Trim();
                string u = (userBox.Text ?? "").Trim();
                string pw = passBox.Password ?? "";
                if (string.IsNullOrWhiteSpace(h) || string.IsNullOrWhiteSpace(u) || string.IsNullOrWhiteSpace(pw))
                    return;
                Store.SavePassword(h, u, pw);
                passBox.Clear();
                if (_activeTab != null) await _activeTab.ApplySiteStyleSheetsAsync();
                ShowVaultDrawer();
                foreach (var bt in _allTabs)
                {
                    if (bt.Url != null && bt.Url.StartsWith("find://settings", StringComparison.OrdinalIgnoreCase) && bt.IsWebViewInitialized)
                        bt.RenderSettingsTab("passwords");
                }
            });
            Grid.SetColumn(saveBtn, 3);
            fieldsGrid.Children.Add(saveBtn);
            addStack.Children.Add(fieldsGrid);
            addBox.Child = addStack;
            _drawerContent.Children.Add(addBox);

            Dispatcher.BeginInvoke(new Action(() => FocusDrawerInput(hostBox)), System.Windows.Threading.DispatcherPriority.Input);

            if (Store.Logins.Count == 0)
            {
                _drawerContent.Children.Add(CreateMutedNote("No saved passwords yet. Passwords are encrypted with your Windows user account (CryptProtectData) so only you can read them."));
                return;
            }

            foreach (var login in Store.Logins.ToList())
            {
                var cap = login;
                AddListRow(login.Host + "  —  " + login.User, "Encrypted with Windows DPAPI · Protected by Windows Security", "Verify & Fill / Copy", async () =>
                {
                    if (Store.Prefs.WindowsHelloForVault && !WindowsHelloVerifier.VerifyUser(this))
                        return;
                    string dec = Store.DecryptPassword(cap);
                    if (!string.IsNullOrEmpty(dec))
                    {
                        CopySecretWithAutoClear(dec);
                        await FillSavedLoginAsync(cap);
                        SetDrawerVisible(false);
                    }
                }, "Delete", () =>
                {
                    if (Store.Prefs.WindowsHelloForVault && !WindowsHelloVerifier.VerifyUser(this, "Verify your identity to delete a saved password."))
                        return;
                    Store.Logins.Remove(cap);
                    Store.SaveVault();
                    ShowVaultDrawer();
                    foreach (var bt in _allTabs)
                    {
                        if (bt.Url != null && bt.Url.StartsWith("find://settings", StringComparison.OrdinalIgnoreCase) && bt.IsWebViewInitialized)
                            bt.RenderSettingsTab("passwords");
                    }
                });
            }
        }

        private void ShowExtensionsDrawer()
        {
            _drawerTitle.Text = "Chrome Extensions — without Chrome";
            _drawerContent.Children.Clear();
            SetDrawerVisible(true);

            var installBox = new Border
            {
                Background = Palette.Wash,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 14)
            };
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = "Paste a Chrome Web Store link, 32-letter extension ID, or local unpacked folder path (or browse the Chrome Web Store directly and click 'Add to Chrome'):",
                FontSize = 12.5,
                Foreground = Palette.Ink,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            });

            var inputDock = new DockPanel();
            var statusNote = CreateMutedNote("");
            var urlBox = CreateDrawerTextBox("https://chromewebstore.google.com/detail/...");

            var addBtn = CreatePillActionButton("Install Extension", async () =>
            {
                string raw = (urlBox.Text ?? "").Trim();
                if (string.IsNullOrEmpty(raw)) return;
                statusNote.Text = "Fetching & unpacking extension...";
                try
                {
                    ExtensionInfo info;
                    if (Directory.Exists(raw))
                        info = CrxInstaller.RegisterUnpackedFolder(raw);
                    else
                        info = await CrxInstaller.InstallFromWebStoreAsync(raw);

                    if (_activeTab != null && _activeTab.IsWebViewInitialized && _activeTab.WebView != null)
                    {
                        var method = _activeTab.WebView.CoreWebView2.Profile.GetType().GetMethod("AddBrowserExtensionAsync");
                        if (method != null)
                        {
                            dynamic task = method.Invoke(_activeTab.WebView.CoreWebView2.Profile, new object[] { info.FolderPath });
                            if (task != null) await task;
                        }
                    }
                    ShowExtensionsDrawer();
                }
                catch (Exception ex)
                {
                    statusNote.Text = "Error: " + ex.Message;
                }
            });
            DockPanel.SetDock(addBtn, Dock.Right);
            inputDock.Children.Add(addBtn);
            inputDock.Children.Add(urlBox);
            stack.Children.Add(inputDock);

            var browseStoreBtn = CreatePillActionButton("🌐 Open Chrome Web Store", () =>
            {
                SetDrawerVisible(false);
                if (_activeTab != null) _activeTab.Navigate("https://chromewebstore.google.com");
            });
            browseStoreBtn.Margin = new Thickness(0, 8, 0, 0);
            stack.Children.Add(browseStoreBtn);

            stack.Children.Add(statusNote);
            installBox.Child = stack;
            _drawerContent.Children.Add(installBox);

            if (Store.Extensions.Count == 0)
            {
                _drawerContent.Children.Add(CreateMutedNote("No extensions installed yet. Remember: ad-blocking (Shield), hiding clutter (Curtain), Dark Mode (Dusk), Reading Mode, Picture-in-Picture, and Passwords are already built in natively."));
                return;
            }

            foreach (var ext in Store.Extensions.ToList())
            {
                var cap = ext;
                AddListRow(ext.Name + "  (v" + ext.Version + ")", ext.Id + " · " + ext.FolderPath,
                    "Open Popup", () => OpenExtensionPopup(cap),
                    "Remove", async () =>
                    {
                        await UninstallExtensionAsync(cap, _activeTab);
                        ShowExtensionsDrawer();
                    });
            }
        }

        private static string FormatDownloadBytes(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            double kb = bytes / 1024.0;
            if (kb < 1024) return kb.ToString("0.0") + " KB";
            double mb = kb / 1024.0;
            if (mb < 1024) return mb.ToString("0.0") + " MB";
            return (mb / 1024.0).ToString("0.00") + " GB";
        }

        private static string FormatDownloadWhen(long ticksUtc)
        {
            if (ticksUtc <= 0) return "Just now";
            var dt = new DateTime(ticksUtc, DateTimeKind.Utc).ToLocalTime();
            var diff = DateTime.Now - dt;
            if (diff.TotalSeconds < 60) return "Just now";
            if (diff.TotalMinutes < 60) return ((int)diff.TotalMinutes) + "m ago";
            if (dt.Date == DateTime.Today) return dt.ToString("HH:mm");
            if (dt.Date == DateTime.Today.AddDays(-1)) return "Yesterday";
            return dt.ToString("MMM d");
        }

        private string GetEffectiveDownloadsFolder()
        {
            string dl = Store.Prefs != null ? Store.Prefs.DownloadsFolder : "";
            if (string.IsNullOrWhiteSpace(dl) || dl == "~\\Downloads")
                dl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (!Directory.Exists(dl))
                dl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            return dl;
        }

        private static string BuildDownloadsStructureSig()
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < Downloads.Count; i++)
            {
                var d = Downloads[i];
                sb.Append(d.Id).Append('|').Append(d.State).Append(';');
            }
            return sb.ToString();
        }

        private void SyncDownloadsDrawerLive()
        {
            string sig = BuildDownloadsStructureSig();
            if (sig != _lastDownloadsStructureSig)
            {
                RenderDownloadsDrawerContent();
                return;
            }
            UpdateActiveDownloadRowsInPlace();
        }

        private void UpdateActiveDownloadRowsInPlace()
        {
            bool reduce = Store.Prefs != null && Store.Prefs.ReduceAnimations;
            foreach (var kv in _activeDlRowRefs)
            {
                var r = kv.Value;
                var cap = r.Record;
                if (cap == null) continue;
                bool isActive = cap.State == "Downloading...";
                bool isPaused = cap.State == "Paused";
                bool isFailed = cap.State == "Interrupted" || cap.State == "Canceled";
                bool isIndet = isActive && cap.TotalBytes <= 0;

                double frac = cap.TotalBytes > 0 ? Math.Max(0.0, Math.Min(1.0, (double)cap.ReceivedBytes / cap.TotalBytes)) : 0.0;
                int pct = (int)Math.Round(frac * 100.0);
                string speedStr = isActive ? FormatDownloadSpeed(cap.SpeedBps) : "";
                string etaStr = isActive ? FormatDownloadEta(cap.EtaSeconds) : "";

                if (r.PercentText != null)
                {
                    if (isFailed) r.PercentText.Text = string.IsNullOrEmpty(cap.InterruptReason) ? "Failed" : cap.InterruptReason;
                    else if (isIndet) r.PercentText.Text = string.IsNullOrEmpty(speedStr) ? "Active" : speedStr;
                    else if (isPaused) r.PercentText.Text = cap.TotalBytes > 0 ? pct + "%" : "Paused";
                    else r.PercentText.Text = string.IsNullOrEmpty(speedStr) ? (pct + "%") : (speedStr + " · " + pct + "%");
                }

                if (r.MetaText != null)
                {
                    if (isFailed)
                        r.MetaText.Text = cap.ReceivedBytes > 0 ? FormatDownloadBytes(cap.ReceivedBytes) + " saved before stopping" : "Tap Retry to download again";
                    else if (cap.TotalBytes > 0)
                    {
                        string t = FormatDownloadBytes(cap.ReceivedBytes) + " of " + FormatDownloadBytes(cap.TotalBytes);
                        if (!string.IsNullOrEmpty(etaStr)) t += " · " + etaStr;
                        r.MetaText.Text = t;
                    }
                    else
                    {
                        r.MetaText.Text = FormatDownloadBytes(cap.ReceivedBytes) + " downloaded";
                    }
                }

                if (r.Track != null && r.ClipHost != null)
                {
                    double trackW = r.Track.ActualWidth > 24 ? r.Track.ActualWidth : 240.0;
                    if (isIndet)
                    {
                        r.ClipHost.Visibility = Visibility.Collapsed;
                        if (!r.IndeterminateRunning)
                        {
                            r.IndeterminateRunning = true;
                            r.WaveRunning = false;
                            StopWaveCruise(r.WaveTx, r.WaveScale);
                            StartIndetWave(r.IndetWaveHost, r.IndetWaveTx, r.IndetWaveCruiseTx, trackW);
                        }
                    }
                    else
                    {
                        r.ClipHost.Visibility = Visibility.Visible;
                        if (r.IndeterminateRunning)
                        {
                            r.IndeterminateRunning = false;
                            StopIndetWave(r.IndetWaveHost, r.IndetWaveTx, r.IndetWaveCruiseTx);
                        }
                        double targetW = Math.Max(isActive && frac > 0 ? 6 : 0, trackW * frac);
                        if (reduce)
                        {
                            r.ClipHost.BeginAnimation(FrameworkElement.WidthProperty, null);
                            r.ClipHost.Width = targetW;
                        }
                        else
                        {
                            r.ClipHost.BeginAnimation(FrameworkElement.WidthProperty, new DoubleAnimation(targetW, TimeSpan.FromMilliseconds(185))
                            {
                                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                            });
                        }
                        if (isActive)
                        {
                            if (r.WavePath != null) r.WavePath.Visibility = Visibility.Visible;
                            if (r.Fill != null) r.Fill.Visibility = Visibility.Collapsed;
                            if (!r.WaveRunning)
                            {
                                r.WaveRunning = true;
                                StartWaveCruise(r.WaveTx, r.WaveScale);
                            }
                        }
                        else
                        {
                            if (r.Fill != null) r.Fill.Visibility = Visibility.Visible;
                            if (r.WaveRunning)
                            {
                                r.WaveRunning = false;
                                StopWaveCruise(r.WaveTx, r.WaveScale);
                            }
                            if (r.WavePath != null) r.WavePath.Visibility = Visibility.Collapsed;
                        }
                    }
                }
            }
        }

        private void ShowDownloadsDrawer()
        {
            LoadDownloadsHistory();
            _isDownloadsDrawerOpen = true;
            _drawerTitle.Text = "Downloads";
            SetDrawerVisible(true);
            RenderDownloadsDrawerContent();
            EnsureDownloadPollTimer();
        }

        private void RenderDownloadsDrawerContent()
        {
            _drawerContent.Children.Clear();
            _activeDlRowRefs.Clear();
            _lastDownloadsStructureSig = BuildDownloadsStructureSig();

            var activeList = Downloads.Where(d => d.State == "Downloading..." || d.State == "Paused" || d.State == "Interrupted" || d.State == "Canceled").ToList();
            var completedList = Downloads.Where(d => d.State == "Completed").ToList();

            // Sleek header toolbar
            var topBar = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            var openFolderBtn = CreateQuietButton("Open Folder", "Open the Downloads folder in Explorer", () =>
            {
                try { Process.Start("explorer.exe", GetEffectiveDownloadsFolder()); } catch { }
            });
            DockPanel.SetDock(openFolderBtn, Dock.Left);
            topBar.Children.Add(openFolderBtn);

            if (completedList.Count > 0)
            {
                var clearBtn = CreateQuietButton("Clear finished", "Clearing the list leaves the files on disk", () =>
                {
                    Downloads.RemoveAll(d => d.State == "Completed" || d.State == "Canceled");
                    SaveDownloadsHistory();
                    RenderDownloadsDrawerContent();
                    UpdateFooterButtons();
                    UpdateDownloadLiveCard();
                });
                DockPanel.SetDock(clearBtn, Dock.Right);
                topBar.Children.Add(clearBtn);
            }

            if (activeList.Count > 0 || completedList.Count > 0)
            {
                string summary = activeList.Count > 0
                    ? (activeList.Count + " active · " + completedList.Count + " saved")
                    : (completedList.Count + (completedList.Count == 1 ? " file saved" : " files saved"));
                topBar.Children.Add(new TextBlock
                {
                    Text = summary,
                    FontSize = 11,
                    Foreground = Palette.Muted,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                });
            }
            _drawerContent.Children.Add(topBar);

            if (activeList.Count == 0 && completedList.Count == 0)
            {
                var emptyCard = new Border
                {
                    Background = Palette.FolderCardBg,
                    BorderBrush = Palette.FolderCardBorder,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(14),
                    Padding = new Thickness(20, 28, 20, 26),
                    Margin = new Thickness(0, 2, 0, 10)
                };
                var es = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                var badge = new Border
                {
                    Width = 40,
                    Height = 40,
                    CornerRadius = new CornerRadius(20),
                    Background = Palette.FrameWash,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 10),
                    Child = VectorIcons.Draw(VectorIcons.DownloadsPath, Palette.Muted, 18, 1.5)
                };
                es.Children.Add(badge);
                es.Children.Add(new TextBlock
                {
                    Text = "No downloads yet",
                    FontSize = 13.5,
                    FontWeight = FontWeights.Medium,
                    Foreground = Palette.Ink,
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                es.Children.Add(new TextBlock
                {
                    Text = "Files save to " + Path.GetFileName(GetEffectiveDownloadsFolder()),
                    FontSize = 11.5,
                    Foreground = Palette.Muted,
                    Margin = new Thickness(0, 4, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                emptyCard.Child = es;
                _drawerContent.Children.Add(emptyCard);
                return;
            }

            bool reduce = Store.Prefs != null && Store.Prefs.ReduceAnimations;

            // Section 1: ACTIVE / PAUSED / INTERRUPTED
            if (activeList.Count > 0)
            {
                AddSectionHeader("ACTIVE");
                var activeCard = new Border
                {
                    Background = Palette.FolderCardBg,
                    BorderBrush = Palette.FolderCardBorder,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(12),
                    ClipToBounds = true,
                    Margin = new Thickness(0, 0, 0, 12)
                };
                var activeStack = new StackPanel();
                for (int i = 0; i < activeList.Count; i++)
                {
                    if (i > 0)
                        activeStack.Children.Add(new Border { Height = 1, Background = Palette.Hairline, Opacity = 0.65 });

                    var cap = activeList[i];
                    bool isActive = cap.State == "Downloading...";
                    bool isPaused = cap.State == "Paused";
                    bool isFailed = cap.State == "Interrupted" || cap.State == "Canceled";
                    bool isIndet = isActive && cap.TotalBytes <= 0;

                    var row = new Grid { Margin = new Thickness(12, 11, 12, 11) };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                    // File-type tinted icon badge
                    Brush accent = isFailed ? Palette.Unsafe : (isPaused ? Palette.UpdateDot : GetDownloadTypeAccent(cap.FileName, Palette.IsDark));
                    string iconPath = isPaused ? VectorIcons.PausePath : (isFailed ? VectorIcons.AlertPath : VectorIcons.ArrowDownSmallPath);
                    var badge = new Border
                    {
                        Width = 32,
                        Height = 32,
                        CornerRadius = new CornerRadius(9),
                        Background = Palette.FrameWash,
                        BorderBrush = Palette.FolderCardBorder,
                        BorderThickness = new Thickness(1),
                        VerticalAlignment = VerticalAlignment.Top,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        Child = VectorIcons.Draw(iconPath, accent, 14, 1.6)
                    };
                    Grid.SetColumn(badge, 0);
                    row.Children.Add(badge);

                    var body = new StackPanel();

                    // Top row: filename + inline action icon buttons
                    var topLine = new DockPanel { LastChildFill = true };
                    var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
                    if ((isActive || isPaused) && cap.Operation != null)
                    {
                        actions.Children.Add(CreateMiniDownloadIconBtn(isPaused ? VectorIcons.PlayPath : VectorIcons.PausePath, isPaused ? "Resume" : "Pause", () =>
                        {
                            ToggleDownloadPause(cap);
                        }));
                        actions.Children.Add(CreateMiniDownloadIconBtn(VectorIcons.CloseSmallPath, "Cancel", () =>
                        {
                            CancelDownloadRecord(cap);
                        }));
                    }
                    else
                    {
                        if (!string.IsNullOrWhiteSpace(cap.SourceUrl))
                        {
                            actions.Children.Add(CreateMiniDownloadIconBtn(VectorIcons.ReloadPath, "Retry download", () =>
                            {
                                RetryDownloadRecord(cap);
                            }));
                        }
                        actions.Children.Add(CreateMiniDownloadIconBtn(VectorIcons.TrashPath, "Remove from list", () =>
                        {
                            Downloads.Remove(cap);
                            SaveDownloadsHistory();
                            RenderDownloadsDrawerContent();
                            UpdateFooterButtons();
                            UpdateDownloadLiveCard();
                        }));
                    }
                    DockPanel.SetDock(actions, Dock.Right);
                    topLine.Children.Add(actions);

                    topLine.Children.Add(new TextBlock
                    {
                        Text = string.IsNullOrEmpty(cap.FileName) ? "Download" : cap.FileName,
                        FontSize = 12.6,
                        FontWeight = FontWeights.Medium,
                        Foreground = Palette.Ink,
                        VerticalAlignment = VerticalAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });
                    body.Children.Add(topLine);

                    // Animated squiggly wave progress bar (matches Appearance UI color)
                    Brush rowBarBrush = isFailed ? Palette.Unsafe : (isPaused ? Palette.UpdateDot : GetUiAccentBrush());
                    var waveTx = new TranslateTransform(0, 0);
                    var waveScale = new ScaleTransform(1.0, isActive ? 1.0 : 0.0, 0, 6.0);
                    var waveTxGroup = new TransformGroup();
                    waveTxGroup.Children.Add(waveTx);
                    waveTxGroup.Children.Add(waveScale);

                    var wavePath = new System.Windows.Shapes.Path
                    {
                        Data = GetSquigglyWaveGeometry(),
                        Stroke = rowBarBrush,
                        StrokeThickness = 2.6,
                        StrokeStartLineCap = PenLineCap.Round,
                        StrokeEndLineCap = PenLineCap.Round,
                        StrokeLineJoin = PenLineJoin.Round,
                        IsHitTestVisible = false,
                        Visibility = isActive ? Visibility.Visible : Visibility.Collapsed,
                        RenderTransform = waveTxGroup
                    };
                    var fill = new Border
                    {
                        Height = 3.0,
                        CornerRadius = new CornerRadius(1.5),
                        Background = rowBarBrush,
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Stretch,
                        Visibility = isActive ? Visibility.Collapsed : Visibility.Visible
                    };
                    var clipGrid = new Grid { Height = 12, ClipToBounds = true };
                    clipGrid.Children.Add(fill);
                    clipGrid.Children.Add(new Canvas { Height = 12, Children = { wavePath } });
                    double initFrac = cap.TotalBytes > 0 ? Math.Max(0.0, Math.Min(1.0, (double)cap.ReceivedBytes / cap.TotalBytes)) : 0.0;
                    var clipHost = new Border
                    {
                        Height = 12,
                        Width = 240.0 * initFrac,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Center,
                        ClipToBounds = true,
                        Child = clipGrid
                    };

                    var indetCruiseTx = new TranslateTransform(0, 0);
                    var indetTx = new TranslateTransform(0, 0);
                    var indetPath = new System.Windows.Shapes.Path
                    {
                        Data = GetSquigglyWaveGeometry(),
                        Stroke = rowBarBrush,
                        StrokeThickness = 2.6,
                        StrokeStartLineCap = PenLineCap.Round,
                        StrokeEndLineCap = PenLineCap.Round,
                        StrokeLineJoin = PenLineJoin.Round,
                        IsHitTestVisible = false,
                        RenderTransform = indetCruiseTx
                    };
                    var indetHost = new Border
                    {
                        Width = 96,
                        Height = 12,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Center,
                        ClipToBounds = true,
                        Visibility = Visibility.Collapsed,
                        RenderTransform = indetTx,
                        Child = new Canvas { Height = 12, Children = { indetPath } }
                    };

                    var trackBg = new Border
                    {
                        Height = 2.4,
                        CornerRadius = new CornerRadius(1.2),
                        Background = Palette.Hairline,
                        VerticalAlignment = VerticalAlignment.Center,
                        Opacity = 0.72
                    };
                    var trackGrid = new Grid { Height = 12, ClipToBounds = true };
                    trackGrid.Children.Add(trackBg);
                    trackGrid.Children.Add(clipHost);
                    trackGrid.Children.Add(indetHost);
                    var track = new Border
                    {
                        Height = 12,
                        Background = Brushes.Transparent,
                        Margin = new Thickness(0, 6, 0, 4),
                        ClipToBounds = true,
                        Child = trackGrid
                    };
                    body.Children.Add(track);

                    // Bottom metadata row: bytes/ETA on left, speed/percent on right
                    var metaDock = new DockPanel { LastChildFill = true };
                    var pctText = new TextBlock
                    {
                        FontSize = 10.8,
                        FontWeight = FontWeights.Medium,
                        Foreground = isFailed ? Palette.Unsafe : Palette.Ink,
                        Opacity = isFailed ? 0.95 : 0.85,
                        Margin = new Thickness(8, 0, 0, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    var metaText = new TextBlock
                    {
                        FontSize = 10.8,
                        Foreground = Palette.Muted,
                        VerticalAlignment = VerticalAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    };
                    DockPanel.SetDock(pctText, Dock.Right);
                    metaDock.Children.Add(pctText);
                    metaDock.Children.Add(metaText);
                    body.Children.Add(metaDock);

                    var rRef = new DownloadRowRef
                    {
                        Record = cap,
                        Track = track,
                        ClipHost = clipHost,
                        Fill = fill,
                        WavePath = wavePath,
                        WaveTx = waveTx,
                        WaveScale = waveScale,
                        IndetWaveHost = indetHost,
                        IndetWaveTx = indetTx,
                        IndetWavePath = indetPath,
                        IndetWaveCruiseTx = indetCruiseTx,
                        PercentText = pctText,
                        MetaText = metaText
                    };
                    _activeDlRowRefs[cap.Id] = rRef;

                    if (isIndet)
                    {
                        rRef.IndeterminateRunning = true;
                        StartIndetWave(indetHost, indetTx, indetCruiseTx, 250);
                    }
                    else if (isActive)
                    {
                        rRef.WaveRunning = true;
                        StartWaveCruise(waveTx, waveScale);
                    }

                    Grid.SetColumn(body, 1);
                    row.Children.Add(body);
                    activeStack.Children.Add(row);
                }
                activeCard.Child = activeStack;
                _drawerContent.Children.Add(activeCard);
                UpdateActiveDownloadRowsInPlace();
            }

            // Section 2: RECENT / COMPLETED
            if (completedList.Count > 0)
            {
                AddSectionHeader("RECENT");
                var compCard = new Border
                {
                    Background = Palette.FolderCardBg,
                    BorderBrush = Palette.FolderCardBorder,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(12),
                    ClipToBounds = true,
                    Margin = new Thickness(0, 0, 0, 8)
                };
                var compStack = new StackPanel();
                for (int i = 0; i < completedList.Count; i++)
                {
                    if (i > 0)
                        compStack.Children.Add(new Border { Height = 1, Background = Palette.Hairline, Opacity = 0.65 });

                    var cap = completedList[i];
                    bool exists = !string.IsNullOrEmpty(cap.ResultPath) && File.Exists(cap.ResultPath);

                    var rowBorder = new Border
                    {
                        Background = Brushes.Transparent,
                        Padding = new Thickness(12, 9, 10, 9),
                        Cursor = exists ? Cursors.Hand : Cursors.Arrow
                    };

                    var dock = new DockPanel();
                    var hoverBtns = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        VerticalAlignment = VerticalAlignment.Center,
                        Opacity = 0.0
                    };
                    if (exists)
                    {
                        hoverBtns.Children.Add(CreateMiniDownloadIconBtn(VectorIcons.FolderPath, "Show in Explorer", () =>
                        {
                            try { Process.Start("explorer.exe", "/select,\"" + cap.ResultPath + "\""); } catch { }
                        }));
                    }
                    if (!string.IsNullOrWhiteSpace(cap.SourceUrl))
                    {
                        hoverBtns.Children.Add(CreateMiniDownloadIconBtn(VectorIcons.CopyLinkPath, "Copy download link", () =>
                        {
                            try
                            {
                                Clipboard.SetText(cap.SourceUrl);
                                ShowSpaceToast("Copied download link");
                            }
                            catch { }
                        }));
                    }
                    hoverBtns.Children.Add(CreateMiniDownloadIconBtn(VectorIcons.TrashPath, "Remove from list", () =>
                    {
                        Downloads.Remove(cap);
                        SaveDownloadsHistory();
                        RenderDownloadsDrawerContent();
                        UpdateFooterButtons();
                    }));
                    DockPanel.SetDock(hoverBtns, Dock.Right);
                    dock.Children.Add(hoverBtns);

                    var leftGrid = new Grid();
                    leftGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
                    leftGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                    var typeColor = GetDownloadTypeAccent(cap.FileName, Palette.IsDark);
                    var docBadge = new Border
                    {
                        Width = 32,
                        Height = 32,
                        CornerRadius = new CornerRadius(9),
                        Background = Palette.FrameWash,
                        BorderBrush = Palette.FolderCardBorder,
                        BorderThickness = new Thickness(1),
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        Opacity = exists ? 1.0 : 0.45,
                        Child = new TextBlock
                        {
                            Text = GetDownloadTypeBadgeLabel(cap.FileName),
                            FontSize = 8.4,
                            FontWeight = FontWeights.Bold,
                            Foreground = exists ? typeColor : Palette.Faint,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center
                        }
                    };
                    Grid.SetColumn(docBadge, 0);
                    leftGrid.Children.Add(docBadge);

                    var textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                    textStack.Children.Add(new TextBlock
                    {
                        Text = string.IsNullOrEmpty(cap.FileName) ? "File" : cap.FileName,
                        FontSize = 12.6,
                        FontWeight = FontWeights.Medium,
                        Foreground = exists ? Palette.Ink : Palette.Faint,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });
                    string sub = string.IsNullOrEmpty(cap.Host)
                        ? FormatDownloadWhen(cap.TimestampTicks)
                        : (cap.Host + " · " + FormatDownloadWhen(cap.TimestampTicks));
                    if (cap.TotalBytes > 0) sub += " · " + FormatDownloadBytes(cap.TotalBytes);
                    if (!exists) sub += " · Moved";
                    textStack.Children.Add(new TextBlock
                    {
                        Text = sub,
                        FontSize = 10.8,
                        Foreground = Palette.Muted,
                        Margin = new Thickness(0, 1, 0, 0),
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });
                    Grid.SetColumn(textStack, 1);
                    leftGrid.Children.Add(textStack);

                    dock.Children.Add(leftGrid);
                    rowBorder.Child = dock;

                    rowBorder.MouseEnter += (s, e) =>
                    {
                        rowBorder.Background = Palette.Hover;
                        if (reduce) hoverBtns.Opacity = 1.0;
                        else hoverBtns.BeginAnimation(OpacityProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(130)));
                    };
                    rowBorder.MouseLeave += (s, e) =>
                    {
                        rowBorder.Background = Brushes.Transparent;
                        if (reduce) hoverBtns.Opacity = 0.0;
                        else hoverBtns.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(130)));
                    };
                    if (exists)
                    {
                        rowBorder.MouseLeftButtonUp += (s, e) =>
                        {
                            try { Process.Start(new ProcessStartInfo(cap.ResultPath) { UseShellExecute = true }); } catch { }
                        };
                    }

                    compStack.Children.Add(rowBorder);
                }
                compCard.Child = compStack;
                _drawerContent.Children.Add(compCard);
            }

            _drawerContent.Children.Add(CreateMutedNote("Clearing the list leaves your saved files untouched."));
        }

        // UI Helpers
        private void AddSectionHeader(string title)
        {
            _drawerContent.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = Palette.Muted,
                Margin = new Thickness(2, 12, 0, 6)
            });
        }

        private void AddSettingRow(string label, string valueText, Action onToggle)
        {
            var border = new Border
            {
                Background = Palette.Wash,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 9, 12, 9),
                Margin = new Thickness(0, 3, 0, 3),
                Cursor = Cursors.Hand
            };
            var dock = new DockPanel();
            var val = new TextBlock
            {
                Text = valueText,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = Palette.Ink,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(val, Dock.Right);
            dock.Children.Add(val);

            var lbl = new TextBlock
            {
                Text = label,
                FontSize = 13,
                Foreground = Palette.Ink,
                VerticalAlignment = VerticalAlignment.Center
            };
            dock.Children.Add(lbl);
            border.Child = dock;
            border.MouseLeftButtonDown += (s, e) => onToggle();
            _drawerContent.Children.Add(border);
        }

        private void AddListRow(string title, string subtitle, string btn1Text, Action btn1Action, string btn2Text = null, Action btn2Action = null)
        {
            var border = new Border
            {
                Background = Palette.Wash,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 3, 0, 3)
            };
            var dock = new DockPanel();
            var btns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            btns.Children.Add(CreateQuietButton(btn1Text, btn1Text, btn1Action));
            if (!string.IsNullOrEmpty(btn2Text) && btn2Action != null)
                btns.Children.Add(CreateQuietButton(btn2Text, btn2Text, btn2Action));
            DockPanel.SetDock(btns, Dock.Right);
            dock.Children.Add(btns);

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 13,
                FontWeight = FontWeights.Medium,
                Foreground = Palette.Ink,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            stack.Children.Add(new TextBlock
            {
                Text = subtitle,
                FontSize = 11.5,
                Foreground = Palette.Muted,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            dock.Children.Add(stack);
            border.Child = dock;
            _drawerContent.Children.Add(border);
        }

        private TextBox CreateDrawerTextBox(string initialText)
        {
            return new TextBox
            {
                Text = initialText,
                FontSize = 12.5,
                Padding = new Thickness(8, 5, 8, 5),
                Margin = new Thickness(0, 0, 6, 0),
                Background = Palette.Ground,
                Foreground = Palette.Ink,
                CaretBrush = Palette.Ink,
                BorderBrush = Palette.Hairline,
                BorderThickness = new Thickness(1)
            };
        }

        private TextBlock CreateMutedNote(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 12.5,
                Foreground = Palette.Muted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(2, 6, 2, 6)
            };
        }

        private Border CreatePillActionButton(string text, Action onClick)
        {
            var b = new Border
            {
                Background = Palette.Wash,
                BorderBrush = Palette.Hairline,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 6, 6),
                Cursor = Cursors.Hand,
                Child = new TextBlock
                {
                    Text = text,
                    FontSize = 12.5,
                    FontWeight = FontWeights.Medium,
                    Foreground = Palette.Ink
                }
            };
            b.MouseEnter += (s, e) => b.Background = Palette.Hover;
            b.MouseLeave += (s, e) => b.Background = Palette.Wash;
            b.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                onClick();
            };
            return b;
        }

        private Border CreateQuietButton(string text, string tooltip, Action onClick)
        {
            var b = new Border
            {
                Background = Brushes.Transparent,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 5, 8, 5),
                Margin = new Thickness(2, 0, 2, 0),
                Cursor = Cursors.Hand,
                ToolTip = tooltip,
                Child = new TextBlock
                {
                    Text = text,
                    FontSize = 12,
                    Foreground = Palette.Muted,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            WindowChrome.SetIsHitTestVisibleInChrome(b, true);
            b.MouseEnter += (s, e) => b.Background = Palette.Hover;
            b.MouseLeave += (s, e) => b.Background = Brushes.Transparent;
            b.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                onClick();
            };
            return b;
        }

        private Border CreateCaptionButton(string pathData, string tooltip, bool isClose, Action onClick)
        {
            var b = new Border
            {
                Width = 28,
                Height = 28,
                CornerRadius = new CornerRadius(8),
                Background = Brushes.Transparent,
                Margin = new Thickness(2, 0, 0, 0),
                Cursor = Cursors.Hand,
                ToolTip = tooltip,
                Child = VectorIcons.Draw(pathData, Palette.FrameMuted, 12, 1.45)
            };
            WindowChrome.SetIsHitTestVisibleInChrome(b, true);
            b.MouseEnter += (s, e) =>
            {
                b.Background = isClose ? Palette.CloseHoverBg : Palette.FrameHover;
                string curPath = pathData;
                if (b == _maxBtn && WindowState == WindowState.Maximized) curPath = VectorIcons.WinRestorePath;
                b.Child = VectorIcons.Draw(curPath, isClose ? Palette.CloseHoverFg : Palette.InkHoverText, 12, 1.45);
            };
            b.MouseLeave += (s, e) =>
            {
                b.Background = Brushes.Transparent;
                string curPath = pathData;
                if (b == _maxBtn && WindowState == WindowState.Maximized) curPath = VectorIcons.WinRestorePath;
                b.Child = VectorIcons.Draw(curPath, Palette.FrameMuted, 12, 1.45);
            };
            b.MouseLeftButtonDown += (s, e) => { e.Handled = true; };
            b.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                onClick();
            };
            return b;
        }

        private Border CreateVectorIconButton(string pathData, string tooltip, Action onClick)
        {
            var b = new Border
            {
                Width = 26,
                Height = 26,
                CornerRadius = new CornerRadius(7),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 4, 0),
                Cursor = Cursors.Hand,
                ToolTip = tooltip,
                Child = VectorIcons.Draw(pathData, Palette.FrameMuted, 11, 1.45)
            };
            WindowChrome.SetIsHitTestVisibleInChrome(b, true);
            b.MouseEnter += (s, e) => b.Background = Palette.FrameHover;
            b.MouseLeave += (s, e) => b.Background = Brushes.Transparent;
            b.MouseLeftButtonDown += (s, e) => { e.Handled = true; };
            b.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                onClick();
            };
            return b;
        }

        private Border CreateIconButton(string icon, string tooltip, Action onClick)
        {
            var b = new Border
            {
                Width = 26,
                Height = 26,
                CornerRadius = new CornerRadius(6),
                Background = Brushes.Transparent,
                Margin = new Thickness(1, 0, 1, 0),
                Cursor = Cursors.Hand,
                ToolTip = tooltip,
                Child = new TextBlock
                {
                    Text = icon,
                    FontSize = 12.5,
                    Foreground = Palette.Muted,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            WindowChrome.SetIsHitTestVisibleInChrome(b, true);
            b.MouseEnter += (s, e) => b.Background = Palette.Hover;
            b.MouseLeave += (s, e) => b.Background = Brushes.Transparent;
            b.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                onClick();
            };
            return b;
        }
    }
}
