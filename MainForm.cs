using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Gamma_Pro.WinForms.Controls;
using Gamma_Pro.WinForms.Models;
using Gamma_Pro.WinForms.Services;

namespace Gamma_Pro.WinForms
{
    internal sealed class MainForm : Form
    {
        private const int SliderScale = 100;

        private const int WindowClientWidth = 610;
        private const int RootPaddingSize = 10;
        private const int PanelGap = 6;
        private const int ControlGap = 3;
        private const int CommandButtonDesignHeight = 23;
        private const int TrackBarHeight = 28;

        private const int TopRowHeight = 225;
        private const int MonitorRowHeight = 62;
        private const int ProfilesRowHeight = 104;
        private const int StatusRowHeight = 40;
        private const int FooterRowHeight = 34;

        private const string SaveShortcutText = "Ctrl+S";
        private const string NewShortcutText = "Ctrl+N";
        private const string DeleteShortcutText = "Delete";
        private const string ResetShortcutText = "Ctrl+Z";
        private const string HideShortcutText = "Ctrl+H";
        private const string ExitShortcutText = "Ctrl+Q";

        private static readonly Padding RootPadding = new Padding(RootPaddingSize);
        private static readonly Padding NoPadding = Padding.Empty;
        private static readonly Padding PanelBottomMargin = new Padding(0, 0, 0, PanelGap);
        private static readonly Padding NoMargin = Padding.Empty;

        private static readonly Padding GroupBoxContentPadding = new Padding(8, 6, 8, 6);
        private static readonly Padding ControlMargin = new Padding(ControlGap);
        private static readonly Padding ComboBoxVisualMargin = new Padding(ControlGap);
        private static readonly Padding RadioButtonMargin = new Padding(0, 0, 28, 0);
        private static readonly Padding StatusTextPadding = new Padding(10, 0, 10, 0);

        private static readonly Padding SingleRowGroupBoxContentPadding = new Padding(8, 3, 8, 6);
        private static readonly Padding TwoRowGroupBoxContentPadding = new Padding(8, 4, 8, 6);
        private static readonly Padding AdjustmentGroupBoxContentPadding = new Padding(8, 3, 8, 6);
        private static readonly Padding AdjustmentControlMargin = new Padding(3);
        private static readonly Padding PercentLabelMargin = new Padding(2, 0, 0, 4);
        private static readonly Padding AdjustmentTextBoxMargin = new Padding(0, 0, 0, 0);
        private static readonly Padding TrackBarVisualMargin = new Padding(0, 7, 0, 0);
        private static readonly Padding PreviewGroupBoxContentPadding = new Padding(8, 3, 8, 6);


        private static readonly Color WindowBackgroundColor = SystemColors.Control;
        private static readonly Color StatusOkColor = Color.FromArgb(221, 242, 220);
        private static readonly Color StatusErrorColor = Color.FromArgb(248, 222, 222);

        private readonly EventWaitHandle activationEvent;
        private readonly PortableConfigService portableConfigService;
        private readonly ProfileService profileService;
        private readonly MonitorService monitorService;
        private readonly GammaRampService gammaRampService;
        private readonly LocalizationService localizationService;
        private readonly ToolTip toolTip;
        private AppFooterShortcutMessageFilter appFooterShortcutMessageFilter;
        private Icon windowIcon;
        private Icon titleIcon;
        private Icon trayIconImage;

        private HotkeyManager hotkeyManager;
        private RegisteredWaitHandle activationRegistration;
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;

        private AppConfig appConfig;
        private IList<MonitorInfo> monitors;
        private MonitorInfo selectedMonitor;
        private Profile activeProfile;
        private GammaSettings currentSettings;
        private HotkeyBinding pendingHotkey;
        private bool pendingHotkeyDirty;
        private bool isUpdatingControls;
        private bool isRecordingHotkey;
        private Profile recordingProfile;
        private HotkeyBinding previousHotkeyBeforeRecording;
        private bool isExiting;
        private bool exitDefaultApplied;
        private string latestRawError;

        private GroupBox adjustmentGroupBox;
        private GroupBox channelsGroupBox;
        private GroupBox previewGroupBox;
        private GroupBox monitorGroupBox;
        private GroupBox profilesGroupBox;

        private Label gammaLabel;
        private Label brightnessLabel;
        private Label contrastLabel;
        private Label monitorLabel;
        private Label colorProfileLabel;
        private Label hotkeyLabel;
        private Label percentLabel;
        private Label statusLabel;
        private Panel statusPanel;

        private TrackBar gammaTrackBar;
        private TrackBar brightnessTrackBar;
        private TrackBar contrastTrackBar;
        private TextBox gammaTextBox;
        private TextBox brightnessTextBox;
        private TextBox contrastTextBox;

        private RadioButton linkedRadioButton;
        private RadioButton redRadioButton;
        private RadioButton greenRadioButton;
        private RadioButton blueRadioButton;

        private ComboBox monitorComboBox;
        private ComboBox profileComboBox;
        private ComboBox languageComboBox;

        private Button hotkeyButton;
        private Button saveButton;
        private Button saveAsButton;
        private Button deleteButton;
        private Button resetButton;
        private Button aboutButton;
        private Button hideButton;
        private Button exitButton;
        private LutPreviewControl lutPreviewControl;

        public MainForm(EventWaitHandle activationEvent)
        {
            this.activationEvent = activationEvent;
            portableConfigService = new PortableConfigService();
            monitorService = new MonitorService();
            gammaRampService = new GammaRampService();
            toolTip = new ToolTip();
            windowIcon = AppIcons.CreateAppIcon();
            titleIcon = AppIcons.CreateAppTitleIcon();
            trayIconImage = AppIcons.CreateTrayIcon();

            string configStatus;
            appConfig = portableConfigService.Load(out configStatus);
            localizationService = new LocalizationService(appConfig.Language);
            profileService = new ProfileService(portableConfigService, appConfig, localizationService);

            activeProfile = profileService.GetNormalProfile();
            currentSettings = GammaSettings.CreateDefault();
            pendingHotkey = activeProfile.Hotkey == null ? null : activeProfile.Hotkey.Clone();

            InitializeComponent();
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
            hotkeyManager = new HotkeyManager(this, localizationService);
            RegisterActivationSignal();

            ApplyLocalizedText();
            PopulateLanguageSelector();
            PopulateProfileSelector(activeProfile.Name);
            LoadMonitors();
            SyncControlsFromSettings();
            UpdatePreview();
            RegisterSavedHotkeys(configStatus);

            appFooterShortcutMessageFilter = new AppFooterShortcutMessageFilter(this);
            Application.AddMessageFilter(appFooterShortcutMessageFilter);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RefreshWindowIcons();
            RefreshTrayIcon();
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            RefreshWindowIcons();
            RefreshTrayIcon();
            ApplyCompactRowMetrics();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ApplyCompactRowMetrics();
        }

        protected override void WndProc(ref Message m)
        {
            if (hotkeyManager != null)
            {
                string profileName;
                if (hotkeyManager.TryGetProfileName(m, out profileName))
                {
                    ApplyProfileByName(profileName, true, false);
                    return;
                }
            }

            base.WndProc(ref m);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (TryHandleHotkeyRecordingKey(keyData))
            {
                return true;
            }

            if (TryHandleFocusedShortcut(keyData))
            {
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (appFooterShortcutMessageFilter != null)
            {
                Application.RemoveMessageFilter(appFooterShortcutMessageFilter);
                appFooterShortcutMessageFilter = null;
            }

            if (activationRegistration != null)
            {
                activationRegistration.Unregister(null);
                activationRegistration = null;
            }

            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;

            if (hotkeyManager != null)
            {
                hotkeyManager.Dispose();
                hotkeyManager = null;
            }

            if (trayIcon != null)
            {
                trayIcon.Visible = false;
                trayIcon.Dispose();
                trayIcon = null;
            }

            if (trayMenu != null)
            {
                trayMenu.Dispose();
                trayMenu = null;
            }

            if (trayIconImage != null)
            {
                trayIconImage.Dispose();
            }

            if (titleIcon != null)
            {
                titleIcon.Dispose();
                titleIcon = null;
            }

            if (windowIcon != null)
            {
                windowIcon.Dispose();
                windowIcon = null;
            }

            base.OnFormClosed(e);
        }

        private void InitializeComponent()
        {
            SuspendLayout();

            Text = "Gamma Pro";
            Icon = windowIcon;
            AppIcons.ApplyWindowIcons(this, windowIcon, titleIcon);
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = WindowBackgroundColor;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            KeyPreview = true;
            ClientSize = new Size(
                WindowClientWidth,
                RootPaddingSize * 2
                    + TopRowHeight
                    + MonitorRowHeight
                    + ProfilesRowHeight
                    + StatusRowHeight
                    + FooterRowHeight);
            FormClosing += OnMainFormClosing;
            Deactivate += OnMainFormDeactivated;
            KeyDown += OnMainFormKeyDown;

            CreateControls();

            var root = new TableLayoutPanel
            {
                ColumnCount = 1,
                Dock = DockStyle.Fill,
                Padding = RootPadding,
                RowCount = 5
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, TopRowHeight));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, MonitorRowHeight));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, ProfilesRowHeight));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, StatusRowHeight));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, FooterRowHeight));

            root.Controls.Add(CreateTopPanel(), 0, 0);
            root.Controls.Add(CreateMonitorPanel(), 0, 1);
            root.Controls.Add(CreateProfilesPanel(), 0, 2);
            root.Controls.Add(CreateStatusPanel(), 0, 3);
            root.Controls.Add(CreateFooterPanel(), 0, 4);

            Controls.Add(root);
            InitializeTray();

            ResumeLayout(false);
            PerformLayout();
        }

        private void RefreshWindowIcons()
        {
            var dpi = DpiHelper.GetDeviceDpi(this);
            ReplaceIcon(ref windowIcon, AppIcons.CreateAppIcon(dpi));
            ReplaceIcon(ref titleIcon, AppIcons.CreateAppTitleIcon(dpi));

            Icon = windowIcon;
            AppIcons.ApplyWindowIcons(this, windowIcon, titleIcon);
        }

        private void RefreshTrayIcon()
        {
            var dpi = IsHandleCreated ? DpiHelper.GetDeviceDpi(this) : DpiHelper.BaseDpi;
            var previous = trayIconImage;
            trayIconImage = AppIcons.CreateTrayIcon(dpi);

            if (trayIcon != null)
            {
                trayIcon.Icon = trayIconImage;
            }

            if (previous != null)
            {
                previous.Dispose();
            }
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            QueueTrayIconRefresh();
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category == UserPreferenceCategory.General
                || e.Category == UserPreferenceCategory.Icon
                || e.Category == UserPreferenceCategory.VisualStyle
                || e.Category == UserPreferenceCategory.Window)
            {
                QueueTrayIconRefresh();
            }
        }

        private void QueueTrayIconRefresh()
        {
            if (IsDisposed)
            {
                return;
            }

            if (IsHandleCreated && InvokeRequired)
            {
                BeginInvoke(new MethodInvoker(RefreshTrayIcon));
                return;
            }

            RefreshTrayIcon();
        }

        private static void ReplaceIcon(ref Icon current, Icon replacement)
        {
            var previous = current;
            current = replacement;

            if (previous != null)
            {
                previous.Dispose();
            }
        }

        private void CreateControls()
        {
            adjustmentGroupBox = new GroupBox();
            channelsGroupBox = new GroupBox();
            previewGroupBox = new GroupBox();
            monitorGroupBox = new GroupBox();
            profilesGroupBox = new GroupBox();

            gammaLabel = new Label();
            brightnessLabel = new Label();
            contrastLabel = new Label();
            monitorLabel = new Label();
            colorProfileLabel = new Label();
            hotkeyLabel = new Label();
            percentLabel = new Label { Text = "%", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill };
            statusLabel = new Label();
            statusPanel = new Panel();

            gammaTrackBar = CreateTrackBar(GammaSettings.MinimumGamma, GammaSettings.MaximumGamma);
            brightnessTrackBar = CreateTrackBar(GammaSettings.MinimumBrightness, GammaSettings.MaximumBrightness);
            contrastTrackBar = CreateTrackBar(GammaSettings.MinimumContrast, GammaSettings.MaximumContrast);

            gammaTextBox = CreateValueTextBox();
            brightnessTextBox = CreateValueTextBox();
            contrastTextBox = CreateValueTextBox();

            linkedRadioButton = new RadioButton();
            redRadioButton = new RadioButton();
            greenRadioButton = new RadioButton();
            blueRadioButton = new RadioButton();

            monitorComboBox = new ComboBox();
            profileComboBox = new ComboBox();
            languageComboBox = new ComboBox();

            hotkeyButton = new Button();
            saveButton = new Button();
            saveAsButton = new Button();
            deleteButton = new Button();
            resetButton = new Button();
            aboutButton = new Button();
            hideButton = new Button();
            exitButton = new Button();
            lutPreviewControl = new LutPreviewControl();

            ConfigureTrackBarEvents(gammaTrackBar, AdjustmentKind.Gamma);
            ConfigureTrackBarEvents(brightnessTrackBar, AdjustmentKind.Brightness);
            ConfigureTrackBarEvents(contrastTrackBar, AdjustmentKind.Contrast);

            ConfigureTextBoxEvents(gammaTextBox, AdjustmentKind.Gamma);
            ConfigureTextBoxEvents(brightnessTextBox, AdjustmentKind.Brightness);
            ConfigureTextBoxEvents(contrastTextBox, AdjustmentKind.Contrast);

            ConfigureChannelRadioButton(linkedRadioButton, GammaSettings.ChannelLinked);
            ConfigureChannelRadioButton(redRadioButton, GammaSettings.ChannelRed);
            ConfigureChannelRadioButton(greenRadioButton, GammaSettings.ChannelGreen);
            ConfigureChannelRadioButton(blueRadioButton, GammaSettings.ChannelBlue);
        }

        private Control CreateTopPanel()
        {
            var top = new TableLayoutPanel
            {
                ColumnCount = 2,
                Dock = DockStyle.Fill,
                Margin = NoMargin,
                RowCount = 1
            };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
            top.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var left = new TableLayoutPanel
            {
                ColumnCount = 1,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, PanelGap, 0),
                RowCount = 2
            };
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 150f));
            left.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            left.Controls.Add(CreateAdjustmentPanel(), 0, 0);
            left.Controls.Add(CreateChannelsPanel(), 0, 1);

            top.Controls.Add(left, 0, 0);
            top.Controls.Add(CreatePreviewPanel(), 1, 0);
            return top;
        }

        private Control CreateAdjustmentPanel()
        {
            adjustmentGroupBox.Dock = DockStyle.Fill;
            adjustmentGroupBox.Margin = PanelBottomMargin;

            var table = new TableLayoutPanel
            {
                ColumnCount = 4,
                Dock = DockStyle.Fill,
                Padding = AdjustmentGroupBoxContentPadding,
                RowCount = 3
            };

            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72f));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 38f));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 18f));

            table.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));

            AddAdjustmentRow(table, 0, gammaLabel, gammaTrackBar, gammaTextBox, null);
            AddAdjustmentRow(table, 1, brightnessLabel, brightnessTrackBar, brightnessTextBox, percentLabel);
            AddAdjustmentRow(table, 2, contrastLabel, contrastTrackBar, contrastTextBox, null);

            adjustmentGroupBox.Controls.Add(table);
            return adjustmentGroupBox;
        }

        private Control CreateChannelsPanel()
        {
            channelsGroupBox.Dock = DockStyle.Fill;
            channelsGroupBox.Margin = PanelBottomMargin;

            var table = new TableLayoutPanel
            {
                ColumnCount = 1,
                Dock = DockStyle.Fill,
                Padding = SingleRowGroupBoxContentPadding,
                RowCount = 1
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var row = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Anchor = AnchorStyles.Left,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                WrapContents = false
            };

            row.Controls.Add(linkedRadioButton);
            row.Controls.Add(redRadioButton);
            row.Controls.Add(greenRadioButton);
            row.Controls.Add(blueRadioButton);

            table.Controls.Add(row, 0, 0);
            channelsGroupBox.Controls.Add(table);
            return channelsGroupBox;
        }

        private Control CreatePreviewPanel()
        {
            previewGroupBox.Dock = DockStyle.Fill;
            previewGroupBox.Margin = PanelBottomMargin;
            previewGroupBox.Padding = PreviewGroupBoxContentPadding;

            lutPreviewControl.Dock = DockStyle.Fill;
            previewGroupBox.Controls.Add(lutPreviewControl);
            return previewGroupBox;
        }

        private Control CreateMonitorPanel()
        {
            monitorGroupBox.Dock = DockStyle.Fill;
            monitorGroupBox.Margin = PanelBottomMargin;

            monitorLabel.Dock = DockStyle.Fill;
            monitorLabel.TextAlign = ContentAlignment.MiddleLeft;

            monitorComboBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            monitorComboBox.Margin = ComboBoxVisualMargin;
            monitorComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            monitorComboBox.SelectedIndexChanged += OnMonitorSelectionChanged;

            var table = new TableLayoutPanel
            {
                ColumnCount = 2,
                Dock = DockStyle.Fill,
                Padding = SingleRowGroupBoxContentPadding,
                RowCount = 1
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            table.Controls.Add(monitorLabel, 0, 0);
            table.Controls.Add(monitorComboBox, 1, 0);

            monitorGroupBox.Controls.Add(table);
            return monitorGroupBox;
        }

        private Control CreateProfilesPanel()
        {
            profilesGroupBox.Dock = DockStyle.Fill;
            profilesGroupBox.Margin = PanelBottomMargin;

            profileComboBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            profileComboBox.Margin = ComboBoxVisualMargin;
            profileComboBox.DropDownStyle = ComboBoxStyle.DropDown;
            profileComboBox.SelectedIndexChanged += OnProfileSelectionChanged;
            profileComboBox.KeyDown += OnProfileComboBoxKeyDown;

            ConfigureCommandButton(hotkeyButton, 116);
            hotkeyButton.Click += OnHotkeyButtonClicked;

            ConfigureCommandButton(saveButton, 78);
            saveButton.Click += OnSaveClicked;

            ConfigureCommandButton(saveAsButton, 78);
            saveAsButton.Click += OnSaveAsClicked;

            ConfigureCommandButton(deleteButton, 78);
            deleteButton.Click += OnDeleteClicked;

            var table = new TableLayoutPanel
            {
                ColumnCount = 5,
                Dock = DockStyle.Fill,
                Padding = TwoRowGroupBoxContentPadding,
                RowCount = 2
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124f));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84f));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84f));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84f));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));

            colorProfileLabel.Dock = DockStyle.Fill;
            colorProfileLabel.Margin = ComboBoxVisualMargin;
            colorProfileLabel.TextAlign = ContentAlignment.BottomLeft;
            hotkeyLabel.Dock = DockStyle.Fill;
            hotkeyLabel.Margin = ControlMargin;
            hotkeyLabel.TextAlign = ContentAlignment.BottomLeft;

            table.Controls.Add(colorProfileLabel, 0, 0);
            table.Controls.Add(hotkeyLabel, 1, 0);
            table.Controls.Add(profileComboBox, 0, 1);
            table.Controls.Add(hotkeyButton, 1, 1);
            table.Controls.Add(saveButton, 2, 1);
            table.Controls.Add(saveAsButton, 3, 1);
            table.Controls.Add(deleteButton, 4, 1);
            ConfigureDisabledDeleteShortcutToolTip(table);

            profilesGroupBox.Controls.Add(table);
            return profilesGroupBox;
        }

        private Control CreateStatusPanel()
        {
            var row = new TableLayoutPanel
            {
                ColumnCount = 2,
                Dock = DockStyle.Fill,
                Margin = PanelBottomMargin,
                RowCount = 1
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            statusPanel.BackColor = StatusOkColor;
            statusPanel.Dock = DockStyle.Fill;
            statusPanel.Padding = StatusTextPadding;

            statusLabel.Dock = DockStyle.Fill;
            statusLabel.AutoEllipsis = true;
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusPanel.Controls.Add(statusLabel);

            row.Controls.Add(statusPanel, 0, 0);
            return row;
        }

        private static TableLayoutPanel CreateFooterGroup(int columnCount, AnchorStyles anchor)
        {
            var group = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = columnCount,
                RowCount = 1,
                Anchor = anchor,
                Margin = NoMargin,
                Padding = NoPadding
            };

            group.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            for (var index = 0; index < columnCount; index++)
            {
                group.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            }

            return group;
        }

        private Control CreateFooterPanel()
        {
            ConfigureCommandButton(resetButton, 78);
            resetButton.Click += OnResetClicked;

            ConfigureCommandButton(aboutButton, 78);
            aboutButton.Click += OnAboutClicked;

            languageComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            languageComboBox.Width = 100;
            languageComboBox.Anchor = AnchorStyles.None;
            languageComboBox.Margin = ComboBoxVisualMargin;
            languageComboBox.SelectedIndexChanged += OnLanguageSelectionChanged;

            ConfigureCommandButton(hideButton, 78);
            hideButton.Click += delegate { HideMainWindow(); };

            ConfigureCommandButton(exitButton, 78);
            exitButton.Click += delegate { ExitApplication(); };

            var footer = new TableLayoutPanel
            {
                ColumnCount = 3,
                Dock = DockStyle.Fill,
                RowCount = 1,
                Margin = NoMargin,
                Padding = NoPadding
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44f));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
            footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var left = CreateFooterGroup(1, AnchorStyles.Left);
            left.Controls.Add(resetButton, 0, 0);

            var center = CreateFooterGroup(2, AnchorStyles.None);
            center.Controls.Add(aboutButton, 0, 0);
            center.Controls.Add(languageComboBox, 1, 0);

            var right = CreateFooterGroup(2, AnchorStyles.Right);
            right.Controls.Add(hideButton, 0, 0);
            right.Controls.Add(exitButton, 1, 0);

            footer.Controls.Add(left, 0, 0);
            footer.Controls.Add(center, 1, 0);
            footer.Controls.Add(right, 2, 0);
            return footer;
        }

        private void InitializeTray()
        {
            trayMenu = new ContextMenuStrip();
            trayIcon = new NotifyIcon
            {
                ContextMenuStrip = trayMenu,
                Icon = trayIconImage,
                Text = "Gamma Pro",
                Visible = true
            };
            trayIcon.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    ShowMainWindow();
                }
            };

            RebuildTrayMenu();
        }

        private void AddAdjustmentRow(
    TableLayoutPanel table,
    int row,
    Label label,
    TrackBar trackBar,
    TextBox textBox,
    Label suffixLabel)
        {
            label.Dock = DockStyle.Fill;
            label.Margin = AdjustmentControlMargin;
            label.TextAlign = ContentAlignment.MiddleLeft;

            trackBar.Dock = DockStyle.None;
            trackBar.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            trackBar.Margin = TrackBarVisualMargin;
            trackBar.Height = TrackBarHeight;

            textBox.Dock = DockStyle.None;
            textBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            textBox.Margin = AdjustmentTextBoxMargin;

            table.Controls.Add(label, 0, row);
            table.Controls.Add(trackBar, 1, row);
            table.Controls.Add(textBox, 2, row);

            if (suffixLabel != null)
            {
                suffixLabel.Dock = DockStyle.None;
                suffixLabel.Anchor = AnchorStyles.Left;
                suffixLabel.Margin = PercentLabelMargin;
                suffixLabel.TextAlign = ContentAlignment.MiddleLeft;

                table.Controls.Add(suffixLabel, 3, row);
            }
        }

        private static TrackBar CreateTrackBar(double minimum, double maximum)
        {
            return new TrackBar
            {
                AutoSize = false,
                Height = TrackBarHeight,
                Minimum = ToSliderValue(minimum),
                Maximum = ToSliderValue(maximum),
                SmallChange = 1,
                LargeChange = 10,
                TickStyle = TickStyle.None
            };
        }

        private static TextBox CreateValueTextBox()
        {
            return new TextBox
            {
                TextAlign = HorizontalAlignment.Right
            };
        }

        private void ConfigureTrackBarEvents(TrackBar trackBar, AdjustmentKind kind)
        {
            if (kind == AdjustmentKind.Brightness)
            {
                trackBar.Minimum = GammaSettings.MinimumBrightness;
                trackBar.Maximum = GammaSettings.MaximumBrightness;
                trackBar.LargeChange = 5;
            }

            trackBar.ValueChanged += delegate
            {
                OnSliderChanged(kind);
            };
        }

        private void ConfigureTextBoxEvents(TextBox textBox, AdjustmentKind kind)
        {
            textBox.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    CommitTextBox(kind);
                }
            };

            textBox.Leave += delegate { CommitTextBox(kind); };
        }

        private void ConfigureChannelRadioButton(RadioButton radioButton, string channel)
        {
            radioButton.AutoSize = true;
            radioButton.Margin = RadioButtonMargin;
            radioButton.Tag = channel;
            radioButton.CheckedChanged += OnChannelChanged;
        }

        private static void ConfigureCommandButton(Button button, int width)
        {
            button.AutoSize = false;
            button.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            button.Width = width;
            button.Height = CommandButtonDesignHeight;
            button.Margin = ControlMargin;
        }

        private void ApplyCompactRowMetrics()
        {
            var buttonHeight = GetCompactCommandButtonHeight(
                hotkeyButton,
                saveButton,
                saveAsButton,
                deleteButton,
                resetButton,
                aboutButton,
                hideButton,
                exitButton
                );

            ApplyCommandButtonHeight(hotkeyButton, buttonHeight);
            ApplyCommandButtonHeight(saveButton, buttonHeight);
            ApplyCommandButtonHeight(saveAsButton, buttonHeight);
            ApplyCommandButtonHeight(deleteButton, buttonHeight);
            ApplyCommandButtonHeight(resetButton, buttonHeight);
            ApplyCommandButtonHeight(aboutButton, buttonHeight);
            ApplyCommandButtonHeight(hideButton, buttonHeight);
            ApplyCommandButtonHeight(exitButton, buttonHeight);
            PerformLayout();
        }

        private static void ApplyCommandButtonHeight(Button button, int height)
        {
            if (button == null)
            {
                return;
            }

            button.Height = height;
        }

        private static int GetCompactCommandButtonHeight(params Button[] buttons)
        {
            var height = CommandButtonDesignHeight;
            if (buttons == null)
            {
                return height;
            }

            for (var index = 0; index < buttons.Length; index++)
            {
                var button = buttons[index];
                if (button == null)
                {
                    continue;
                }

                var dpi = DpiHelper.GetDeviceDpi(button);
                height = Math.Max(height, DpiHelper.Scale(CommandButtonDesignHeight, dpi));
                height = Math.Max(height, button.GetPreferredSize(Size.Empty).Height);
            }

            return height;
        }

        private void ApplyLocalizedText()
        {
            Text = localizationService.Text("AppTitle");
            adjustmentGroupBox.Text = localizationService.Text("ColorAdjustment");
            channelsGroupBox.Text = localizationService.Text("Channels");
            previewGroupBox.Text = localizationService.Text("LutPreview");
            monitorGroupBox.Text = localizationService.Text("Monitor");
            profilesGroupBox.Text = localizationService.Text("Profiles");

            gammaLabel.Text = localizationService.Text("Gamma");
            brightnessLabel.Text = localizationService.Text("Brightness");
            contrastLabel.Text = localizationService.Text("Contrast");
            monitorLabel.Text = localizationService.Text("ApplyTo");
            colorProfileLabel.Text = localizationService.Text("ColorProfile");
            hotkeyLabel.Text = localizationService.Text("Hotkey");

            linkedRadioButton.Text = localizationService.Text("Linked");
            redRadioButton.Text = localizationService.Text("Red");
            greenRadioButton.Text = localizationService.Text("Green");
            blueRadioButton.Text = localizationService.Text("Blue");

            saveButton.Text = localizationService.Text("Save");
            saveAsButton.Text = localizationService.Text("SaveAs");
            deleteButton.Text = localizationService.Text("Delete");
            resetButton.Text = localizationService.Text("Reset");
            aboutButton.Text = localizationService.Text("About");
            hideButton.Text = localizationService.Text("Hide");
            exitButton.Text = localizationService.Text("Exit");
            ApplyShortcutToolTips();
            trayIcon.Text = localizationService.Text("AppTitle");
            RebuildTrayMenu();
            UpdateHotkeyButton();

            if (IsHandleCreated)
            {
                ApplyCompactRowMetrics();
            }
        }

        private void PopulateLanguageSelector()
        {
            isUpdatingControls = true;
            try
            {
                languageComboBox.Items.Clear();
                languageComboBox.Items.Add(new LanguageItem(AppConfig.LanguageEnglish, localizationService.Text("English")));
                languageComboBox.Items.Add(new LanguageItem(AppConfig.LanguageSimplifiedChinese, localizationService.Text("SimplifiedChinese")));
                languageComboBox.Items.Add(new LanguageItem(AppConfig.LanguageTraditionalChinese, localizationService.Text("TraditionalChinese")));

                for (var index = 0; index < languageComboBox.Items.Count; index++)
                {
                    var item = languageComboBox.Items[index] as LanguageItem;
                    if (item != null && item.Language == localizationService.Language)
                    {
                        languageComboBox.SelectedIndex = index;
                        break;
                    }
                }
            }
            finally
            {
                isUpdatingControls = false;
            }
        }

        private void PopulateProfileSelector(string selectedProfileName)
        {
            isUpdatingControls = true;
            try
            {
                profileComboBox.Items.Clear();
                foreach (var profile in profileService.ListProfiles())
                {
                    profileComboBox.Items.Add(profile);
                }

                var selectedIndex = FindProfileIndex(selectedProfileName);
                if (selectedIndex < 0)
                {
                    selectedIndex = FindProfileIndex(Profile.DefaultProfileName);
                }

                if (selectedIndex >= 0)
                {
                    profileComboBox.SelectedIndex = selectedIndex;
                    activeProfile = profileComboBox.Items[selectedIndex] as Profile;
                    profileComboBox.Text = activeProfile == null ? string.Empty : activeProfile.Name;
                }
            }
            finally
            {
                isUpdatingControls = false;
            }

            UpdateProfileButtons();
            RebuildTrayMenu();
        }

        private int FindProfileIndex(string profileName)
        {
            for (var index = 0; index < profileComboBox.Items.Count; index++)
            {
                var profile = profileComboBox.Items[index] as Profile;
                if (profile != null && string.Equals(profile.Name, profileName, StringComparison.OrdinalIgnoreCase))
                {
                    return index;
                }
            }

            return -1;
        }

        private void LoadMonitors()
        {
            isUpdatingControls = true;
            try
            {
                monitorComboBox.Items.Clear();
                monitors = monitorService.GetMonitors();
                if (monitors == null || monitors.Count == 0)
                {
                    monitorComboBox.Items.Add(localizationService.Text("NoMonitorsDetectedShort"));
                    monitorComboBox.SelectedIndex = 0;
                    monitorComboBox.Enabled = false;
                    selectedMonitor = null;
                    SetStatus(localizationService.Text("NoMonitorsDetected"), true);
                    return;
                }

                foreach (var monitor in monitors)
                {
                    monitorComboBox.Items.Add(new MonitorListItem(
                        monitor,
                        localizationService.Text("Display"),
                        localizationService.Text("UnknownMonitor")));
                }

                monitorComboBox.Enabled = true;
                monitorComboBox.SelectedIndex = FindPrimaryMonitorIndex(monitors);
                selectedMonitor = GetSelectedMonitor();
            }
            finally
            {
                isUpdatingControls = false;
            }
        }

        private void RefreshMonitorDisplayNames()
        {
            var currentDeviceName = selectedMonitor == null ? null : selectedMonitor.DeviceName;
            isUpdatingControls = true;
            try
            {
                monitorComboBox.Items.Clear();
                if (monitors == null || monitors.Count == 0)
                {
                    return;
                }

                var selectedIndex = 0;
                for (var index = 0; index < monitors.Count; index++)
                {
                    monitorComboBox.Items.Add(new MonitorListItem(
                        monitors[index],
                        localizationService.Text("Display"),
                        localizationService.Text("UnknownMonitor")));
                    if (string.Equals(monitors[index].DeviceName, currentDeviceName, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedIndex = index;
                    }
                }

                monitorComboBox.SelectedIndex = selectedIndex;
            }
            finally
            {
                isUpdatingControls = false;
            }
        }

        private static int FindPrimaryMonitorIndex(IList<MonitorInfo> monitors)
        {
            if (monitors == null || monitors.Count == 0)
            {
                return -1;
            }

            for (var index = 0; index < monitors.Count; index++)
            {
                if (monitors[index].IsPrimary)
                {
                    return index;
                }
            }

            return 0;
        }

        private void SyncControlsFromSettings()
        {
            isUpdatingControls = true;
            try
            {
                var settings = currentSettings.ToClamped();

                gammaTrackBar.Value = ToSliderValue(settings.Gamma);
                brightnessTrackBar.Value = settings.Brightness;
                contrastTrackBar.Value = ToSliderValue(settings.Contrast);

                gammaTextBox.Text = settings.Gamma.ToString("0.00", CultureInfo.CurrentCulture);
                brightnessTextBox.Text = settings.Brightness.ToString("0", CultureInfo.CurrentCulture);
                contrastTextBox.Text = settings.Contrast.ToString("0.00", CultureInfo.CurrentCulture);

                linkedRadioButton.Checked = settings.Channel == GammaSettings.ChannelLinked;
                redRadioButton.Checked = settings.Channel == GammaSettings.ChannelRed;
                greenRadioButton.Checked = settings.Channel == GammaSettings.ChannelGreen;
                blueRadioButton.Checked = settings.Channel == GammaSettings.ChannelBlue;

                if (activeProfile != null)
                {
                    profileComboBox.Text = activeProfile.Name;
                }

                UpdateHotkeyButton();
            }
            finally
            {
                isUpdatingControls = false;
            }
        }

        private void UpdatePreview()
        {
            var settings = currentSettings.ToClamped();
            lutPreviewControl.SetRamp(GammaCalculator.CreateRamp(settings), settings.Channel);
        }

        private void UpdateProfileButtons()
        {
            var hasProfile = activeProfile != null;
            saveButton.Enabled = hasProfile;
            saveAsButton.Enabled = hasProfile;
            deleteButton.Enabled = hasProfile && !activeProfile.IsNormal();
            hotkeyButton.Enabled = hasProfile;
            UpdateHotkeyButton();
        }

        private void UpdateHotkeyButton()
        {
            if (hotkeyButton == null)
            {
                return;
            }

            if (isRecordingHotkey)
            {
                hotkeyButton.Text = localizationService.Text("Recording");
            }
            else
            {
                var text = pendingHotkey == null ? localizationService.Text("Unassigned") : pendingHotkey.ToDisplayString();
                hotkeyButton.Text = string.IsNullOrWhiteSpace(text) ? localizationService.Text("Unassigned") : text;
            }

            toolTip.SetToolTip(hotkeyButton, hotkeyButton.Text);
            hotkeyButton.Invalidate();
            hotkeyButton.Update();
        }

        private void OnSliderChanged(AdjustmentKind kind)
        {
            if (isUpdatingControls)
            {
                return;
            }

            var nextSettings = currentSettings.Clone();
            switch (kind)
            {
                case AdjustmentKind.Brightness:
                    nextSettings.Brightness = brightnessTrackBar.Value;
                    break;
                case AdjustmentKind.Contrast:
                    nextSettings.Contrast = FromSliderValue(contrastTrackBar.Value);
                    break;
                case AdjustmentKind.Gamma:
                default:
                    nextSettings.Gamma = FromSliderValue(gammaTrackBar.Value);
                    break;
            }

            ApplySettingsFromUser(nextSettings, GetAppliedStatus());
        }

        private void CommitTextBox(AdjustmentKind kind)
        {
            if (isUpdatingControls)
            {
                return;
            }

            double value;
            if (!TryReadTextBox(kind, out value))
            {
                SyncControlsFromSettings();
                return;
            }

            var nextSettings = currentSettings.Clone();
            switch (kind)
            {
                case AdjustmentKind.Brightness:
                    nextSettings.Brightness = GammaSettings.ClampBrightness((int)Math.Round(value, MidpointRounding.AwayFromZero));
                    break;
                case AdjustmentKind.Contrast:
                    nextSettings.Contrast = GammaSettings.ClampContrast(value);
                    break;
                case AdjustmentKind.Gamma:
                default:
                    nextSettings.Gamma = GammaSettings.ClampGamma(value);
                    break;
            }

            ApplySettingsFromUser(nextSettings, GetAppliedStatus());
        }

        private bool TryReadTextBox(AdjustmentKind kind, out double value)
        {
            var textBox = GetTextBox(kind);
            var text = textBox.Text.Trim();
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value) &&
                !double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            {
                ShowInputError(localizationService.Text("EnterNumericValue"));
                return false;
            }

            if (kind == AdjustmentKind.Brightness)
            {
                if (value < GammaSettings.MinimumBrightness || value > GammaSettings.MaximumBrightness)
                {
                    ShowInputError(localizationService.Text("BrightnessRangeError"));
                    return false;
                }

                return true;
            }

            if (kind == AdjustmentKind.Gamma && (value < GammaSettings.MinimumGamma || value > GammaSettings.MaximumGamma))
            {
                ShowInputError(localizationService.Text("GammaRangeError"));
                return false;
            }

            if (kind == AdjustmentKind.Contrast && (value < GammaSettings.MinimumContrast || value > GammaSettings.MaximumContrast))
            {
                ShowInputError(localizationService.Text("ContrastRangeError"));
                return false;
            }

            return true;
        }

        private TextBox GetTextBox(AdjustmentKind kind)
        {
            switch (kind)
            {
                case AdjustmentKind.Brightness:
                    return brightnessTextBox;
                case AdjustmentKind.Contrast:
                    return contrastTextBox;
                case AdjustmentKind.Gamma:
                default:
                    return gammaTextBox;
            }
        }

        private void OnChannelChanged(object sender, EventArgs e)
        {
            if (isUpdatingControls)
            {
                return;
            }

            var radioButton = sender as RadioButton;
            if (radioButton == null || !radioButton.Checked)
            {
                return;
            }

            var nextSettings = currentSettings.Clone();
            nextSettings.Channel = radioButton.Tag as string;
            ApplySettingsFromUser(nextSettings, GetAppliedStatus());
        }

        private void OnMonitorSelectionChanged(object sender, EventArgs e)
        {
            if (isUpdatingControls)
            {
                return;
            }

            CancelHotkeyRecording();
            var previousMonitor = selectedMonitor;
            selectedMonitor = GetSelectedMonitor();
            if (selectedMonitor == null)
            {
                SetStatus(localizationService.Text("NoMonitorSelected"), true);
                return;
            }

            string errorMessage;
            bool unsupportedRange;
            if (TryApplySettingsToSelectedMonitor(currentSettings, out errorMessage, out unsupportedRange))
            {
                SetStatus(GetAppliedStatus());
                return;
            }

            selectedMonitor = previousMonitor;
            SelectMonitor(previousMonitor);
            HandleApplyFailure(errorMessage, unsupportedRange, true);
        }

        private void OnProfileSelectionChanged(object sender, EventArgs e)
        {
            if (isUpdatingControls)
            {
                return;
            }

            var selectedProfile = profileComboBox.SelectedItem as Profile;
            if (selectedProfile == null)
            {
                return;
            }

            CancelHotkeyRecording();
            ApplyProfile(selectedProfile, true, true);
        }

        private void OnProfileComboBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                CancelHotkeyRecording();
                SaveActiveProfile();
            }
        }

        private void OnSaveClicked(object sender, EventArgs e)
        {
            CancelHotkeyRecording();
            SaveActiveProfile();
        }

        private void OnSaveAsClicked(object sender, EventArgs e)
        {
            SaveAsActiveProfile();
        }

        private void SaveAsActiveProfile()
        {
            CancelHotkeyRecording();
            try
            {
                string statusMessage;
                var createdProfile = profileService.SaveAsProfile(currentSettings, out statusMessage);
                if (createdProfile == null)
                {
                    ShowInputError(statusMessage);
                    return;
                }

                activeProfile = createdProfile;
                pendingHotkey = createdProfile.Hotkey == null ? null : createdProfile.Hotkey.Clone();
                pendingHotkeyDirty = false;
                PopulateProfileSelector(createdProfile.Name);
                SyncControlsFromSettings();
                RegisterSavedHotkeys(statusMessage);
            }
            catch (PortableConfigException ex)
            {
                ShowFatalConfigError(ex.Message);
            }
        }

        private void OnDeleteClicked(object sender, EventArgs e)
        {
            DeleteActiveProfile();
        }

        private void DeleteActiveProfile()
        {
            CancelHotkeyRecording();
            if (activeProfile == null)
            {
                return;
            }

            try
            {
                string statusMessage;
                if (!profileService.DeleteProfile(activeProfile, out statusMessage))
                {
                    ShowInputError(statusMessage);
                    return;
                }

                var normal = profileService.GetNormalProfile();
                if (ApplyProfile(normal, false, true))
                {
                    RegisterSavedHotkeys(statusMessage);
                }
            }
            catch (PortableConfigException ex)
            {
                ShowFatalConfigError(ex.Message);
            }
        }

        private void OnHotkeyButtonClicked(object sender, EventArgs e)
        {
            if (activeProfile == null)
            {
                return;
            }

            recordingProfile = activeProfile;
            previousHotkeyBeforeRecording = pendingHotkey == null ? null : pendingHotkey.Clone();
            isRecordingHotkey = true;
            hotkeyManager.UnregisterAll();
            hotkeyButton.Focus();
            UpdateHotkeyButton();
        }

        private bool TryHandleHotkeyRecordingKey(Keys keyData)
        {
            if (!isRecordingHotkey)
            {
                return false;
            }

            if (activeProfile == null ||
                recordingProfile == null ||
                !string.Equals(activeProfile.Name, recordingProfile.Name, StringComparison.OrdinalIgnoreCase))
            {
                CancelHotkeyRecording();
                return true;
            }

            var keyCode = keyData & Keys.KeyCode;
            var modifiers = keyData & Keys.Modifiers;
            if (keyCode == Keys.Escape)
            {
                CancelHotkeyRecording();
                return true;
            }

            if ((keyCode == Keys.Delete || keyCode == Keys.Back) && modifiers == Keys.None)
            {
                CommitRecordedHotkey(null);
                return true;
            }

            if (IsModifierOnlyKey(keyCode))
            {
                return true;
            }

            var binding = HotkeyBinding.FromKeyEvent(
                keyCode,
                (keyData & Keys.Control) == Keys.Control,
                (keyData & Keys.Alt) == Keys.Alt,
                (keyData & Keys.Shift) == Keys.Shift);
            if (HotkeyBinding.IsReservedAppShortcut(binding))
            {
                RestoreHotkeyBeforeRecording();
                RestoreSessionHotkeysBeforeRecording();
                EndHotkeyRecording();
                ShowHotkeyError(HotkeyBinding.ReservedAppShortcutErrorMessage);
                return true;
            }

            HotkeyBinding normalized;
            string errorMessage;
            if (!HotkeyBinding.TryNormalize(binding, out normalized, out errorMessage))
            {
                RestoreHotkeyBeforeRecording();
                RestoreSessionHotkeysBeforeRecording();
                EndHotkeyRecording();
                ShowHotkeyError(errorMessage);
                return true;
            }

            CommitRecordedHotkey(normalized);
            return true;
        }

        private bool TryHandleFocusedShortcut(Keys keyData)
        {
            var modifiers = keyData & Keys.Modifiers;
            var keyCode = keyData & Keys.KeyCode;

            if (modifiers == Keys.Control)
            {
                if (keyCode == Keys.S)
                {
                    CancelHotkeyRecording();
                    SaveActiveProfile();
                    return true;
                }

                if (keyCode == Keys.N)
                {
                    SaveAsActiveProfile();
                    return true;
                }

                if (keyCode == Keys.Q)
                {
                    ExitApplication();
                    return true;
                }

                if (keyCode == Keys.Z)
                {
                    ResetToNormalProfile();
                    return true;
                }

                if (keyCode == Keys.H)
                {
                    HideMainWindow();
                    return true;
                }

                if (keyCode == Keys.Oemcomma)
                {
                    return true;
                }

                return false;
            }

            if (modifiers == Keys.None && keyCode == Keys.Delete)
            {
                if (deleteButton.Enabled)
                {
                    DeleteActiveProfile();
                }

                return true;
            }

            return false;
        }

        private bool TryHandleAppFooterShortcut(Keys keyData, Form focusedForm)
        {
            if (isRecordingHotkey)
            {
                return false;
            }

            var modifiers = keyData & Keys.Modifiers;
            if (modifiers != Keys.Control)
            {
                return false;
            }

            var keyCode = keyData & Keys.KeyCode;
            if (keyCode == Keys.Q)
            {
                CloseNonMainWindowsIfNeeded(focusedForm);
                ExitApplication();
                return true;
            }

            if (keyCode == Keys.H)
            {
                CloseNonMainWindowsIfNeeded(focusedForm);
                HideMainWindow();
                return true;
            }

            if (keyCode == Keys.Z)
            {
                ResetToNormalProfile();
                return true;
            }

            return false;
        }

        private void OnMainFormKeyDown(object sender, KeyEventArgs e)
        {
            if (isRecordingHotkey)
            {
                return;
            }

            if (TryHandleFocusedShortcut(e.KeyData))
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void OnLanguageSelectionChanged(object sender, EventArgs e)
        {
            if (isUpdatingControls)
            {
                return;
            }

            var item = languageComboBox.SelectedItem as LanguageItem;
            if (item == null)
            {
                return;
            }

            CancelHotkeyRecording();
            try
            {
                localizationService.SetLanguage(item.Language);
                profileService.SaveLanguage(item.Language);
                appConfig.Language = item.Language;
                ApplyLocalizedText();
                PopulateLanguageSelector();
                RefreshMonitorDisplayNames();
                SetStatus(localizationService.Text("Ready"));
            }
            catch (PortableConfigException ex)
            {
                ShowFatalConfigError(ex.Message);
            }
        }

        private void OnResetClicked(object sender, EventArgs e)
        {
            ResetToNormalProfile();
        }

        private void OnAboutClicked(object sender, EventArgs e)
        {
            CancelHotkeyRecording();
            using (var aboutForm = new AboutForm(localizationService))
            {
                aboutForm.ShowDialog(this);
            }
        }

        private void OnMainFormClosing(object sender, FormClosingEventArgs e)
        {
            if (!isExiting)
            {
                e.Cancel = true;
                HideMainWindow();
                return;
            }

            if (!exitDefaultApplied)
            {
                ApplyDefaultSettingsForExit();
            }
        }

        private void OnMainFormDeactivated(object sender, EventArgs e)
        {
            CancelHotkeyRecording();
        }

        private void SaveActiveProfile()
        {
            if (activeProfile == null)
            {
                return;
            }

            var isNormalProfile = activeProfile.IsNormal();
            var normalNameBlocked = isNormalProfile &&
                !string.Equals(
                    string.IsNullOrWhiteSpace(profileComboBox.Text) ? string.Empty : profileComboBox.Text.Trim(),
                    Profile.DefaultProfileName,
                    StringComparison.Ordinal);
            var normalColorBlocked = isNormalProfile && !currentSettings.ToClamped().IsDefault();

            try
            {
                string statusMessage;
                var savedProfile = profileService.SaveProfile(
                    activeProfile,
                    profileComboBox.Text,
                    currentSettings,
                    pendingHotkey,
                    out statusMessage);

                if (savedProfile == null)
                {
                    if (activeProfile.IsNormal())
                    {
                        profileComboBox.Text = Profile.DefaultProfileName;
                    }

                    ShowInputError(statusMessage);
                    return;
                }

                activeProfile = savedProfile;
                pendingHotkey = activeProfile.Hotkey == null ? null : activeProfile.Hotkey.Clone();
                pendingHotkeyDirty = false;
                PopulateProfileSelector(activeProfile.Name);
                RegisterSavedHotkeys(statusMessage);

                if (normalNameBlocked || normalColorBlocked)
                {
                    profileComboBox.Text = Profile.DefaultProfileName;
                    ShowNormalEditWarning();
                }
            }
            catch (PortableConfigException ex)
            {
                ShowFatalConfigError(ex.Message);
            }
        }

        private bool ApplyProfile(Profile profile, bool discardUnsavedHotkey, bool updateSelector)
        {
            return ApplyProfile(profile, discardUnsavedHotkey, updateSelector, true);
        }

        private bool ApplyProfile(
            Profile profile,
            bool discardUnsavedHotkey,
            bool updateSelector,
            bool showUnsupportedRangeWarning)
        {
            if (profile == null)
            {
                return false;
            }

            if (discardUnsavedHotkey && pendingHotkeyDirty)
            {
                RegisterSavedHotkeys(string.Empty);
            }

            var previousProfile = activeProfile;
            var previousSettings = currentSettings.Clone();
            var nextSettings = profile.ToSettings();

            string errorMessage;
            bool unsupportedRange;
            if (!TryApplySettingsToSelectedMonitor(nextSettings, out errorMessage, out unsupportedRange))
            {
                currentSettings = previousSettings;
                activeProfile = previousProfile;
                if (updateSelector)
                {
                    PopulateProfileSelector(previousProfile == null ? null : previousProfile.Name);
                }

                SyncControlsFromSettings();
                UpdatePreview();
                HandleApplyFailure(errorMessage, unsupportedRange, showUnsupportedRangeWarning);
                return false;
            }

            activeProfile = profile;
            currentSettings = nextSettings;
            pendingHotkey = profile.Hotkey == null ? null : profile.Hotkey.Clone();
            pendingHotkeyDirty = false;
            if (updateSelector)
            {
                PopulateProfileSelector(profile.Name);
            }

            SyncControlsFromSettings();
            UpdatePreview();
            RebuildTrayMenu();
            SetStatus(GetAppliedStatus());
            return true;
        }

        private void ApplyProfileByName(string profileName, bool updateSelector)
        {
            ApplyProfileByName(profileName, updateSelector, true);
        }

        private void ApplyProfileByName(string profileName, bool updateSelector, bool showUnsupportedRangeWarning)
        {
            var profile = profileService.FindProfileByName(profileName);
            if (profile != null)
            {
                ApplyProfile(profile, true, updateSelector, showUnsupportedRangeWarning);
            }
        }

        private bool ApplySettingsFromUser(GammaSettings nextSettings, string successMessage)
        {
            var previousSettings = currentSettings.Clone();
            nextSettings = nextSettings.ToClamped();

            string errorMessage;
            bool unsupportedRange;
            if (!TryApplySettingsToSelectedMonitor(nextSettings, out errorMessage, out unsupportedRange))
            {
                currentSettings = previousSettings;
                SyncControlsFromSettings();
                UpdatePreview();
                HandleApplyFailure(errorMessage, unsupportedRange, true);
                return false;
            }

            currentSettings = nextSettings;
            SyncControlsFromSettings();
            UpdatePreview();
            SetStatus(successMessage);
            return true;
        }

        private bool TryApplySettingsToSelectedMonitor(GammaSettings settings, out string errorMessage)
        {
            bool unsupportedRange;
            return TryApplySettingsToSelectedMonitor(settings, out errorMessage, out unsupportedRange);
        }

        private bool TryApplySettingsToSelectedMonitor(
            GammaSettings settings,
            out string errorMessage,
            out bool unsupportedRange)
        {
            unsupportedRange = false;
            var monitor = GetSelectedMonitor();
            if (monitor == null)
            {
                errorMessage = localizationService.Text("NoMonitorSelected");
                return false;
            }

            var ramp = GammaCalculator.CreateRamp(settings);
            return gammaRampService.TryApplyRamp(monitor, ramp, out errorMessage, out unsupportedRange);
        }

        private void HandleApplyFailure(string errorMessage, bool unsupportedRange, bool showUnsupportedRangeWarning)
        {
            if (unsupportedRange)
            {
                if (showUnsupportedRangeWarning)
                {
                    ShowUnsupportedRangeWarning(errorMessage);
                    return;
                }

                SetUnsupportedRangeStatus(errorMessage);
                return;
            }

            SetStatus(localizationService.Text("ApplyFailed"), true, errorMessage);
        }

        private void SetUnsupportedRangeStatus(string rawError)
        {
            SetStatus(localizationService.Text("UnsupportedRangeMessage"), true, rawError);
        }

        private void CommitRecordedHotkey(HotkeyBinding hotkey)
        {
            if (activeProfile == null)
            {
                EndHotkeyRecording();
                return;
            }

            string errorMessage;
            if (!ValidateRecordedHotkey(hotkey, out errorMessage))
            {
                RestoreHotkeyBeforeRecording();
                RestoreSessionHotkeysBeforeRecording();
                EndHotkeyRecording();
                ShowHotkeyError(errorMessage);
                return;
            }

            if (!hotkeyManager.TryRegisterSessionHotkeys(
                profileService.ListProfiles(),
                activeProfile.Name,
                hotkey,
                out errorMessage))
            {
                RestoreHotkeyBeforeRecording();
                RestoreSessionHotkeysBeforeRecording();
                EndHotkeyRecording();
                ShowHotkeyError(errorMessage);
                return;
            }

            pendingHotkey = hotkey == null ? null : hotkey.Clone();
            pendingHotkeyDirty = !HotkeyBinding.AreEquivalent(activeProfile.Hotkey, pendingHotkey);
            EndHotkeyRecording();
            SetStatus(hotkey == null ? localizationService.Text("HotkeyCleared") : localizationService.Text("HotkeyRecorded"));
        }

        private void CancelHotkeyRecording()
        {
            if (!isRecordingHotkey)
            {
                return;
            }

            RestoreHotkeyBeforeRecording();
            RestoreSessionHotkeysBeforeRecording();
            EndHotkeyRecording();
        }

        private void EndHotkeyRecording()
        {
            isRecordingHotkey = false;
            recordingProfile = null;
            previousHotkeyBeforeRecording = null;
            UpdateHotkeyButton();
        }

        private void RestoreHotkeyBeforeRecording()
        {
            if (activeProfile == null ||
                recordingProfile == null ||
                !string.Equals(activeProfile.Name, recordingProfile.Name, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            pendingHotkey = previousHotkeyBeforeRecording == null ? null : previousHotkeyBeforeRecording.Clone();
            pendingHotkeyDirty = !HotkeyBinding.AreEquivalent(activeProfile.Hotkey, pendingHotkey);
        }

        private void RestoreSessionHotkeysBeforeRecording()
        {
            var profileName = recordingProfile == null
                ? (activeProfile == null ? null : activeProfile.Name)
                : recordingProfile.Name;

            string restoreError;
            hotkeyManager.TryRegisterSessionHotkeys(
                profileService.ListProfiles(),
                profileName,
                previousHotkeyBeforeRecording,
                out restoreError);
        }

        private bool ValidateRecordedHotkey(HotkeyBinding hotkey, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (hotkey == null)
            {
                return true;
            }

            if (HotkeyBinding.IsReservedAppShortcut(hotkey))
            {
                errorMessage = HotkeyBinding.ReservedAppShortcutErrorMessage;
                return false;
            }

            foreach (var profile in profileService.ListProfiles())
            {
                if (profile == null || profile.Hotkey == null)
                {
                    continue;
                }

                if (activeProfile != null &&
                    string.Equals(profile.Name, activeProfile.Name, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (HotkeyBinding.AreEquivalent(profile.Hotkey, hotkey))
                {
                    errorMessage = localizationService.Text("HotkeyDuplicateProfile");
                    return false;
                }
            }

            return true;
        }

        private void RegisterSavedHotkeys(string statusPrefix)
        {
            IList<string> warnings;
            hotkeyManager.RegisterSavedHotkeys(profileService.ListProfiles(), out warnings);
            var localizedPrefix = localizationService.LocalizeKnownMessage(statusPrefix);
            if (warnings.Count > 0)
            {
                SetStatus(
                    CombineStatus(localizedPrefix, localizationService.LocalizeKnownMessage(warnings[0])),
                    true,
                    warnings[0]);
                return;
            }

            SetStatus(string.IsNullOrWhiteSpace(localizedPrefix) ? localizationService.Text("Ready") : localizedPrefix);
        }

        private void RebuildTrayMenu()
        {
            if (trayMenu == null)
            {
                return;
            }

            trayMenu.Items.Clear();

            var settingsItem = new ToolStripMenuItem(localizationService.Text("Settings"));
            settingsItem.Click += delegate { ShowMainWindow(); };
            trayMenu.Items.Add(settingsItem);
            trayMenu.Items.Add(new ToolStripSeparator());

            var profilesItem = new ToolStripMenuItem(localizationService.Text("Profiles"));
            foreach (var profile in profileService.ListProfiles())
            {
                var profileItem = new ToolStripMenuItem(profile.Name)
                {
                    Checked = activeProfile != null && string.Equals(profile.Name, activeProfile.Name, StringComparison.OrdinalIgnoreCase),
                    Tag = profile
                };
                profileItem.Click += delegate(object sender, EventArgs e)
                {
                    var item = sender as ToolStripMenuItem;
                    ApplyProfile(item == null ? null : item.Tag as Profile, true, true);
                };
                profilesItem.DropDownItems.Add(profileItem);
            }
            trayMenu.Items.Add(profilesItem);

            var restoreDefaultsItem = new ToolStripMenuItem(localizationService.Text("RestoreDefaults"));
            restoreDefaultsItem.Click += delegate { ApplyProfile(profileService.GetNormalProfile(), true, true); };
            trayMenu.Items.Add(restoreDefaultsItem);
            trayMenu.Items.Add(new ToolStripSeparator());

            var exitItem = new ToolStripMenuItem(localizationService.Text("Exit"));
            exitItem.Click += delegate { ExitApplication(); };
            trayMenu.Items.Add(exitItem);
        }

        private void RegisterActivationSignal()
        {
            if (activationEvent == null)
            {
                return;
            }

            activationRegistration = ThreadPool.RegisterWaitForSingleObject(
                activationEvent,
                delegate
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke(new MethodInvoker(ShowMainWindow));
                    }
                },
                null,
                -1,
                false);
        }

        private void ShowMainWindow()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new MethodInvoker(ShowMainWindow));
                return;
            }

            Show();
            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }

            BringToFront();
            Activate();
        }

        private void HideMainWindow()
        {
            CancelHotkeyRecording();
            Hide();
        }

        private void ResetToNormalProfile()
        {
            CancelHotkeyRecording();
            ApplyProfile(profileService.GetNormalProfile(), false, true);
        }

        private void ApplyShortcutToolTips()
        {
            toolTip.SetToolTip(saveButton, SaveShortcutText);
            toolTip.SetToolTip(saveAsButton, NewShortcutText);
            toolTip.SetToolTip(deleteButton, DeleteShortcutText);
            toolTip.SetToolTip(resetButton, ResetShortcutText);
            toolTip.SetToolTip(hideButton, HideShortcutText);
            toolTip.SetToolTip(exitButton, ExitShortcutText);
        }

        private void ConfigureDisabledDeleteShortcutToolTip(Control host)
        {
            var isShowing = false;
            host.MouseMove += delegate(object sender, MouseEventArgs e)
            {
                if (deleteButton != null
                    && !deleteButton.Enabled
                    && deleteButton.Bounds.Contains(e.Location))
                {
                    if (!isShowing)
                    {
                        toolTip.Show(DeleteShortcutText, host, e.X + 12, e.Y + 18);
                        isShowing = true;
                    }

                    return;
                }

                if (isShowing)
                {
                    toolTip.Hide(host);
                    isShowing = false;
                }
            };

            host.MouseLeave += delegate
            {
                if (isShowing)
                {
                    toolTip.Hide(host);
                    isShowing = false;
                }
            };
        }

        private void CloseNonMainWindowsIfNeeded(Form focusedForm)
        {
            if (focusedForm == null || focusedForm == this)
            {
                return;
            }

            CloseNonMainWindows();
        }

        private void CloseNonMainWindows()
        {
            var forms = new List<Form>();
            foreach (Form form in Application.OpenForms)
            {
                if (form != null && form != this && !form.IsDisposed)
                {
                    forms.Add(form);
                }
            }

            for (var index = 0; index < forms.Count; index++)
            {
                forms[index].Close();
            }
        }

        private void ExitApplication()
        {
            if (isExiting)
            {
                return;
            }

            ApplyDefaultSettingsForExit();
            isExiting = true;
            Close();
        }

        private void ApplyDefaultSettingsForExit()
        {
            if (exitDefaultApplied)
            {
                return;
            }

            exitDefaultApplied = true;
            string errorMessage;
            TryApplySettingsToSelectedMonitor(GammaSettings.CreateDefault(), out errorMessage);
        }

        private MonitorInfo GetSelectedMonitor()
        {
            var item = monitorComboBox.SelectedItem as MonitorListItem;
            return item == null ? null : item.Monitor;
        }

        private string GetSelectedMonitorDisplayText()
        {
            var item = monitorComboBox.SelectedItem as MonitorListItem;
            if (item != null)
            {
                return item.ToString();
            }

            return localizationService.Text("Monitor");
        }

        private string GetAppliedStatus()
        {
            return localizationService.Format("AppliedTo", GetSelectedMonitorDisplayText());
        }

        private void SelectMonitor(MonitorInfo monitor)
        {
            isUpdatingControls = true;
            try
            {
                if (monitor == null)
                {
                    monitorComboBox.SelectedIndex = -1;
                    return;
                }

                for (var index = 0; index < monitorComboBox.Items.Count; index++)
                {
                    var item = monitorComboBox.Items[index] as MonitorListItem;
                    if (item != null && string.Equals(item.Monitor.DeviceName, monitor.DeviceName, StringComparison.OrdinalIgnoreCase))
                    {
                        monitorComboBox.SelectedIndex = index;
                        return;
                    }
                }
            }
            finally
            {
                isUpdatingControls = false;
            }
        }

        private void ShowInputError(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                message = localizationService.Text("InvalidInputFallback");
            }
            else
            {
                message = localizationService.LocalizeKnownMessage(message);
            }

            MessageBox.Show(this, message, localizationService.Text("InvalidInputTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            SetStatus(message, true, message);
        }

        private void ShowHotkeyError(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                message = localizationService.Text("InvalidHotkeyFallback");
            }
            else
            {
                message = localizationService.LocalizeKnownMessage(message);
            }

            MessageBox.Show(this, message, localizationService.Text("HotkeyErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            SetStatus(message, true, message);
        }

        private void ShowNormalEditWarning()
        {
            var message = localizationService.Text("NormalEditBlockedMessage");
            MessageBox.Show(
                this,
                message,
                localizationService.Text("NormalEditBlockedTitle"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            SetStatus(message, true, message);
        }

        private void ShowUnsupportedRangeWarning(string rawError)
        {
            var message = localizationService.Text("UnsupportedRangeMessage");
            MessageBox.Show(
                this,
                message,
                localizationService.Text("UnsupportedRangeTitle"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            SetStatus(message, true, rawError);
        }

        private void ShowFatalConfigError(string message)
        {
            var rawMessage = message;
            message = localizationService.LocalizeKnownMessage(message);
            if (string.IsNullOrWhiteSpace(message)
                || (localizationService.Language != AppConfig.LanguageEnglish
                    && string.Equals(message, rawMessage, StringComparison.Ordinal)))
            {
                message = localizationService.Text("ConfigErrorMessage");
            }

            MessageBox.Show(this, message, localizationService.Text("ConfigErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            isExiting = true;
            Close();
        }

        private void SetStatus(string message)
        {
            SetStatus(message, false, null);
        }

        private void SetStatus(string message, bool isError)
        {
            SetStatus(message, isError, null);
        }

        private void SetStatus(string message, bool isError, string rawError)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                message = localizationService.Text("Ready");
            }

            statusLabel.Text = message;
            statusPanel.BackColor = isError ? StatusErrorColor : StatusOkColor;
            latestRawError = string.IsNullOrWhiteSpace(rawError) ? message : rawError;
        }

        private static string CombineStatus(string first, string second)
        {
            if (string.IsNullOrWhiteSpace(first))
            {
                return second;
            }

            if (string.IsNullOrWhiteSpace(second))
            {
                return first;
            }

            return first.Trim() + " " + second.Trim();
        }

        private static int ToSliderValue(double value)
        {
            return (int)Math.Round(value * SliderScale, MidpointRounding.AwayFromZero);
        }

        private static double FromSliderValue(int value)
        {
            return value / (double)SliderScale;
        }

        private static bool IsModifierOnlyKey(Keys key)
        {
            return key == Keys.ControlKey
                || key == Keys.LControlKey
                || key == Keys.RControlKey
                || key == Keys.ShiftKey
                || key == Keys.LShiftKey
                || key == Keys.RShiftKey
                || key == Keys.Menu
                || key == Keys.LMenu
                || key == Keys.RMenu
                || key == Keys.LWin
                || key == Keys.RWin;
        }

        private sealed class AppFooterShortcutMessageFilter : IMessageFilter
        {
            private const int WmKeyDown = 0x0100;
            private readonly MainForm owner;

            public AppFooterShortcutMessageFilter(MainForm owner)
            {
                this.owner = owner;
            }

            public bool PreFilterMessage(ref Message m)
            {
                if (owner == null || owner.IsDisposed || m.Msg != WmKeyDown)
                {
                    return false;
                }

                var focusedForm = GetFocusedGamma_ProForm(m.HWnd);
                if (focusedForm == null)
                {
                    return false;
                }

                var keyData = ((Keys)(int)m.WParam & Keys.KeyCode) | Control.ModifierKeys;
                return owner.TryHandleAppFooterShortcut(keyData, focusedForm);
            }

            private static Form GetFocusedGamma_ProForm(IntPtr handle)
            {
                var control = Control.FromHandle(handle);
                if (control != null)
                {
                    var form = control.FindForm();
                    if (form != null)
                    {
                        return form;
                    }
                }

                return Form.ActiveForm;
            }
        }

        private enum AdjustmentKind
        {
            Gamma,
            Brightness,
            Contrast
        }

        private sealed class MonitorListItem
        {
            private readonly string displayWord;
            private readonly string unknownMonitorText;

            public MonitorListItem(MonitorInfo monitor, string displayWord, string unknownMonitorText)
            {
                Monitor = monitor;
                this.displayWord = displayWord ?? string.Empty;
                this.unknownMonitorText = unknownMonitorText ?? string.Empty;
            }

            public MonitorInfo Monitor { get; private set; }

            public override string ToString()
            {
                var name = string.IsNullOrWhiteSpace(Monitor.FriendlyName) ? unknownMonitorText : Monitor.FriendlyName;
                return string.Format("{0} {1}: {2}", displayWord, Monitor.DisplayNumber, name);
            }
        }

        private sealed class LanguageItem
        {
            public LanguageItem(string language, string displayName)
            {
                Language = language;
                DisplayName = displayName;
            }

            public string Language { get; private set; }

            public string DisplayName { get; private set; }

            public override string ToString()
            {
                return DisplayName;
            }
        }
    }
}
