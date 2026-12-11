using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WowAddonCleanerSuite
{
    public class MainForm : Form
    {
        private static readonly Color ColBg = WowPalette.BgDeep;
        private static readonly Color ColCard = WowPalette.CardBot;
        private static readonly Color ColBorder = WowPalette.BorderBronze;
        private static readonly Color ColInput = WowPalette.InputBg;
        private static readonly Color ColGold = WowPalette.GoldBright;
        private static readonly Color ColText = WowPalette.TextIvory;
        private static readonly Color ColMuted = WowPalette.TextMuted;
        private static readonly Color ColGood = WowPalette.StatusGood;
        private static readonly Color ColWarn = WowPalette.StatusWarn;
        private static readonly Color ColErr = WowPalette.StatusErr;

        private static readonly Color BadgeExact = Color.FromArgb(196, 94, 42);
        private static readonly Color BadgeConflict = Color.FromArgb(186, 48, 56);
        private static readonly Color BadgeFunc = Color.FromArgb(44, 134, 178);
        private static readonly Color BadgeLocale = WowPalette.ArcaneViolet;

        private float dpiScale = 1.0f;
        private int totalW;
        private int pad;
        private int innerW;
        private int headerH;
        private int bodyH;

        private AppView activeView = AppView.Home;
        private int initialSubTab;
        private readonly string initialMacroScreen;
        private readonly string initialPathArg;
        private readonly string initialAddOnsArg;
        private readonly string justUpdatedTag;

        private List<string> cachedClients;
        private string cachedWowDir;
        private bool suppressClientSelectionChanged;
        private UserSettings userSettings = new UserSettings();
        private bool settingsLoaded;

        // Tray icon (QoL)
        private NotifyIcon trayIcon;
        private ToolStripMenuItem trayClickerMenuItem;

        // Header
        private WowButton btnBack;
        private Label lblBrand;
        private Label lblVersion;
        private Label lblHeaderClickerPill;
        private WowButton btnLaunchWow;
        private WowButton btnGithub;
        private WowButton btnUpdate;

        // Views container
        private Panel pnlBody;
        private WowPanel pnlHome;
        private Panel pnlViewAddons;
        private Panel pnlViewFonts;
        private Panel pnlViewMacros;
        private Panel pnlViewTweaks;
        private Panel pnlViewIcons;
        private Panel pnlViewClicker;
        private Panel pnlViewWritRoute;
        private Label lblHomeClickerState;
        private Label lblHomeWritStatus;

        // View 1: Addon Cleaner
        private bool addonsInitialized;
        private bool addonsScanning;
        private int addonsScanSeq;
        private ComboBox cmbClients;
        private WowButton btnAoBrowse;
        private WowButton btnAoScan;
        private Label lblAoSummary;
        private ListBox lstGroups;
        private Label lblGroupTitle;
        private TextBox txtReason;
        private WowButton btnClearGroup;
        private WowButton btnKeepRuOnly;
        private Panel pnlCards;
        private CheckBox chkBackup;
        private WowButton btnApply;
        private WowButton btnRestore;
        private Label lblAoBottom;
        private string currentAddOnsDir;
        private List<AddonInfo> allAddons = new List<AddonInfo>();
        private List<ConflictGroup> allGroups = new List<ConflictGroup>();
        private ConflictGroup selectedGroup;

        // View 2: Fonts & Cyrillic (2 subtabs: Addon Squares Fixer + Client Global Fonts)
        private int activeFontSubTab;
        private WowButton btnSubFontAddons;
        private WowButton btnSubFontGlobal;
        private Panel pnlFontsAddonsSub;
        private Panel pnlFontsGlobalSub;

        private bool fontsInitialized;
        private bool fontsScanning;
        private bool fontsApplying;
        private int fontsScanSeq;
        private ComboBox cmbFontClients;
        private WowButton btnFontBrowse;
        private WowButton btnFontScan;
        private Label lblFontSummary;
        private CheckedListBox clbFontAddons;
        private TextBox txtFontDetails;
        private ComboBox cmbFontTarget;
        private CheckBox chkFontPatchCode;
        private CheckBox chkFontReplaceTtf;
        private CheckBox chkFontReplaceSymbols;
        private WowButton btnFontSelectAll;
        private WowButton btnFontSelectNone;
        private Label lblFontSelectedCount;
        private WowButton btnFontApply;
        private WowButton btnFontRollback;
        private Label lblFontBottom;
        private string currentFontAddOnsDir;
        private List<AddonFontReport> fontReports = new List<AddonFontReport>();
        private bool suppressFontCheckEvent;

        private bool clientFontsInitialized;
        private TextBox txtGlobalFontWowDir;
        private Label lblGlobalFontStatus;
        private ListBox lstGlobalFonts;
        private Panel pnlFontPreview;
        private Label lblGlobalFontBottom;
        private List<CyrillicFontOption> globalFontOptions = new List<CyrillicFontOption>();
        private string customFontOverridePath;
        private PrivateFontCollection previewFontCollection;
        private IntPtr previewFontMemPtr = IntPtr.Zero;
        private FontFamily previewFontFamily;

        // View 3: Macro Calculator + Class Picker + Spellbook + CastSequence + Direct Save
        private bool macrosInitialized;
        private bool macroIconsLoaded;
        private Panel pnlMacroClassPicker;
        private Panel pnlMacroWorkspace;
        private WowClassProfile selectedClassProfile;
        private bool macroSpellListMode;
        private bool isShowingPopularMacros;
        private WowButton btnPopularMacros;
        private Panel pnlPopularMacros;
        private Label lblPopListHeader;
        private ListBox lstPopularMacros;
        private List<PopularMacroEntry> currentPopularMacros = new List<PopularMacroEntry>();
        private Label lblPopDetailTitle;
        private Label lblPopVerifyBadge;
        private TextBox txtPopCode;
        private TextBox txtPopCircumstances;
        private TextBox txtPopHowItWorks;
        private Label lblPopStatus;
        private WowButton btnSpellViewIcons;
        private WowButton btnSpellViewList;
        private Label lblSpellInsertTarget;
        private ComboBox cmbSpellInsertTarget;
        private Label lblWorkspaceClass;
        private Panel picWorkspaceClassIcon;
        private WowPanel pnlSpellbookCol;
        private Panel pnlSpellbookIcons;
        private Panel pnlSpellbookList;
        private ListBox lstSpellbook;
        private WowPanel pnlMacroBuildCol;
        private WowPanel pnlMacroResultCol;
        private Panel pnlMacroDynamic;
        private Panel pnlMacroStandardInputs;
        private Panel pnlMacroSequenceInputs;
        private Label lblSeqRank;
        private TextBox txtSeqSpell;
        private TextBox txtSeqRank;
        private WowButton btnSeqAdd;
        private ListBox lstSeqSteps;
        private WowButton btnSeqUp;
        private WowButton btnSeqDown;
        private WowButton btnSeqRemove;
        private WowButton btnSeqClear;
        private List<SequenceStep> currentSeqSteps = new List<SequenceStep>();
        private CheckBox chkSeqResetTarget;
        private CheckBox chkSeqResetCombat;
        private Label lblSeqResetSec;
        private NumericUpDown nudSeqResetSec;
        private ComboBox cmbSeqResetMod;
        private CheckBox chkSeqMouseover;
        private WowPanel[] classPickerCards = new WowPanel[0];
        private readonly Dictionary<string, Image> loadedMacroIcons = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private string hoveredSpellKey;
        private string selectedSpellKey;
        private RadioButton rbMacroMouseover;
        private RadioButton rbMacroModifier;
        private RadioButton rbMacroCombo;
        private RadioButton rbMacroSequence;
        private ComboBox cmbMacroTarget;
        private ComboBox cmbMacroLocale;
        private TextBox txtMacroBaseSpell;
        private TextBox txtMacroBaseRank;
        private ComboBox cmbMacroMod1Key;
        private TextBox txtMacroMod1Spell;
        private TextBox txtMacroMod1Rank;
        private ComboBox cmbMacroMod2Key;
        private TextBox txtMacroMod2Spell;
        private TextBox txtMacroMod2Rank;
        private CheckBox chkMacroTooltip;
        private CheckBox chkMacroSelf;
        private CheckBox chkMacroStopCast;
        private CheckBox chkMacroStartAttack;
        private CheckBox chkMacroTrinkets;
        private WowButton[] btnMacroPresets = new WowButton[4];
        private List<ClassMacroPreset> currentClassPresets = new List<ClassMacroPreset>();
        private TextBox txtMacroOutput;
        private Label lblMacroLength;
        private TextBox txtMacroExplain;
        private Label lblMacroCopyStatus;
        private TextBox txtMacroSaveName;
        private ComboBox cmbMacroSaveTarget;
        private List<WowMacroTarget> macroSaveTargets = new List<WowMacroTarget>();
        private bool suppressMacroUpdate;

        // View 4: FPS, CVar & WTF Maintenance (2 subtabs)
        private int activeTweakSubTab;
        private bool tweaksInitialized;
        private WowButton btnSubTweakCvar;
        private WowButton btnSubTweakMaint;
        private Panel pnlTweaksCvarSub;
        private Panel pnlTweaksMaintSub;
        private TextBox txtTweakWowDir;

        private CheckBox chkCvarUseMaxFps;
        private NumericUpDown nudCvarMaxFps;
        private CheckBox chkCvarUseMaxFpsBk;
        private NumericUpDown nudCvarMaxFpsBk;
        private NumericUpDown nudCvarSqw;
        private CheckBox chkCvarRawMouse;
        private CheckBox chkCvarPreload;
        private NumericUpDown nudCvarCamera;
        private ComboBox cmbCvarWeather;
        private CheckBox chkCvarNoGlow;
        private CheckBox chkCvarNoDeath;
        private CheckBox chkCvarAutoLoot;
        private Label lblCvarStatus;
        private WowButton btnCvarRollback;

        private CheckBox chkCleanCache;
        private CheckBox chkCleanErrors;
        private CheckBox chkCleanLogs;
        private CheckedListBox clbOrphanSv;
        private List<OrphanSvItem> orphanItems = new List<OrphanSvItem>();
        private WowButton btnCleanExecute;
        private ListBox lstWtfBackups;
        private List<WtfBackupInfo> wtfBackups = new List<WtfBackupInfo>();
        private WowButton btnWtfCreateZip;
        private WowButton btnWtfRestoreZip;
        private Label lblMaintStatus;

        // View 5: HD Icons
        private bool iconsInitialized;
        private int iconValidateSeq;
        private TextBox txtIconPath;
        private WowButton btnIconBrowse;
        private WowButton btnIconOpen;
        private Label lblIconPathInfo;
        private Label lblIconRelease;
        private RadioButton rbBlackFrame;
        private RadioButton rbOriginal;
        private CheckBox chkHighTex;
        private WowProgressBar iconProgressBar;
        private Label lblIconStatus;
        private WowButton btnIconInstall;
        private WowButton btnIconCancel;
        private WowButton btnIconUninstall;
        private string currentWowDir;
        private ReleaseInfo currentIconRelease;
        private CancellationTokenSource iconCts;
        private bool isIconBusy;

        // View 6: Background Enter Clicker
        private bool clickerInitialized;
        private ComboBox cmbClickWindows;
        private WowButton btnClickRefresh;
        private WowButton btnClickCapture;
        private Label lblClickWinStatus;
        private NumericUpDown nudClickInterval;
        private NumericUpDown nudClickJitter;
        private NumericUpDown nudClickHold;
        private ComboBox cmbClickHotkey;
        private CheckBox chkClickSendChar;
        private CheckBox chkClickTopMost;
        private CheckBox chkClickTray;
        private WowButton btnClickToggle;
        private WowButton btnClickTest;
        private Label lblClickStatus;
        private Label lblClickStats;
        private WowButton btnClickReset;
        private Label lblClickAdmin;
        private WowButton btnClickAdmin;
        private readonly List<WindowInfo> clickWindows = new List<WindowInfo>();
        private Thread clickWorkerThread;
        private ManualResetEventSlim clickStopEvent;
        private volatile bool clickIsRunning;
        private long clickCount;
        private DateTime clickLastTime = DateTime.MinValue;
        private IntPtr clickTargetHwnd = IntPtr.Zero;
        private string clickTargetDesc = string.Empty;
        private System.Windows.Forms.Timer clickStatusTimer;
        private System.Windows.Forms.Timer clickCaptureTimer;
        private System.Windows.Forms.Timer clickHotkeyTimer;
        private int clickCaptureSecondsLeft;
        private bool hotkeyWasDown;

        // View 7: Guild Addon Manager (OrgrimmarWritRoute)
        private bool writRouteInitialized;
        private bool writRouteBusy;
        private ComboBox cmbWritWowDir;
        private WowButton btnWritBrowse;
        private WowButton btnWritRefresh;
        private Label lblWritStatus;
        private Label lblWritCharsSummary;
        private WowButton btnWritInstall;
        private WowButton btnWritUninstall;
        private ComboBox cmbWritChar;
        private WowButton btnWritEnable;
        private WowButton btnWritDisable;
        private TextBox txtWritGuide;
        private Label lblAucStatus;
        private WowButton btnAucInstall;
        private WowProgressBar pbWritAuc;
        private Label lblTomTomStatus;
        private WowButton btnTomTom;
        private WritRouteAddonStatus lastWritStatus;
        private CancellationTokenSource writAucCts;

        // App auto-update state
        private AppUpdateInfo latestAppUpdate;
        private bool isAppUpdating;
        private bool autoUpdateAttempted;
        private CancellationTokenSource updateCts;

        private int S(int px)
        {
            return (int)Math.Ceiling(px * dpiScale);
        }

        public MainForm(string initialPath, string initialAddOnsDir, AppView initialView, int initialSubTab, string initialMacroScreen, string justUpdatedTag)
        {
            // Strictly ZERO disk/registry/process I/O in constructor for instant window open
            this.initialPathArg = initialPath;
            this.initialAddOnsArg = initialAddOnsDir;
            this.initialSubTab = initialSubTab;
            this.initialMacroScreen = initialMacroScreen;
            this.justUpdatedTag = justUpdatedTag;

            currentIconRelease = new ReleaseInfo
            {
                TagName = IconsCore.DefaultTag,
                BlackFrameUrl = IconsCore.FallbackBlackFrameUrl,
                BlackFrameSize = IconsCore.FallbackBlackFrameSize,
                OriginalUrl = IconsCore.FallbackOriginalUrl,
                OriginalSize = IconsCore.FallbackOriginalSize,
                FromApi = false
            };

            BuildUi();

            try
            {
                Icon exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (exeIcon != null)
                {
                    this.Icon = exeIcon;
                    if (trayIcon != null) trayIcon.Icon = exeIcon;
                }
            }
            catch { }

            if (initialView == AppView.Fonts && initialSubTab == 1) SwitchFontSubTab(1, false);
            if (initialView == AppView.Tweaks && initialSubTab == 1) SwitchTweakSubTab(1);

            NavigateTo(initialView, false);

            this.Shown += OnFormShown;
            this.Resize += OnFormResize;
            this.FormClosing += OnFormClosing;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Win32.EnableDarkTitleBar(this.Handle);
        }

        private void BuildUi()
        {
            using (Graphics g = this.CreateGraphics())
            {
                dpiScale = Math.Max(1.0f, g.DpiX / 96.0f);
            }

            this.SuspendLayout();
            this.AutoScaleMode = AutoScaleMode.None;
            this.Text = "Близкие Тралла — Набор утилит для WoW Forever";
            this.BackColor = ColBg;
            this.ForeColor = ColText;
            this.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.MinimizeBox = true;
            this.StartPosition = FormStartPosition.CenterScreen;

            pad = S(18);
            totalW = S(1060);
            innerW = totalW - pad * 2;
            headerH = S(60);
            bodyH = S(616);

            SetupTrayIcon();

            // Top Forged Iron & Gold Header Strip
            var pnlHeader = new WowPanel
            {
                TopColor = WowPalette.BgHeaderTop,
                BottomColor = WowPalette.BgHeaderBot,
                DpiScale = dpiScale,
                Location = new Point(0, 0),
                Size = new Size(totalW, headerH)
            };
            pnlHeader.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var bronzePen = new Pen(WowPalette.BorderBronze, 1))
                using (var outerPen = new Pen(WowPalette.BorderOuter, 1))
                {
                    e.Graphics.DrawLine(bronzePen, 0, pnlHeader.Height - 2, pnlHeader.Width, pnlHeader.Height - 2);
                    e.Graphics.DrawLine(outerPen, 0, pnlHeader.Height - 1, pnlHeader.Width, pnlHeader.Height - 1);
                }
            };

            btnBack = CreateButton("← В меню", pad, S(13), S(104), S(34), WowButtonStyle.DarkIron);
            btnBack.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            btnBack.Visible = false;
            btnBack.Click += delegate { NavigateTo(AppView.Home, true); };
            pnlHeader.Controls.Add(btnBack);

            lblBrand = new Label
            {
                Text = "<Близкие Тралла>",
                Font = new Font("Georgia", 13.5f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(pad, S(12)),
                Size = new Size(S(212), S(36)),
                Cursor = Cursors.Hand
            };
            lblBrand.Click += delegate { if (activeView != AppView.Home) NavigateTo(AppView.Home, true); };
            pnlHeader.Controls.Add(lblBrand);

            lblVersion = new Label
            {
                Text = string.Format("v{0}  •  проверка GitHub...", AppUpdater.CurrentVersion),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(pad + S(218), S(15)),
                Size = new Size(S(300), S(30))
            };
            pnlHeader.Controls.Add(lblVersion);

            btnUpdate = CreateButton("Проверить обновления", totalW - pad - S(204), S(13), S(204), S(34), WowButtonStyle.DarkIron);
            btnUpdate.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btnUpdate.Click += BtnUpdate_Click;
            pnlHeader.Controls.Add(btnUpdate);

            btnGithub = CreateButton("GitHub", btnUpdate.Left - S(8) - S(76), S(13), S(76), S(34), WowButtonStyle.DarkIron);
            btnGithub.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo(AppUpdater.RepoUrl) { UseShellExecute = true }); }
                catch { }
            };
            pnlHeader.Controls.Add(btnGithub);

            btnLaunchWow = CreateButton("▶ WoW", btnGithub.Left - S(8) - S(94), S(13), S(94), S(34), WowButtonStyle.HordeCrimson);
            btnLaunchWow.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            btnLaunchWow.Click += BtnLaunchWow_Click;
            pnlHeader.Controls.Add(btnLaunchWow);

            lblHeaderClickerPill = new Label
            {
                Text = "● Кликер (F8)",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = ColGood,
                BackColor = Color.FromArgb(24, 58, 42),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(btnLaunchWow.Left - S(10) - S(132), S(15)),
                Size = new Size(S(132), S(30)),
                Visible = false,
                Cursor = Cursors.Hand
            };
            lblHeaderClickerPill.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var pen = new Pen(ColGood, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, lblHeaderClickerPill.Width - 1, lblHeaderClickerPill.Height - 1);
                }
            };
            lblHeaderClickerPill.Click += delegate { NavigateTo(AppView.Clicker, true); };
            pnlHeader.Controls.Add(lblHeaderClickerPill);

            this.Controls.Add(pnlHeader);

            // Body container
            pnlBody = new Panel
            {
                BackColor = ColBg,
                Location = new Point(0, headerH),
                Size = new Size(totalW, bodyH)
            };
            this.Controls.Add(pnlBody);

            pnlHome = new WowPanel
            {
                TopColor = Color.FromArgb(20, 17, 16),
                BottomColor = ColBg,
                DpiScale = dpiScale,
                Dock = DockStyle.Fill
            };
            pnlHome.Paint += delegate(object s, PaintEventArgs e)
            {
                WowGraphics.DrawHeroBackdrop(e.Graphics, pnlHome.ClientRectangle, dpiScale);
            };

            pnlViewAddons = new Panel { BackColor = ColBg, Dock = DockStyle.Fill, Visible = false };
            pnlViewFonts = new Panel { BackColor = ColBg, Dock = DockStyle.Fill, Visible = false };
            pnlViewMacros = new Panel { BackColor = ColBg, Dock = DockStyle.Fill, Visible = false };
            pnlViewTweaks = new Panel { BackColor = ColBg, Dock = DockStyle.Fill, Visible = false };
            pnlViewIcons = new Panel { BackColor = ColBg, Dock = DockStyle.Fill, Visible = false };
            pnlViewClicker = new Panel { BackColor = ColBg, Dock = DockStyle.Fill, Visible = false };
            pnlViewWritRoute = new Panel { BackColor = ColBg, Dock = DockStyle.Fill, Visible = false };

            pnlBody.Controls.Add(pnlHome);
            pnlBody.Controls.Add(pnlViewAddons);
            pnlBody.Controls.Add(pnlViewFonts);
            pnlBody.Controls.Add(pnlViewMacros);
            pnlBody.Controls.Add(pnlViewTweaks);
            pnlBody.Controls.Add(pnlViewIcons);
            pnlBody.Controls.Add(pnlViewClicker);
            pnlBody.Controls.Add(pnlViewWritRoute);

            BuildHomeView();
            BuildCleanerView();
            BuildFontsView();
            BuildMacrosView();
            BuildTweaksView();
            BuildIconsView();
            BuildClickerView();
            BuildWritRouteView();

            this.ClientSize = new Size(totalW, headerH + bodyH);
            this.ResumeLayout(false);
        }

        private void SetupTrayIcon()
        {
            var menu = new ContextMenuStrip();
            var mOpen = new ToolStripMenuItem("Открыть «Близкие Тралла»");
            mOpen.Click += delegate { RestoreFromTray(); };
            menu.Items.Add(mOpen);

            trayClickerMenuItem = new ToolStripMenuItem("Запустить кликер (F8)");
            trayClickerMenuItem.Click += delegate
            {
                if (clickIsRunning) StopClicker();
                else StartClicker();
            };
            menu.Items.Add(trayClickerMenuItem);

            menu.Items.Add(new ToolStripSeparator());
            var mExit = new ToolStripMenuItem("Выход");
            mExit.Click += delegate { this.Close(); };
            menu.Items.Add(mExit);

            trayIcon = new NotifyIcon
            {
                Text = "Близкие Тралла — WoW Forever Toolkit",
                Visible = false,
                ContextMenuStrip = menu
            };
            trayIcon.DoubleClick += delegate { RestoreFromTray(); };
        }

        private void RestoreFromTray()
        {
            this.Show();
            if (this.WindowState == FormWindowState.Minimized)
            {
                this.WindowState = FormWindowState.Normal;
            }
            this.Activate();
            if (trayIcon != null && !clickIsRunning)
            {
                trayIcon.Visible = false;
            }
        }

        private void OnFormResize(object sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Minimized &&
                clickIsRunning &&
                chkClickTray != null && chkClickTray.Checked &&
                trayIcon != null)
            {
                trayIcon.Visible = true;
                this.Hide();
            }
        }

        private async void BtnLaunchWow_Click(object sender, EventArgs e)
        {
            btnLaunchWow.Enabled = false;
            string wowDir = await ResolveWowDirAsync();
            btnLaunchWow.Enabled = true;

            if (string.IsNullOrEmpty(wowDir) || !Directory.Exists(wowDir))
            {
                MessageBox.Show(this, "Папка World of Warcraft (_forever_) не найдена.\nУкажите её в любом разделе или в HD-иконках.", "Клиент не найден", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string exePath = Path.Combine(wowDir, "Wow.exe");
            if (!File.Exists(exePath))
            {
                MessageBox.Show(this, "Файл Wow.exe не найден в папке:\n" + wowDir, "Wow.exe не найден", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = exePath,
                    WorkingDirectory = wowDir,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось запустить Wow.exe:\n" + ex.Message, "Ошибка запуска", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task<string> ResolveWowDirAsync()
        {
            if (!string.IsNullOrEmpty(cachedWowDir) && Directory.Exists(cachedWowDir))
            {
                return cachedWowDir;
            }
            if (!string.IsNullOrWhiteSpace(initialPathArg) && Directory.Exists(initialPathArg))
            {
                cachedWowDir = IconsCore.NormalizeWowDir(initialPathArg);
                return cachedWowDir;
            }
            if (!string.IsNullOrEmpty(userSettings.LastWowDir) && Directory.Exists(userSettings.LastWowDir))
            {
                cachedWowDir = userSettings.LastWowDir;
                return cachedWowDir;
            }
            string detected = await Task.Run(() => IconsCore.DetectWowForeverDir());
            if (!string.IsNullOrEmpty(detected)) cachedWowDir = detected;
            return cachedWowDir;
        }

        private void UpdateHeaderLayout()
        {
            bool onHome = (activeView == AppView.Home);
            btnBack.Visible = !onHome;
            int brandX = onHome ? pad : (pad + S(112));
            int brandW = S(210);
            lblBrand.Location = new Point(brandX, S(12));
            lblBrand.Size = new Size(brandW, S(36));

            int verX = brandX + brandW + S(8);
            int rightLimit = lblHeaderClickerPill.Visible
                ? lblHeaderClickerPill.Left - S(8)
                : btnLaunchWow.Left - S(10);
            lblVersion.Location = new Point(verX, S(15));
            lblVersion.Size = new Size(Math.Max(S(110), rightLimit - verX), S(30));

            if (onHome) this.Text = "Близкие Тралла — Набор утилит для WoW Forever";
            else if (activeView == AppView.Addons) this.Text = "Близкие Тралла — Очистка аддонов";
            else if (activeView == AppView.Fonts) this.Text = "Близкие Тралла — Шрифты и кириллица";
            else if (activeView == AppView.Macros) this.Text = "Близкие Тралла — Калькулятор макросов";
            else if (activeView == AppView.Tweaks) this.Text = "Близкие Тралла — FPS, CVar и Бэкап WTF";
            else if (activeView == AppView.Icons) this.Text = "Близкие Тралла — HD-иконки (256x256)";
            else if (activeView == AppView.Clicker) this.Text = "Близкие Тралла — Фоновый Enter-кликер";
            else if (activeView == AppView.WritRoute) this.Text = "Близкие Тралла — Маршрут торговцев (OrgrimmarWritRoute)";
        }

        private void NavigateTo(AppView view, bool triggerLazyInit)
        {
            activeView = view;
            pnlHome.Visible = (view == AppView.Home);
            pnlViewAddons.Visible = (view == AppView.Addons);
            pnlViewFonts.Visible = (view == AppView.Fonts);
            pnlViewMacros.Visible = (view == AppView.Macros);
            pnlViewTweaks.Visible = (view == AppView.Tweaks);
            pnlViewIcons.Visible = (view == AppView.Icons);
            pnlViewClicker.Visible = (view == AppView.Clicker);
            pnlViewWritRoute.Visible = (view == AppView.WritRoute);

            UpdateHeaderLayout();

            if (triggerLazyInit)
            {
                InitializeActiveViewAsync();
            }
        }

        private void InitializeActiveViewAsync()
        {
            if (activeView == AppView.Addons)
            {
                EnsureAddonsInitializedAsync();
            }
            else if (activeView == AppView.Fonts)
            {
                if (activeFontSubTab == 0) EnsureFontsInitializedAsync();
                else EnsureClientFontsInitializedAsync();
            }
            else if (activeView == AppView.Macros)
            {
                EnsureMacrosInitializedAsync();
            }
            else if (activeView == AppView.Tweaks)
            {
                EnsureTweaksInitializedAsync();
            }
            else if (activeView == AppView.Icons)
            {
                EnsureIconsInitializedAsync();
            }
            else if (activeView == AppView.Clicker)
            {
                EnsureClickerInitializedAsync();
            }
            else if (activeView == AppView.WritRoute)
            {
                EnsureWritRouteInitializedAsync();
            }
        }

        // ==================== HOME HUB (3x2 + WRIT ROUTE BANNER) ====================
        private void BuildHomeView()
        {
            var lblHero = new Label
            {
                Text = "<Близкие Тралла>",
                Font = new Font("Georgia", 21.5f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(pad, S(10)),
                Size = new Size(innerW, S(40))
            };
            pnlHome.Controls.Add(lblHero);

            var lblSubHero = new Label
            {
                Text = "Гильдейский лаунчер утилит для World of Warcraft Forever — выберите раздел",
                Font = new Font("Segoe UI", 9.6f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(pad, S(50)),
                Size = new Size(innerW, S(22))
            };
            pnlHome.Controls.Add(lblSubHero);

            int gapX = S(20);
            int gapY = S(12);
            int cardW = S(328); // 3 * 328 + 2 * 20 = 1024 = innerW
            int cardH = S(186);
            int startX = pad;
            int row1Y = S(80);
            int row2Y = row1Y + cardH + gapY;
            int bannerY = row2Y + cardH + gapY;
            int bannerH = S(92);

            // Row 1
            pnlHome.Controls.Add(CreateLauncherCard(
                startX, row1Y, cardW, cardH,
                WowPalette.HordeCrimson, WowIconKind.AddonsShield,
                "АДДОНЫ", "Очистка аддонов",
                "Поиск дублей (-main), конфликтов и схожих функций.",
                "• Бэкап и откат в 1 клик",
                "Открыть очистку →", WowButtonStyle.HordeCrimson,
                delegate { NavigateTo(AppView.Addons, true); },
                null));

            pnlHome.Controls.Add(CreateLauncherCard(
                startX + cardW + gapX, row1Y, cardW, cardH,
                WowPalette.ArcaneViolet, WowIconKind.CyrillicRune,
                "ШРИФТЫ • □□□", "Шрифты и кириллица",
                "Убирает квадратики в аддонах, спецсимволы и ставит единый шрифт.",
                "• ARIALN, символы и откат",
                "Открыть шрифты →", WowButtonStyle.Arcane,
                delegate { NavigateTo(AppView.Fonts, true); },
                null));

            pnlHome.Controls.Add(CreateLauncherCard(
                startX + (cardW + gapX) * 2, row1Y, cardW, cardH,
                WowPalette.AmberGold, WowIconKind.MacroScroll,
                "9 КЛАССОВ • СЕРИИ • КНИГА", "Калькулятор макросов",
                "Книга заклинаний, частые макросы, кастсеквенс и запись в игру.",
                "• Кастсеквенс + 63 макроса",
                "Открыть калькулятор →", WowButtonStyle.AmberGold,
                delegate { NavigateTo(AppView.Macros, true); },
                null));

            // Row 2
            pnlHome.Controls.Add(CreateLauncherCard(
                startX, row2Y, cardW, cardH,
                WowPalette.CopperFlame, WowIconKind.TweaksGear,
                "ПРОИЗВОДИТЕЛЬНОСТЬ", "FPS, CVar и Бэкап WTF",
                "Твики Config.wtf (FPS/фон), чистка Cache/Logs и ZIP-бэкап WTF.",
                "• Откат и снапшоты в ZIP",
                "Открыть твикер →", WowButtonStyle.Copper,
                delegate { NavigateTo(AppView.Tweaks, true); },
                null));

            pnlHome.Controls.Add(CreateLauncherCard(
                startX + cardW + gapX, row2Y, cardW, cardH,
                WowPalette.SapphireTeal, WowIconKind.HdCrystal,
                "ГРАФИКА 256×256", "HD-иконки Forever",
                "Чёткие 256×256 иконки forever-icons (чёрная или рамка Blizzard).",
                "• Настройка текстур Config.wtf",
                "Открыть установщик →", WowButtonStyle.Teal,
                delegate { NavigateTo(AppView.Icons, true); },
                null));

            pnlHome.Controls.Add(CreateLauncherCard(
                startX + (cardW + gapX) * 2, row2Y, cardW, cardH,
                WowPalette.FelEmerald, WowIconKind.ClickerKey,
                "АВТОМАТИЗАЦИЯ", "Фоновый Enter-кликер",
                "Отправка Enter в окно WoW в фоне (Alt-Tab) + трей.",
                "Остановлен  •  Клавиша: F8",
                "Открыть кликер →", WowButtonStyle.Emerald,
                delegate { NavigateTo(AppView.Clicker, true); },
                delegate(Label metaLbl) { lblHomeClickerState = metaLbl; }));

            // Featured full-width banner card for embedded OrgrimmarWritRoute addon
            var writBanner = new WowPanel
            {
                UseCardFrame = true,
                DrawCornerOrnaments = true,
                DrawAccentBar = true,
                AccentColor = WowPalette.GoldBright,
                TopColor = Color.FromArgb(40, 32, 20),
                BottomColor = WowPalette.CardBot,
                DpiScale = dpiScale,
                Location = new Point(startX, bannerY),
                Size = new Size(innerW, bannerH),
                Cursor = Cursors.Hand
            };
            var writSlotRect = new Rectangle(S(16), S(22), S(48), S(48));
            writBanner.Paint += delegate(object s, PaintEventArgs e)
            {
                WowGraphics.DrawMedallion(e.Graphics, writSlotRect, WowIconKind.MacroScroll, WowPalette.AmberGold, writBanner.IsHovered, dpiScale);
            };
            int bx = S(78);
            int bw = innerW - bx - S(300);
            writBanner.Controls.Add(new Label
            {
                Text = "ГИЛЬДЕЙСКИЙ АДДОН  •  РЕПУТАЦИЯ ТОРГОВЦЕВ  •  ВШИТ В .EXE",
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
                ForeColor = WowPalette.GoldMuted,
                BackColor = Color.Transparent,
                Location = new Point(bx, S(12)),
                Size = new Size(bw, S(16)),
                Cursor = Cursors.Hand
            });
            writBanner.Controls.Add(new Label
            {
                Text = "Маршрут торговцев (OrgrimmarWritRoute v1.5.0)",
                Font = new Font("Georgia", 11.2f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(bx, S(30)),
                Size = new Size(bw, S(24)),
                Cursor = Cursors.Hand
            });
            writBanner.Controls.Add(new Label
            {
                Text = "Пошаговый гайд (0→3: ящики, 3 заказа, маршрут), скуп на АХ, установка и Вкл/Выкл в WoW + зависимости.",
                Font = new Font("Segoe UI", 8.7f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(bx, S(56)),
                Size = new Size(bw, S(24)),
                Cursor = Cursors.Hand
            });
            lblHomeWritStatus = new Label
            {
                Text = "Проверка клиента WoW...",
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleRight,
                Location = new Point(innerW - S(296), S(14)),
                Size = new Size(S(280), S(22)),
                Cursor = Cursors.Hand
            };
            writBanner.Controls.Add(lblHomeWritStatus);

            var btnOpenWrit = CreateButton("Управлять аддоном →", innerW - S(226), S(42), S(210), S(36), WowButtonStyle.AmberGold);
            btnOpenWrit.Font = new Font("Segoe UI", 9.3f, FontStyle.Bold);
            btnOpenWrit.Click += delegate { NavigateTo(AppView.WritRoute, true); };
            writBanner.Controls.Add(btnOpenWrit);
            writBanner.Click += delegate { NavigateTo(AppView.WritRoute, true); };
            foreach (Control ch in writBanner.Controls)
            {
                if (ch != btnOpenWrit) ch.Click += delegate { NavigateTo(AppView.WritRoute, true); };
            }
            pnlHome.Controls.Add(writBanner);

            var lblHomeFoot = new Label
            {
                Text = string.Format("Гильдия <Близкие Тралла>   •   v{0}   •   Мгновенный запуск   •   Автоматическое резервное копирование", AppUpdater.CurrentVersion),
                Font = new Font("Segoe UI", 8.6f, FontStyle.Regular),
                ForeColor = WowPalette.GoldMuted,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(pad, bannerY + bannerH + S(10)),
                Size = new Size(innerW, S(22))
            };
            pnlHome.Controls.Add(lblHomeFoot);
        }

        private Panel CreateLauncherCard(
            int x, int y, int w, int h,
            Color accentColor, WowIconKind iconKind,
            string tag, string title,
            string description, string metaLine,
            string buttonText, WowButtonStyle buttonStyle,
            Action onOpen, Action<Label> captureMetaLabel)
        {
            var card = new WowPanel
            {
                UseCardFrame = true,
                DrawCornerOrnaments = true,
                DrawAccentBar = true,
                AccentColor = accentColor,
                TopColor = WowPalette.CardTop,
                BottomColor = WowPalette.CardBot,
                DpiScale = dpiScale,
                Location = new Point(x, y),
                Size = new Size(w, h),
                Cursor = Cursors.Hand
            };

            int slotPx = S(46);
            int padCard = S(14);

            var slotRect = new Rectangle(padCard, S(16), slotPx, slotPx);
            card.Paint += delegate(object s, PaintEventArgs e)
            {
                WowGraphics.DrawMedallion(e.Graphics, slotRect, iconKind, accentColor, card.IsHovered, dpiScale);
            };

            int textX = padCard + slotPx + S(12);
            int textW = w - textX - padCard;

            var lblTag = new Label
            {
                Text = tag,
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
                ForeColor = WowPalette.GoldMuted,
                BackColor = Color.Transparent,
                Location = new Point(textX, S(14)),
                Size = new Size(textW, S(18)),
                Cursor = Cursors.Hand
            };
            card.Controls.Add(lblTag);

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Georgia", 10.6f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(textX, S(34)),
                Size = new Size(textW, S(36)),
                Cursor = Cursors.Hand
            };
            card.Controls.Add(lblTitle);

            var lblDesc = new Label
            {
                Text = description,
                Font = new Font("Segoe UI", 8.7f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(padCard, S(76)),
                Size = new Size(w - padCard * 2, S(54)),
                Cursor = Cursors.Hand
            };
            card.Controls.Add(lblDesc);

            var lblMeta = new Label
            {
                Text = metaLine,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(padCard, S(134)),
                Size = new Size(w - padCard * 2, S(22)),
                Cursor = Cursors.Hand
            };
            card.Controls.Add(lblMeta);
            if (captureMetaLabel != null) captureMetaLabel(lblMeta);

            WowButton btn = CreateButton(buttonText, padCard, h - S(52), w - padCard * 2, S(36), buttonStyle);
            btn.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            btn.Click += delegate { onOpen(); };
            card.Controls.Add(btn);

            EventHandler enterH = delegate
            {
                if (!card.IsHovered) { card.IsHovered = true; card.Invalidate(); }
            };
            EventHandler leaveH = delegate
            {
                Point pt = card.PointToClient(Cursor.Position);
                if (card.ClientRectangle.Contains(pt)) return;
                if (card.IsHovered) { card.IsHovered = false; card.Invalidate(); }
            };
            EventHandler clickH = delegate { onOpen(); };

            card.MouseEnter += enterH;
            card.MouseLeave += leaveH;
            card.Click += clickH;
            Control[] children = new Control[] { lblTag, lblTitle, lblDesc, lblMeta };
            for (int i = 0; i < children.Length; i++)
            {
                children[i].MouseEnter += enterH;
                children[i].MouseLeave += leaveH;
                children[i].Click += clickH;
            }
            btn.MouseEnter += enterH;
            btn.MouseLeave += leaveH;

            return card;
        }

        // ==================== SHARED CLIENT PATH DETECTION (ASYNC) ====================
        private async Task<List<string>> GetOrDetectClientsAsync()
        {
            if (cachedClients != null && cachedClients.Count > 0)
            {
                return new List<string>(cachedClients);
            }

            List<string> detected = await Task.Run(() => AnalyzerEngine.DetectWowAddOnsDirs());
            string normInit = !string.IsNullOrEmpty(initialAddOnsArg)
                ? AnalyzerEngine.NormalizeAddOnsDir(initialAddOnsArg)
                : null;

            if (!string.IsNullOrEmpty(normInit) && Directory.Exists(normInit) &&
                !detected.Any(d => string.Equals(d, normInit, StringComparison.OrdinalIgnoreCase)))
            {
                detected.Insert(0, normInit);
            }

            cachedClients = detected;
            return new List<string>(detected);
        }

        // ==================== VIEW 1: ADDON CLEANER ====================
        private void BuildCleanerView()
        {
            int y = S(14);

            var lblClient = new Label
            {
                Text = "Папка AddOns:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ColGold,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(pad, y + S(2)),
                Size = new Size(S(118), S(28))
            };
            pnlViewAddons.Controls.Add(lblClient);

            cmbClients = new ComboBox
            {
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(pad + S(122), y + S(1)),
                Size = new Size(innerW - S(368), S(30))
            };
            cmbClients.SelectedIndexChanged += async delegate
            {
                if (suppressClientSelectionChanged) return;
                string picked = AnalyzerEngine.NormalizeAddOnsDir(cmbClients.Text);
                if (!string.IsNullOrEmpty(picked) && Directory.Exists(picked) &&
                    !string.Equals(picked, currentAddOnsDir, StringComparison.OrdinalIgnoreCase))
                {
                    currentAddOnsDir = picked;
                    await ScanCurrentDirectoryAsync();
                }
            };
            pnlViewAddons.Controls.Add(cmbClients);

            btnAoBrowse = CreateButton("Обзор...", pad + innerW - S(236), y, S(108), S(32), WowButtonStyle.DarkIron);
            btnAoBrowse.Click += BtnAoBrowse_Click;
            pnlViewAddons.Controls.Add(btnAoBrowse);

            btnAoScan = CreateButton("Сканировать", pad + innerW - S(120), y, S(120), S(32), WowButtonStyle.Teal);
            btnAoScan.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnAoScan.Click += async delegate { await ScanCurrentDirectoryAsync(); };
            pnlViewAddons.Controls.Add(btnAoScan);
            y += S(38);

            lblAoSummary = new Label
            {
                Text = "Выберите папку AddOns для анализа...",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(pad, y),
                Size = new Size(innerW, S(24))
            };
            pnlViewAddons.Controls.Add(lblAoSummary);
            y += S(26);

            int splitH = S(452);
            int leftW = S(352);
            int rightX = pad + leftW + S(14);
            int rightW = innerW - leftW - S(14);

            lstGroups = new ListBox
            {
                BackColor = ColCard,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = S(64),
                Location = new Point(pad, y),
                Size = new Size(leftW, splitH),
                IntegralHeight = false
            };
            lstGroups.DrawItem += LstGroups_DrawItem;
            lstGroups.SelectedIndexChanged += delegate
            {
                int idx = lstGroups.SelectedIndex;
                if (idx >= 0 && idx < allGroups.Count) SelectGroup(allGroups[idx]);
            };
            pnlViewAddons.Controls.Add(lstGroups);
            Win32.EnableDarkScrollBar(lstGroups.Handle);

            WowPanel pnlReason = CreateCard(rightX, y, rightW, S(138), true, WowPalette.GoldBright);
            lblGroupTitle = new Label
            {
                Text = "Выберите группу слева",
                Font = new Font("Georgia", 11.2f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(10)),
                Size = new Size(rightW - S(28), S(26))
            };
            pnlReason.Controls.Add(lblGroupTitle);

            txtReason = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(27, 23, 20),
                ForeColor = ColText,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                Location = new Point(S(14), S(40)),
                Size = new Size(rightW - S(28), S(52)),
                TabStop = false
            };
            pnlReason.Controls.Add(txtReason);

            btnClearGroup = CreateButton("Снять отметки в группе", S(14), S(98), S(204), S(30), WowButtonStyle.DarkIron);
            btnClearGroup.Click += BtnClearGroup_Click;
            pnlReason.Controls.Add(btnClearGroup);

            btnKeepRuOnly = CreateButton("Оставить только ruRU (убрать EN)", S(228), S(98), S(262), S(30), WowButtonStyle.Teal);
            btnKeepRuOnly.Visible = false;
            btnKeepRuOnly.Click += BtnKeepRuOnly_Click;
            pnlReason.Controls.Add(btnKeepRuOnly);

            pnlViewAddons.Controls.Add(pnlReason);

            pnlCards = new Panel
            {
                BackColor = ColBg,
                AutoScroll = true,
                Location = new Point(rightX, y + S(146)),
                Size = new Size(rightW, splitH - S(146))
            };
            pnlViewAddons.Controls.Add(pnlCards);
            Win32.EnableDarkScrollBar(pnlCards.Handle);

            y += splitH + S(12);

            chkBackup = new CheckBox
            {
                Text = "Переносить в папку _AddOnsBackup вместо безвозвратного удаления",
                Checked = true,
                ForeColor = ColText,
                BackColor = ColBg,
                Location = new Point(pad, y + S(6)),
                Size = new Size(S(500), S(26))
            };
            pnlViewAddons.Controls.Add(chkBackup);

            btnRestore = CreateButton("Восстановить из бэкапа...", pad + innerW - S(498), y, S(220), S(36), WowButtonStyle.DarkIron);
            btnRestore.Click += BtnRestore_Click;
            pnlViewAddons.Controls.Add(btnRestore);

            btnApply = CreateButton("Удалить выбранные (0 шт.)", pad + innerW - S(268), y, S(268), S(36), WowButtonStyle.HordeCrimson);
            btnApply.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnApply.Enabled = false;
            btnApply.Click += BtnApply_Click;
            pnlViewAddons.Controls.Add(btnApply);
            y += S(42);

            lblAoBottom = new Label
            {
                Text = "Отмечайте ненужные аддоны или жмите «Оставить только этот». Подмодули переносятся автоматически вместе с основным аддоном.",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(pad, y),
                Size = new Size(innerW, S(22))
            };
            pnlViewAddons.Controls.Add(lblAoBottom);
        }

        private async void EnsureAddonsInitializedAsync()
        {
            if (addonsInitialized) return;
            addonsInitialized = true;

            lblAoSummary.ForeColor = ColWarn;
            lblAoSummary.Text = "Поиск клиентов World of Warcraft...";
            btnAoScan.Enabled = false;
            btnAoBrowse.Enabled = false;

            List<string> detected = await GetOrDetectClientsAsync();
            if (this.IsDisposed) return;

            suppressClientSelectionChanged = true;
            try
            {
                cmbClients.Items.Clear();
                for (int i = 0; i < detected.Count; i++) cmbClients.Items.Add(detected[i]);

                string normInit = !string.IsNullOrEmpty(initialAddOnsArg)
                    ? AnalyzerEngine.NormalizeAddOnsDir(initialAddOnsArg)
                    : null;

                if (!string.IsNullOrEmpty(normInit) && Directory.Exists(normInit))
                {
                    currentAddOnsDir = normInit;
                    cmbClients.Text = normInit;
                }
                else if (detected.Count > 0)
                {
                    currentAddOnsDir = detected[0];
                    cmbClients.SelectedIndex = 0;
                }
            }
            finally
            {
                suppressClientSelectionChanged = false;
            }

            btnAoScan.Enabled = true;
            btnAoBrowse.Enabled = true;

            if (!string.IsNullOrEmpty(currentAddOnsDir) && Directory.Exists(currentAddOnsDir))
            {
                await ScanCurrentDirectoryAsync();
            }
            else
            {
                lblAoSummary.ForeColor = ColMuted;
                lblAoSummary.Text = "Клиенты WoW автоматически не найдены. Нажмите «Обзор...» и укажите папку AddOns.";
            }
        }

        private async void BtnAoBrowse_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Выберите папку игры WoW (например World of Warcraft\\_forever_) или папку Interface\\AddOns";
                dlg.ShowNewFolderButton = false;
                if (!string.IsNullOrEmpty(currentAddOnsDir) && Directory.Exists(currentAddOnsDir))
                {
                    dlg.SelectedPath = currentAddOnsDir;
                }
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    string resolved = AnalyzerEngine.NormalizeAddOnsDir(dlg.SelectedPath);
                    if (!Directory.Exists(resolved))
                    {
                        MessageBox.Show(this, "Не удалось найти Interface\\AddOns в выбранной папке.", "Папка не найдена", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    suppressClientSelectionChanged = true;
                    try
                    {
                        currentAddOnsDir = resolved;
                        if (!cmbClients.Items.Contains(resolved)) cmbClients.Items.Insert(0, resolved);
                        cmbClients.Text = resolved;
                    }
                    finally
                    {
                        suppressClientSelectionChanged = false;
                    }
                    await ScanCurrentDirectoryAsync();
                }
            }
        }

        private async Task ScanCurrentDirectoryAsync()
        {
            string dir = AnalyzerEngine.NormalizeAddOnsDir(cmbClients.Text);
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                MessageBox.Show(this, "Укажите существующую папку AddOns.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            currentAddOnsDir = dir;
            addonsScanning = true;
            int mySeq = Interlocked.Increment(ref addonsScanSeq);

            btnAoScan.Enabled = false;
            btnAoBrowse.Enabled = false;
            cmbClients.Enabled = false;
            btnApply.Enabled = false;
            btnRestore.Enabled = false;
            lblAoSummary.ForeColor = ColWarn;
            lblAoSummary.Text = "Сканирование аддонов...";

            long lastUiTick = 0;
            List<AddonInfo> scannedAddons = null;
            List<ConflictGroup> scannedGroups = null;
            Exception scanErr = null;

            await Task.Run(delegate
            {
                try
                {
                    scannedAddons = AnalyzerEngine.ScanAddOns(dir, delegate(int cur, int tot, string name)
                    {
                        if (mySeq != addonsScanSeq) return;
                        long nowTick = Environment.TickCount;
                        if (cur == 1 || cur == tot || Math.Abs(nowTick - lastUiTick) >= 75)
                        {
                            lastUiTick = nowTick;
                            if (!this.IsDisposed && this.IsHandleCreated)
                            {
                                this.BeginInvoke((Action)delegate
                                {
                                    if (this.IsDisposed || mySeq != addonsScanSeq) return;
                                    lblAoSummary.Text = string.Format("Сканирование аддонов: {0} / {1} ({2})...", cur, tot, name);
                                });
                            }
                        }
                    });
                    if (mySeq == addonsScanSeq)
                    {
                        if (!this.IsDisposed && this.IsHandleCreated)
                        {
                            this.BeginInvoke((Action)delegate
                            {
                                if (this.IsDisposed || mySeq != addonsScanSeq) return;
                                lblAoSummary.Text = "Анализ конфликтов, команд и дублей...";
                            });
                        }
                        scannedGroups = AnalyzerEngine.AnalyzeConflicts(scannedAddons);
                    }
                }
                catch (Exception ex) { scanErr = ex; }
            });

            if (this.IsDisposed || mySeq != addonsScanSeq) return;

            addonsScanning = false;
            btnAoScan.Enabled = true;
            btnAoBrowse.Enabled = true;
            cmbClients.Enabled = true;
            btnRestore.Enabled = true;

            if (scanErr != null)
            {
                lblAoSummary.ForeColor = ColErr;
                lblAoSummary.Text = "Ошибка сканирования: " + scanErr.Message;
                return;
            }

            allAddons = scannedAddons ?? new List<AddonInfo>();
            allGroups = scannedGroups ?? new List<ConflictGroup>();

            lstGroups.BeginUpdate();
            lstGroups.Items.Clear();
            for (int i = 0; i < allGroups.Count; i++) lstGroups.Items.Add(allGroups[i]);
            lstGroups.EndUpdate();

            if (allGroups.Count > 0)
            {
                lstGroups.SelectedIndex = 0;
            }
            else
            {
                selectedGroup = null;
                lblGroupTitle.Text = "Конфликтов и дублей не найдено";
                txtReason.Text = "В выбранной папке AddOns все основные аддоны выглядят уникальными и совместимыми.";
                btnKeepRuOnly.Visible = false;
                pnlCards.Controls.Clear();
            }

            lblAoSummary.ForeColor = ColMuted;
            RefreshAddonTotals();
        }

        private void LstGroups_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= lstGroups.Items.Count) return;
            var g = lstGroups.Items[e.Index] as ConflictGroup;
            if (g == null) return;

            bool isSelected = (e.State & DrawItemState.Selected) != 0;
            Color bg = isSelected
                ? Color.FromArgb(48, 39, 32)
                : (e.Index % 2 == 0 ? WowPalette.CardBot : Color.FromArgb(27, 23, 20));
            using (var br = new SolidBrush(bg)) e.Graphics.FillRectangle(br, e.Bounds);
            using (var sep = new Pen(WowPalette.BorderBronze, 1)) e.Graphics.DrawLine(sep, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);

            if (isSelected)
            {
                using (var accent = new SolidBrush(ColGold))
                {
                    e.Graphics.FillRectangle(accent, e.Bounds.Left, e.Bounds.Top, S(3), e.Bounds.Height - 1);
                }
            }

            string badgeText;
            Color badgeCol;
            if (g.Severity == ConflictSeverity.ExactDuplicate) { badgeText = "ДУБЛЬ"; badgeCol = BadgeExact; }
            else if (g.Severity == ConflictSeverity.DirectConflict) { badgeText = "КОНФЛИКТ"; badgeCol = BadgeConflict; }
            else if (g.Severity == ConflictSeverity.FunctionalOverlap) { badgeText = "ФУНКЦИЯ"; badgeCol = BadgeFunc; }
            else { badgeText = "ОЧИСТКА"; badgeCol = BadgeLocale; }

            int padX = e.Bounds.Left + S(10);
            int badgeW = S(84);
            int badgeH = S(20);
            var badgeRect = new Rectangle(padX, e.Bounds.Top + S(8), badgeW, badgeH);
            using (var bBr = new SolidBrush(badgeCol)) e.Graphics.FillRectangle(bBr, badgeRect);
            using (var bPen = new Pen(Color.FromArgb(90, 255, 224, 150), 1)) e.Graphics.DrawRectangle(bPen, badgeRect);
            using (var bFont = new Font("Segoe UI", 7.8f, FontStyle.Bold))
            {
                TextRenderer.DrawText(e.Graphics, badgeText, bFont, badgeRect, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }

            int markedCount = g.Members.Count(m => m.MarkedForRemoval);
            long totalBytes = g.Members.Sum(m => m.GetTotalSizeWithChildren());
            string rightMeta = markedCount > 0
                ? string.Format("{0} шт. | {1:F1} МБ | уд: {2}", g.Members.Count, totalBytes / (1024.0 * 1024.0), markedCount)
                : string.Format("{0} шт. | {1:F1} МБ", g.Members.Count, totalBytes / (1024.0 * 1024.0));

            var metaRect = new Rectangle(padX + badgeW + S(8), e.Bounds.Top + S(8), e.Bounds.Width - badgeW - S(26), badgeH);
            using (var mFont = new Font("Segoe UI", 8.2f, FontStyle.Regular))
            {
                TextRenderer.DrawText(e.Graphics, rightMeta, mFont, metaRect,
                    markedCount > 0 ? Color.FromArgb(245, 130, 138) : ColMuted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }

            var titleRect = new Rectangle(padX, e.Bounds.Top + S(34), e.Bounds.Width - S(20), S(24));
            using (var tFont = new Font("Segoe UI", 9.2f, FontStyle.Bold))
            {
                TextRenderer.DrawText(e.Graphics, g.Title, tFont, titleRect, isSelected ? ColGold : ColText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            }
        }

        private void SelectGroup(ConflictGroup g)
        {
            selectedGroup = g;
            lblGroupTitle.Text = g.Title;
            txtReason.Text = g.Reason;
            btnKeepRuOnly.Visible = g.IsBilingualPack;
            RenderGroupCards();
        }

        private void RenderGroupCards()
        {
            pnlCards.SuspendLayout();
            pnlCards.Controls.Clear();
            if (selectedGroup == null) { pnlCards.ResumeLayout(); return; }

            int cardW = pnlCards.ClientSize.Width - S(22);
            int curY = S(4);
            for (int i = 0; i < selectedGroup.Members.Count; i++)
            {
                Panel card = BuildAddonCard(selectedGroup.Members[i], cardW, curY);
                pnlCards.Controls.Add(card);
                curY += card.Height + S(10);
            }
            pnlCards.ResumeLayout();
        }

        private Panel BuildAddonCard(AddonInfo addon, int width, int topY)
        {
            int cardH = S(146);
            var card = new WowPanel
            {
                UseCardFrame = true,
                DrawCornerOrnaments = false,
                IsMarkedDanger = addon.MarkedForRemoval,
                TopColor = WowPalette.CardTop,
                BottomColor = WowPalette.CardBot,
                DpiScale = dpiScale,
                Location = new Point(0, topY),
                Size = new Size(width, cardH)
            };

            var chkDelete = new CheckBox
            {
                Text = "Удалить",
                Checked = addon.MarkedForRemoval,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                ForeColor = addon.MarkedForRemoval ? Color.FromArgb(255, 136, 142) : ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(10)),
                Size = new Size(S(105), S(24))
            };
            chkDelete.CheckedChanged += delegate
            {
                addon.MarkedForRemoval = chkDelete.Checked;
                card.IsMarkedDanger = addon.MarkedForRemoval;
                chkDelete.ForeColor = addon.MarkedForRemoval ? Color.FromArgb(255, 136, 142) : ColText;
                card.Invalidate();
                lstGroups.Invalidate();
                RefreshAddonTotals();
            };
            card.Controls.Add(chkDelete);

            string sizeStr = string.Format("{0:F2} МБ", addon.GetTotalSizeWithChildren() / (1024.0 * 1024.0));
            string verStr = string.IsNullOrEmpty(addon.Version)
                ? string.Empty
                : ((addon.Version.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? addon.Version : ("v" + addon.Version)) + "  |  ");
            string childStr = addon.ChildModules.Count > 0 ? string.Format("  |  +{0} подмод.", addon.ChildModules.Count) : string.Empty;

            card.Controls.Add(new Label
            {
                Text = string.Format("{0}  ({1})", addon.FolderName, addon.Title),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(122), S(10)),
                Size = new Size(width - S(308), S(24))
            });

            WowButton btnKeepOnly = CreateButton("Оставить только этот", width - S(178), S(8), S(164), S(28), WowButtonStyle.Teal);
            btnKeepOnly.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            btnKeepOnly.Click += delegate
            {
                if (selectedGroup == null) return;
                for (int i = 0; i < selectedGroup.Members.Count; i++)
                {
                    AddonInfo m = selectedGroup.Members[i];
                    m.MarkedForRemoval = !object.ReferenceEquals(m, addon);
                }
                RenderGroupCards();
                lstGroups.Invalidate();
                RefreshAddonTotals();
            };
            card.Controls.Add(btnKeepOnly);

            card.Controls.Add(new Label
            {
                Text = string.Format("{0}{1}  |  Lua: {2}{3}", verStr, sizeStr, addon.LuaFileCount, childStr),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(40)),
                Size = new Size(width - S(28), S(20))
            });

            card.Controls.Add(new Label
            {
                Text = !string.IsNullOrEmpty(addon.Notes) ? addon.Notes : "(В .toc нет описания)",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(62)),
                Size = new Size(width - S(28), S(36))
            });

            var techParts = new List<string>();
            if (addon.MissingDeps.Count > 0) techParts.Add("Нет зависимостей: " + string.Join(", ", addon.MissingDeps.ToArray()));
            if (addon.IsObsoleteStub) techParts.Add("Устарел / заглушка");
            if (addon.SlashCommands.Count > 0) techParts.Add("Команды: " + string.Join(", ", addon.SlashCommands.Take(4).ToArray()));
            if (addon.HookSurfaces.Count > 0) techParts.Add("Хуки: " + string.Join(", ", addon.HookSurfaces.ToArray()));
            if (addon.ChildModules.Count > 0)
            {
                string[] childNames = addon.ChildModules.Take(4).Select(c => c.FolderName).ToArray();
                string more = addon.ChildModules.Count > 4 ? " ..." : string.Empty;
                techParts.Add("Модули: " + string.Join(", ", childNames) + more);
            }

            card.Controls.Add(new Label
            {
                Text = techParts.Count > 0 ? string.Join("  |  ", techParts.ToArray()) : "Отдельные хуки/команды не найдены",
                Font = new Font("Segoe UI", 8.3f, FontStyle.Regular),
                ForeColor = (addon.MissingDeps.Count > 0 || addon.IsObsoleteStub) ? Color.FromArgb(245, 130, 138) : ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(102)),
                Size = new Size(width - S(28), S(36))
            });

            return card;
        }

        private void BtnClearGroup_Click(object sender, EventArgs e)
        {
            if (selectedGroup == null) return;
            for (int i = 0; i < selectedGroup.Members.Count; i++) selectedGroup.Members[i].MarkedForRemoval = false;
            RenderGroupCards();
            lstGroups.Invalidate();
            RefreshAddonTotals();
        }

        private void BtnKeepRuOnly_Click(object sender, EventArgs e)
        {
            if (selectedGroup == null) return;
            for (int i = 0; i < selectedGroup.Members.Count; i++)
            {
                AddonInfo m = selectedGroup.Members[i];
                m.MarkedForRemoval = !m.FolderName.EndsWith("_ruRU", StringComparison.OrdinalIgnoreCase);
            }
            RenderGroupCards();
            lstGroups.Invalidate();
            RefreshAddonTotals();
        }

        private void RefreshAddonTotals()
        {
            List<AddonInfo> markedTop = allAddons.Where(a => a.ParentAddon == null && a.MarkedForRemoval).ToList();
            List<AddonInfo> expanded = BackupManager.ExpandWithChildren(markedTop);
            double markedMb = expanded.Sum(a => a.SizeBytes) / (1024.0 * 1024.0);

            int topCount = allAddons.Count(a => a.ParentAddon == null);
            lblAoSummary.Text = string.Format(
                "Всего папок: {0} (основных: {1})  |  Групп для разбора: {2}  |  Отмечено к удалению: {3} ({4:F1} МБ)",
                allAddons.Count, topCount, allGroups.Count, markedTop.Count, markedMb);

            btnApply.Text = markedTop.Count > 0
                ? string.Format("Удалить выбранные ({0} шт., {1:F1} МБ)", markedTop.Count, markedMb)
                : "Удалить выбранные (0 шт.)";
            btnApply.Enabled = markedTop.Count > 0 && !addonsScanning;
        }

        private async void BtnApply_Click(object sender, EventArgs e)
        {
            List<AddonInfo> markedTop = allAddons.Where(a => a.ParentAddon == null && a.MarkedForRemoval).ToList();
            if (markedTop.Count == 0) return;

            if (BackupManager.IsWowRunning())
            {
                DialogResult running = MessageBox.Show(this,
                    "World of Warcraft сейчас запущен. Перенос/удаление папок на живую может привести к ошибкам до закрытия игры.\n\nПродолжить?",
                    "Игра запущена", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (running != DialogResult.Yes) return;
            }

            List<AddonInfo> allTargets = BackupManager.ExpandWithChildren(markedTop);
            double mb = allTargets.Sum(a => a.SizeBytes) / (1024.0 * 1024.0);
            bool useBackup = chkBackup.Checked;

            string previewList = string.Join(", ", allTargets.Take(12).Select(a => a.FolderName).ToArray());
            if (allTargets.Count > 12) previewList += string.Format(" ... и ещё {0}", allTargets.Count - 12);

            string actionVerb = useBackup ? "Перенести в резервную копию (_AddOnsBackup)" : "БЕЗВОЗВРАТНО УДАЛИТЬ";
            DialogResult confirm = MessageBox.Show(this,
                string.Format("{0} следующие аддоны ({1} папок с учётом подмодулей, {2:F1} МБ)?\n\n{3}",
                    actionVerb, allTargets.Count, mb, previewList),
                "Подтверждение очистки",
                MessageBoxButtons.YesNo,
                useBackup ? MessageBoxIcon.Question : MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            try
            {
                int count = 0;
                string backupDir = await Task.Run(() => BackupManager.BackupAndRemove(currentAddOnsDir, markedTop, useBackup, out count));
                string doneMsg = useBackup
                    ? string.Format("Готово! Перенесено папок: {0}.\nРезервная копия:\n{1}", count, backupDir)
                    : string.Format("Готово! Удалено папок: {0}.", count);

                lblAoBottom.Text = useBackup
                    ? string.Format("Перенесено в бэкап: {0} папок. Можно вернуть кнопкой «Восстановить из бэкапа...».", count)
                    : string.Format("Удалено {0} папок.", count);

                MessageBox.Show(this, doneMsg, "Очистка завершена", MessageBoxButtons.OK, MessageBoxIcon.Information);
                await ScanCurrentDirectoryAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка при очистке аддонов:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnRestore_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(currentAddOnsDir) || !Directory.Exists(currentAddOnsDir))
            {
                MessageBox.Show(this, "Сначала выберите папку AddOns.", "Нет папки", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            List<BackupBatch> batches = BackupManager.ListBackups(currentAddOnsDir);
            if (batches.Count == 0)
            {
                MessageBox.Show(this, "Резервных копий (_AddOnsBackup_*) пока не найдено.", "Бэкапов нет", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var dlg = new RestoreDialog(currentAddOnsDir, batches, dpiScale))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK) await ScanCurrentDirectoryAsync();
            }
        }

        // ==================== VIEW 2: FONTS & CYRILLIC (2 SUBTABS) ====================
        private void BuildFontsView()
        {
            btnSubFontAddons = CreateButton("1. Фикс квадратиков в аддонах (□□□)", pad, S(12), S(350), S(34), WowButtonStyle.Arcane);
            btnSubFontAddons.Font = new Font("Segoe UI", 9.3f, FontStyle.Bold);
            btnSubFontAddons.Click += delegate { SwitchFontSubTab(0, true); };
            pnlViewFonts.Controls.Add(btnSubFontAddons);

            btnSubFontGlobal = CreateButton("2. Глобальный шрифт клиента (Fonts\\)", pad + S(360), S(12), S(350), S(34), WowButtonStyle.DarkIron);
            btnSubFontGlobal.Font = new Font("Segoe UI", 9.3f, FontStyle.Bold);
            btnSubFontGlobal.Click += delegate { SwitchFontSubTab(1, true); };
            pnlViewFonts.Controls.Add(btnSubFontGlobal);

            pnlFontsAddonsSub = new Panel
            {
                BackColor = ColBg,
                Location = new Point(0, S(54)),
                Size = new Size(totalW, bodyH - S(54))
            };
            pnlViewFonts.Controls.Add(pnlFontsAddonsSub);

            pnlFontsGlobalSub = new Panel
            {
                BackColor = ColBg,
                Location = new Point(0, S(54)),
                Size = new Size(totalW, bodyH - S(54)),
                Visible = false
            };
            pnlViewFonts.Controls.Add(pnlFontsGlobalSub);

            BuildFontsAddonsSubView();
            BuildFontsGlobalSubView();
        }

        private void SwitchFontSubTab(int subTab, bool triggerInit)
        {
            activeFontSubTab = (subTab == 1) ? 1 : 0;
            pnlFontsAddonsSub.Visible = (activeFontSubTab == 0);
            pnlFontsGlobalSub.Visible = (activeFontSubTab == 1);
            btnSubFontAddons.ButtonStyle = (activeFontSubTab == 0) ? WowButtonStyle.Arcane : WowButtonStyle.DarkIron;
            btnSubFontGlobal.ButtonStyle = (activeFontSubTab == 1) ? WowButtonStyle.Arcane : WowButtonStyle.DarkIron;

            if (triggerInit && activeView == AppView.Fonts)
            {
                if (activeFontSubTab == 0) EnsureFontsInitializedAsync();
                else EnsureClientFontsInitializedAsync();
            }
        }

        private void BuildFontsAddonsSubView()
        {
            int y = S(4);

            pnlFontsAddonsSub.Controls.Add(new Label
            {
                Text = "Папка AddOns:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ColGold,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(pad, y + S(2)),
                Size = new Size(S(118), S(28))
            });

            cmbFontClients = new ComboBox
            {
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(pad + S(122), y + S(1)),
                Size = new Size(innerW - S(368), S(30))
            };
            cmbFontClients.SelectedIndexChanged += async delegate
            {
                if (suppressClientSelectionChanged) return;
                string picked = AnalyzerEngine.NormalizeAddOnsDir(cmbFontClients.Text);
                if (!string.IsNullOrEmpty(picked) && Directory.Exists(picked) &&
                    !string.Equals(picked, currentFontAddOnsDir, StringComparison.OrdinalIgnoreCase))
                {
                    currentFontAddOnsDir = picked;
                    await ScanFontsDirectoryAsync();
                }
            };
            pnlFontsAddonsSub.Controls.Add(cmbFontClients);

            btnFontBrowse = CreateButton("Обзор...", pad + innerW - S(236), y, S(108), S(32), WowButtonStyle.DarkIron);
            btnFontBrowse.Click += BtnFontBrowse_Click;
            pnlFontsAddonsSub.Controls.Add(btnFontBrowse);

            btnFontScan = CreateButton("Сканировать", pad + innerW - S(120), y, S(120), S(32), WowButtonStyle.Teal);
            btnFontScan.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnFontScan.Click += async delegate { await ScanFontsDirectoryAsync(); };
            pnlFontsAddonsSub.Controls.Add(btnFontScan);
            y += S(38);

            lblFontSummary = new Label
            {
                Text = "Поиск латинских шрифтов и спецсимволов (причина квадратиков □□□)...",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(pad, y),
                Size = new Size(innerW, S(24))
            };
            pnlFontsAddonsSub.Controls.Add(lblFontSummary);
            y += S(28);

            int leftW = S(614);
            int rightX = pad + leftW + S(16);
            int rightW = innerW - leftW - S(16);
            int splitH = S(448);

            btnFontSelectAll = CreateButton("Отметить все", pad, y, S(132), S(28), WowButtonStyle.DarkIron);
            btnFontSelectAll.Click += delegate { SetAllFontChecks(true); };
            pnlFontsAddonsSub.Controls.Add(btnFontSelectAll);

            btnFontSelectNone = CreateButton("Снять все", pad + S(140), y, S(116), S(28), WowButtonStyle.DarkIron);
            btnFontSelectNone.Click += delegate { SetAllFontChecks(false); };
            pnlFontsAddonsSub.Controls.Add(btnFontSelectNone);

            lblFontSelectedCount = new Label
            {
                Text = "Выбрано: 0",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = ColGold,
                TextAlign = ContentAlignment.MiddleRight,
                Location = new Point(pad + S(264), y),
                Size = new Size(leftW - S(264), S(28))
            };
            pnlFontsAddonsSub.Controls.Add(lblFontSelectedCount);

            clbFontAddons = new CheckedListBox
            {
                BackColor = ColCard,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                CheckOnClick = true,
                Location = new Point(pad, y + S(34)),
                Size = new Size(leftW, S(268))
            };
            clbFontAddons.SelectedIndexChanged += delegate { UpdateFontDetailsBox(); };
            clbFontAddons.ItemCheck += delegate(object s, ItemCheckEventArgs e)
            {
                if (suppressFontCheckEvent) return;
                if (e.Index >= 0 && e.Index < fontReports.Count)
                {
                    fontReports[e.Index].SelectedForFix = (e.NewValue == CheckState.Checked);
                    this.BeginInvoke((Action)delegate { RefreshFontActionState(); });
                }
            };
            pnlFontsAddonsSub.Controls.Add(clbFontAddons);
            Win32.EnableDarkScrollBar(clbFontAddons.Handle);

            pnlFontsAddonsSub.Controls.Add(new Label
            {
                Text = "Детали выбранного аддона (найденные файлы и пути):",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                ForeColor = ColMuted,
                Location = new Point(pad, y + S(308)),
                Size = new Size(leftW, S(20))
            });

            txtFontDetails = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = ColCard,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 8.8f, FontStyle.Regular),
                Location = new Point(pad, y + S(330)),
                Size = new Size(leftW, splitH - S(330))
            };
            pnlFontsAddonsSub.Controls.Add(txtFontDetails);

            WowPanel pnlFontOpts = CreateCard(rightX, y, rightW, splitH, true, WowPalette.ArcaneViolet);
            int rw = rightW - S(32);
            int ry = S(14);

            pnlFontOpts.Controls.Add(new Label
            {
                Text = "Параметры исправления",
                Font = new Font("Georgia", 11.2f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(26))
            });
            ry += S(32);

            pnlFontOpts.Controls.Add(new Label
            {
                Text = "Шрифт замены (кириллица):",
                Font = new Font("Segoe UI", 9.1f, FontStyle.Bold),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(22))
            });
            ry += S(24);

            cmbFontTarget = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(30))
            };
            cmbFontTarget.Items.Add("Родной WoW (FRIZQT___CYR / MORPHEUS_CYR)");
            cmbFontTarget.Items.Add("Узкий шрифт (ARIALN.TTF — от спейсинга)");
            cmbFontTarget.SelectedIndex = 0;
            pnlFontOpts.Controls.Add(cmbFontTarget);
            ry += S(38);

            chkFontPatchCode = new CheckBox
            {
                Text = "Исправлять пути шрифтов в .lua и .xml",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(24))
            };
            pnlFontOpts.Controls.Add(chkFontPatchCode);
            ry += S(26);

            chkFontReplaceTtf = new CheckBox
            {
                Text = "Подменять .ttf без кириллицы (динамич. пути)",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(24))
            };
            pnlFontOpts.Controls.Add(chkFontReplaceTtf);
            ry += S(26);

            chkFontReplaceSymbols = new CheckBox
            {
                Text = "Заменять спецсимволы □ в .lua (· → − ≈ ★ ✓)",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(24))
            };
            pnlFontOpts.Controls.Add(chkFontReplaceSymbols);
            ry += S(28);

            pnlFontOpts.Controls.Add(new Label
            {
                Text = "Квадратики □□□ появляются из-за латинских шрифтов или спецсимволов (· → ★ ✓), которых нет в шрифте WoW.\nКомментарии и zhCN/koKR не трогаем; для любого аддона есть откат.",
                Font = new Font("Segoe UI", 8.4f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, splitH - ry - S(104))
            });

            btnFontApply = CreateButton("Пофиксить выбранные", S(16), splitH - S(98), rw, S(38), WowButtonStyle.Emerald);
            btnFontApply.Font = new Font("Segoe UI", 9.8f, FontStyle.Bold);
            btnFontApply.Enabled = false;
            btnFontApply.Click += BtnFontApply_Click;
            pnlFontOpts.Controls.Add(btnFontApply);

            btnFontRollback = CreateButton("Откатить фикс (выбрать аддоны)...", S(16), splitH - S(50), rw, S(34), WowButtonStyle.DarkIron);
            btnFontRollback.Click += BtnFontRollback_Click;
            pnlFontOpts.Controls.Add(btnFontRollback);

            pnlFontsAddonsSub.Controls.Add(pnlFontOpts);

            lblFontBottom = new Label
            {
                Text = "После фикса или отката в запущенной игре достаточно прописать /reload в чате.",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(pad, y + splitH + S(8)),
                Size = new Size(innerW, S(22))
            };
            pnlFontsAddonsSub.Controls.Add(lblFontBottom);
        }

        private void BuildFontsGlobalSubView()
        {
            int y = S(4);

            pnlFontsGlobalSub.Controls.Add(new Label
            {
                Text = "Клиент WoW:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ColGold,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(pad, y + S(2)),
                Size = new Size(S(108), S(28))
            });

            txtGlobalFontWowDir = new TextBox
            {
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(pad + S(112), y + S(2)),
                Size = new Size(innerW - S(358), S(28))
            };
            pnlFontsGlobalSub.Controls.Add(txtGlobalFontWowDir);

            WowButton btnGfBrowse = CreateButton("Обзор...", pad + innerW - S(236), y, S(108), S(32), WowButtonStyle.DarkIron);
            btnGfBrowse.Click += delegate
            {
                using (var dlg = new FolderBrowserDialog())
                {
                    dlg.Description = "Выберите папку игры WoW (_forever_)";
                    dlg.ShowNewFolderButton = false;
                    if (Directory.Exists(txtGlobalFontWowDir.Text)) dlg.SelectedPath = txtGlobalFontWowDir.Text;
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        string norm = IconsCore.NormalizeWowDir(dlg.SelectedPath);
                        txtGlobalFontWowDir.Text = !string.IsNullOrEmpty(norm) ? norm : dlg.SelectedPath;
                        RefreshClientFontsListAsync();
                    }
                }
            };
            pnlFontsGlobalSub.Controls.Add(btnGfBrowse);

            WowButton btnGfRefresh = CreateButton("Обновить", pad + innerW - S(120), y, S(120), S(32), WowButtonStyle.Teal);
            btnGfRefresh.Click += delegate { RefreshClientFontsListAsync(); };
            pnlFontsGlobalSub.Controls.Add(btnGfRefresh);
            y += S(38);

            lblGlobalFontStatus = new Label
            {
                Text = "Проверка шрифтов в папке Fonts\\...",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(pad, y),
                Size = new Size(innerW, S(24))
            };
            pnlFontsGlobalSub.Controls.Add(lblGlobalFontStatus);
            y += S(28);

            int leftW = S(448);
            int rightX = pad + leftW + S(16);
            int rightW = innerW - leftW - S(16);
            int cardH = S(448);

            // Left Card: Font Picker
            WowPanel pnlPick = CreateCard(pad, y, leftW, cardH, true, WowPalette.ArcaneViolet);
            pnlPick.Controls.Add(new Label
            {
                Text = "Шрифты с поддержкой кириллицы:",
                Font = new Font("Georgia", 10.6f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(12)),
                Size = new Size(leftW - S(28), S(26))
            });

            lstGlobalFonts = new ListBox
            {
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                ItemHeight = S(24),
                Location = new Point(S(14), S(44)),
                Size = new Size(leftW - S(28), S(340)),
                IntegralHeight = false
            };
            lstGlobalFonts.SelectedIndexChanged += delegate
            {
                customFontOverridePath = null;
                int idx = lstGlobalFonts.SelectedIndex;
                if (idx >= 0 && idx < globalFontOptions.Count)
                {
                    LoadPreviewFont(globalFontOptions[idx].FilePath);
                }
            };
            pnlPick.Controls.Add(lstGlobalFonts);
            Win32.EnableDarkScrollBar(lstGlobalFonts.Handle);

            WowButton btnBrowseTtf = CreateButton("Выбрать свой .ttf файл с диска...", S(14), cardH - S(50), leftW - S(28), S(36), WowButtonStyle.DarkIron);
            btnBrowseTtf.Click += delegate
            {
                using (var ofd = new OpenFileDialog())
                {
                    ofd.Filter = "TrueType шрифты (*.ttf)|*.ttf";
                    ofd.Title = "Выберите .ttf шрифт с кириллицей";
                    if (ofd.ShowDialog(this) == DialogResult.OK)
                    {
                        TtfGlyphStatus st = FontFixEngine.InspectFontFile(ofd.FileName);
                        if (st != TtfGlyphStatus.SupportsCyrillic)
                        {
                            MessageBox.Show(this,
                                "В этом файле шрифта нет полной поддержки кириллицы — в игре будут квадратики.",
                                "Шрифт не подходит", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        customFontOverridePath = ofd.FileName;
                        LoadPreviewFont(customFontOverridePath);
                        lblGlobalFontBottom.ForeColor = ColGold;
                        lblGlobalFontBottom.Text = "Выбран свой файл: " + customFontOverridePath;
                    }
                }
            };
            pnlPick.Controls.Add(btnBrowseTtf);
            pnlFontsGlobalSub.Controls.Add(pnlPick);

            // Right Card: Live GDI+ Preview & Actions
            WowPanel pnlRight = CreateCard(rightX, y, rightW, cardH, true, WowPalette.GoldBright);
            int rw = rightW - S(32);

            pnlRight.Controls.Add(new Label
            {
                Text = "Живой предпросмотр шрифта",
                Font = new Font("Georgia", 11f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), S(12)),
                Size = new Size(rw, S(26))
            });

            pnlFontPreview = new WowPanel
            {
                TopColor = Color.FromArgb(14, 12, 11),
                BottomColor = Color.FromArgb(20, 17, 15),
                UseCardFrame = true,
                DrawCornerOrnaments = false,
                DpiScale = dpiScale,
                Location = new Point(S(16), S(44)),
                Size = new Size(rw, S(214))
            };
            pnlFontPreview.Paint += PnlFontPreview_Paint;
            pnlRight.Controls.Add(pnlFontPreview);

            pnlRight.Controls.Add(new Label
            {
                Text = "Что делает кнопка «Применить ко всему клиенту»:\n" +
                       "Копирует выбранный кириллический шрифт в Fonts\\ как FRIZQT___CYR.TTF, ARIALN.TTF, MORPHEUS_CYR.TTF, SKURRI_CYR.TTF и латинские копии (меняя шрифт интерфейса, чата, урона и квестов).\n" +
                       "Защита клиента: системные файлы *.slug / *.slugo в Fonts\\ НИКОГДА не затрагиваются. Откат — в 1 клик.",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), S(268)),
                Size = new Size(rw, S(112))
            });

            int bw = (rw - S(12)) / 2;
            WowButton btnGlobalApply = CreateButton("Применить ко всему клиенту", S(16), cardH - S(52), bw, S(38), WowButtonStyle.Emerald);
            btnGlobalApply.Font = new Font("Segoe UI", 9.4f, FontStyle.Bold);
            btnGlobalApply.Click += BtnGlobalFontApply_Click;
            pnlRight.Controls.Add(btnGlobalApply);

            WowButton btnGlobalReset = CreateButton("Вернуть стандарт Blizzard", S(16) + bw + S(12), cardH - S(52), bw, S(38), WowButtonStyle.Danger);
            btnGlobalReset.Font = new Font("Segoe UI", 9.4f, FontStyle.Bold);
            btnGlobalReset.Click += BtnGlobalFontReset_Click;
            pnlRight.Controls.Add(btnGlobalReset);

            pnlFontsGlobalSub.Controls.Add(pnlRight);

            lblGlobalFontBottom = new Label
            {
                Text = "Для применения нового глобального шрифта перезапустите World of Warcraft.",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(pad, y + cardH + S(8)),
                Size = new Size(innerW, S(22))
            };
            pnlFontsGlobalSub.Controls.Add(lblGlobalFontBottom);
        }

        private void LoadPreviewFont(string ttfPath)
        {
            DisposePreviewFont();
            if (!string.IsNullOrEmpty(ttfPath) && File.Exists(ttfPath))
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(ttfPath);
                    previewFontMemPtr = Marshal.AllocCoTaskMem(bytes.Length);
                    Marshal.Copy(bytes, 0, previewFontMemPtr, bytes.Length);
                    previewFontCollection = new PrivateFontCollection();
                    previewFontCollection.AddMemoryFont(previewFontMemPtr, bytes.Length);
                    if (previewFontCollection.Families.Length > 0)
                    {
                        previewFontFamily = previewFontCollection.Families[0];
                    }
                }
                catch
                {
                    DisposePreviewFont();
                }
            }
            if (pnlFontPreview != null) pnlFontPreview.Invalidate();
        }

        private void DisposePreviewFont()
        {
            previewFontFamily = null;
            if (previewFontCollection != null)
            {
                try { previewFontCollection.Dispose(); } catch { }
                previewFontCollection = null;
            }
            if (previewFontMemPtr != IntPtr.Zero)
            {
                try { Marshal.FreeCoTaskMem(previewFontMemPtr); } catch { }
                previewFontMemPtr = IntPtr.Zero;
            }
        }

        private void PnlFontPreview_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Rectangle r = pnlFontPreview.ClientRectangle;

            FontFamily fam = previewFontFamily ?? this.Font.FontFamily;
            FontStyle baseStyle = FontStyle.Regular;
            try
            {
                if (!fam.IsStyleAvailable(FontStyle.Regular))
                {
                    baseStyle = fam.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : FontStyle.Italic;
                }
            }
            catch { }

            using (var fHead = new Font(fam, 15.5f, fam.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : baseStyle))
            using (var fSub = new Font(fam, 10.5f, baseStyle))
            using (var fDmg = new Font(fam, 13.5f, fam.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : baseStyle))
            using (var brGold = new SolidBrush(ColGold))
            using (var brText = new SolidBrush(ColText))
            using (var brCrit = new SolidBrush(Color.FromArgb(255, 198, 72)))
            using (var brGuild = new SolidBrush(Color.FromArgb(98, 224, 128)))
            {
                g.DrawString("<Близкие Тралла> — Предпросмотр", fHead, brGold, S(16), S(16));
                g.DrawString("Аа Бб Вв Гг Дд Ее Ёё Жж Зз Ии Кк Лл Мм Нн Оо Пп Рр Сс Тт Уу Фф Цц Чч Шш Щщ Ээ Юю Яя", fSub, brText,
                    new RectangleF(S(16), S(52), r.Width - S(32), S(46)));
                g.DrawString("Цифры боя: 1 482  |  3 268 критический удар!", fDmg, brCrit, S(16), S(112));
                g.DrawString("[Гильдия][Тралл]: Всем привет, собираемся в рейд в 20:00!", fSub, brGuild,
                    new RectangleF(S(16), S(152), r.Width - S(32), S(46)));
            }
        }

        private async void EnsureClientFontsInitializedAsync()
        {
            if (clientFontsInitialized) return;
            clientFontsInitialized = true;

            lblGlobalFontStatus.ForeColor = ColWarn;
            lblGlobalFontStatus.Text = "Поиск папки _forever_ и сканирование шрифтов...";
            string wowDir = await ResolveWowDirAsync();
            if (this.IsDisposed) return;

            if (!string.IsNullOrEmpty(wowDir)) txtGlobalFontWowDir.Text = wowDir;
            RefreshClientFontsListAsync();
        }

        private async void RefreshClientFontsListAsync()
        {
            string wowDir = IconsCore.NormalizeWowDir(txtGlobalFontWowDir.Text);
            if (!string.IsNullOrEmpty(wowDir)) cachedWowDir = wowDir;

            lblGlobalFontStatus.ForeColor = ColWarn;
            lblGlobalFontStatus.Text = "Проверка доступных кириллических .ttf шрифтов...";

            List<CyrillicFontOption> found = null;
            string statusText = null;
            await Task.Run(delegate
            {
                found = ClientFontManager.DiscoverCyrillicFonts(wowDir);
                statusText = ClientFontManager.GetStatusText(wowDir);
            });
            if (this.IsDisposed) return;

            globalFontOptions = found ?? new List<CyrillicFontOption>();
            lstGlobalFonts.BeginUpdate();
            lstGlobalFonts.Items.Clear();
            for (int i = 0; i < globalFontOptions.Count; i++) lstGlobalFonts.Items.Add(globalFontOptions[i]);
            lstGlobalFonts.EndUpdate();

            lblGlobalFontStatus.ForeColor = ColGood;
            lblGlobalFontStatus.Text = statusText;

            if (globalFontOptions.Count > 0)
            {
                lstGlobalFonts.SelectedIndex = 0;
            }
        }

        private string GetSelectedGlobalFontPath()
        {
            if (!string.IsNullOrEmpty(customFontOverridePath) && File.Exists(customFontOverridePath))
            {
                return customFontOverridePath;
            }
            int idx = lstGlobalFonts.SelectedIndex;
            if (idx >= 0 && idx < globalFontOptions.Count)
            {
                return globalFontOptions[idx].FilePath;
            }
            return null;
        }

        private async void BtnGlobalFontApply_Click(object sender, EventArgs e)
        {
            string wowDir = IconsCore.NormalizeWowDir(txtGlobalFontWowDir.Text);
            if (string.IsNullOrEmpty(wowDir) || !Directory.Exists(wowDir))
            {
                MessageBox.Show(this, "Сначала укажите папку клиента World of Warcraft (_forever_).", "Папка не выбрана", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string fontPath = GetSelectedGlobalFontPath();
            if (string.IsNullOrEmpty(fontPath))
            {
                MessageBox.Show(this, "Выберите шрифт из списка слева или укажите свой .ttf файл.", "Шрифт не выбран", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (BackupManager.IsWowRunning())
            {
                DialogResult rw = MessageBox.Show(this,
                    "World of Warcraft сейчас запущен. Чтобы клиент подхватил новый глобальный шрифт, игру потом нужно перезапустить.\nПродолжить установку?",
                    "Игра запущена", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (rw != DialogResult.Yes) return;
            }

            try
            {
                string backupDir = string.Empty;
                int copied = await Task.Run(() => ClientFontManager.ApplyGlobalFont(wowDir, fontPath, out backupDir));
                string st = ClientFontManager.GetStatusText(wowDir);
                lblGlobalFontStatus.ForeColor = ColGood;
                lblGlobalFontStatus.Text = st;
                lblGlobalFontBottom.ForeColor = ColGood;
                lblGlobalFontBottom.Text = string.Format("Установлено файлов шрифта: {0}. Перезапустите WoW для применения.", copied);

                MessageBox.Show(this,
                    string.Format("Глобальный шрифт «{0}» установлен (файлов: {1}).\nФайлы *.slug не затронуты.{2}\n\nПерезапустите игру.",
                        Path.GetFileName(fontPath), copied,
                        !string.IsNullOrEmpty(backupDir) ? ("\nБэкап прошлых шрифтов:\n" + backupDir) : ""),
                    "Шрифт установлен", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка установки шрифта:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnGlobalFontReset_Click(object sender, EventArgs e)
        {
            string wowDir = IconsCore.NormalizeWowDir(txtGlobalFontWowDir.Text);
            if (string.IsNullOrEmpty(wowDir) || !Directory.Exists(wowDir))
            {
                MessageBox.Show(this, "Укажите папку клиента WoW (_forever_).", "Нет папки", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult confirm = MessageBox.Show(this,
                "Удалить пользовательские .TTF шрифты из папки Fonts\\ и вернуть стандартный шрифт Blizzard?\n(Файлы *.slug / *.slugo останутся нетронутыми.)",
                "Сброс шрифта клиента", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            try
            {
                int removed = await Task.Run(() => ClientFontManager.ResetToBlizzardDefault(wowDir));
                lblGlobalFontStatus.ForeColor = ColGood;
                lblGlobalFontStatus.Text = ClientFontManager.GetStatusText(wowDir);
                lblGlobalFontBottom.ForeColor = ColGood;
                lblGlobalFontBottom.Text = string.Format("Удалено файлов замены: {0}. Перезапустите WoW.", removed);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось сбросить шрифты:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ==================== VIEW 2 SUBTAB 1 HANDLERS ====================
        private async void EnsureFontsInitializedAsync()
        {
            if (fontsInitialized) return;
            fontsInitialized = true;

            lblFontSummary.ForeColor = ColWarn;
            lblFontSummary.Text = "Поиск клиентов World of Warcraft...";
            btnFontScan.Enabled = false;
            btnFontBrowse.Enabled = false;

            List<string> detected = await GetOrDetectClientsAsync();
            if (this.IsDisposed) return;

            suppressClientSelectionChanged = true;
            try
            {
                cmbFontClients.Items.Clear();
                for (int i = 0; i < detected.Count; i++) cmbFontClients.Items.Add(detected[i]);

                string normInit = !string.IsNullOrEmpty(initialAddOnsArg)
                    ? AnalyzerEngine.NormalizeAddOnsDir(initialAddOnsArg)
                    : null;

                if (!string.IsNullOrEmpty(normInit) && Directory.Exists(normInit))
                {
                    currentFontAddOnsDir = normInit;
                    cmbFontClients.Text = normInit;
                }
                else if (detected.Count > 0)
                {
                    currentFontAddOnsDir = detected[0];
                    cmbFontClients.SelectedIndex = 0;
                }
            }
            finally
            {
                suppressClientSelectionChanged = false;
            }

            btnFontScan.Enabled = true;
            btnFontBrowse.Enabled = true;

            if (!string.IsNullOrEmpty(currentFontAddOnsDir) && Directory.Exists(currentFontAddOnsDir))
            {
                await ScanFontsDirectoryAsync();
            }
            else
            {
                lblFontSummary.ForeColor = ColMuted;
                lblFontSummary.Text = "Папка AddOns не найдена. Нажмите «Обзор...» и укажите клиент.";
            }
        }

        private async void BtnFontBrowse_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Выберите папку игры WoW (_forever_) или Interface\\AddOns";
                dlg.ShowNewFolderButton = false;
                if (!string.IsNullOrEmpty(currentFontAddOnsDir) && Directory.Exists(currentFontAddOnsDir))
                {
                    dlg.SelectedPath = currentFontAddOnsDir;
                }
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    string resolved = AnalyzerEngine.NormalizeAddOnsDir(dlg.SelectedPath);
                    if (!Directory.Exists(resolved))
                    {
                        MessageBox.Show(this, "Не удалось найти Interface\\AddOns в выбранной папке.", "Папка не найдена", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    suppressClientSelectionChanged = true;
                    try
                    {
                        currentFontAddOnsDir = resolved;
                        if (!cmbFontClients.Items.Contains(resolved)) cmbFontClients.Items.Insert(0, resolved);
                        cmbFontClients.Text = resolved;
                    }
                    finally
                    {
                        suppressClientSelectionChanged = false;
                    }
                    await ScanFontsDirectoryAsync();
                }
            }
        }

        private async Task ScanFontsDirectoryAsync()
        {
            string dir = AnalyzerEngine.NormalizeAddOnsDir(cmbFontClients.Text);
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                MessageBox.Show(this, "Укажите существующую папку AddOns.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            currentFontAddOnsDir = dir;
            fontsScanning = true;
            int mySeq = Interlocked.Increment(ref fontsScanSeq);

            btnFontScan.Enabled = false;
            btnFontBrowse.Enabled = false;
            cmbFontClients.Enabled = false;
            btnFontApply.Enabled = false;
            lblFontSummary.ForeColor = ColWarn;
            lblFontSummary.Text = "Анализ шрифтов и спецсимволов □ (TTF cmap + ссылки + строки Lua)...";

            long lastTick = 0;
            List<AddonFontReport> found = null;
            Exception scanErr = null;

            await Task.Run(delegate
            {
                try
                {
                    found = FontFixEngine.ScanForFontIssues(dir, delegate(int cur, int tot, string name)
                    {
                        if (mySeq != fontsScanSeq) return;
                        long nowTick = Environment.TickCount;
                        if (cur == 1 || cur == tot || Math.Abs(nowTick - lastTick) >= 75)
                        {
                            lastTick = nowTick;
                            if (!this.IsDisposed && this.IsHandleCreated)
                            {
                                this.BeginInvoke((Action)delegate
                                {
                                    if (this.IsDisposed || mySeq != fontsScanSeq) return;
                                    lblFontSummary.Text = string.Format("Проверка шрифтов: этап {0} / {1} ({2})...", cur, tot, name);
                                });
                            }
                        }
                    });
                }
                catch (Exception ex) { scanErr = ex; }
            });

            if (this.IsDisposed || mySeq != fontsScanSeq) return;

            fontsScanning = false;
            btnFontScan.Enabled = true;
            btnFontBrowse.Enabled = true;
            cmbFontClients.Enabled = true;

            if (scanErr != null)
            {
                lblFontSummary.ForeColor = ColErr;
                lblFontSummary.Text = "Ошибка анализа шрифтов: " + scanErr.Message;
                return;
            }

            fontReports = found ?? new List<AddonFontReport>();
            suppressFontCheckEvent = true;
            clbFontAddons.BeginUpdate();
            clbFontAddons.Items.Clear();
            for (int i = 0; i < fontReports.Count; i++)
            {
                clbFontAddons.Items.Add(fontReports[i].SummaryText, fontReports[i].SelectedForFix);
            }
            clbFontAddons.EndUpdate();
            suppressFontCheckEvent = false;

            if (fontReports.Count > 0)
            {
                clbFontAddons.SelectedIndex = 0;
                lblFontSummary.ForeColor = ColGood;
                int totalTtf = fontReports.Sum(r => r.MissingCyrillicFonts.Count);
                int totalCode = fontReports.Sum(r => r.TotalBuiltinHits + r.TotalCustomHits);
                int totalSym = fontReports.Sum(r => r.TotalSymbolHits);
                lblFontSummary.Text = string.Format(
                    "Найдено аддонов с потенциальными □□□: {0}  (шрифты: {1}, .ttf: {2}, спецсимволы: {3})",
                    fontReports.Count, totalCode, totalTtf, totalSym);
            }
            else
            {
                lblFontSummary.ForeColor = ColGood;
                lblFontSummary.Text = "Шрифты без кириллицы и неподдерживаемые спецсимволы □ в аддонах не найдены!";
                txtFontDetails.Text = "Латинские системные шрифты (FRIZQT__.TTF, MORPHEUS.TTF, SKURRI.TTF), .ttf без кириллицы и спецсимволы (· → − ≈ ★ ✓) в строках Lua не обнаружены.";
            }

            RefreshFontActionState();
        }

        private void SetAllFontChecks(bool check)
        {
            suppressFontCheckEvent = true;
            for (int i = 0; i < clbFontAddons.Items.Count; i++)
            {
                clbFontAddons.SetItemChecked(i, check);
                if (i < fontReports.Count) fontReports[i].SelectedForFix = check;
            }
            suppressFontCheckEvent = false;
            RefreshFontActionState();
        }

        private void RefreshFontActionState()
        {
            int count = fontReports.Count(r => r.SelectedForFix);
            lblFontSelectedCount.Text = string.Format("Выбрано: {0} из {1}", count, fontReports.Count);
            btnFontApply.Text = count > 0 ? string.Format("Пофиксить выбранные ({0} шт.)", count) : "Пофиксить выбранные";
            btnFontApply.Enabled = count > 0 && !fontsScanning && !fontsApplying;
        }

        private void UpdateFontDetailsBox()
        {
            int idx = clbFontAddons.SelectedIndex;
            if (idx < 0 || idx >= fontReports.Count) { txtFontDetails.Text = string.Empty; return; }

            AddonFontReport rep = fontReports[idx];
            var lines = new List<string>();
            lines.Add(string.Format("=== {0} ===", rep.AddonFolder));
            if (rep.MissingCyrillicFonts.Count > 0)
            {
                lines.Add("Шрифты без кириллицы (.ttf/.otf):");
                for (int i = 0; i < rep.MissingCyrillicFonts.Count; i++)
                {
                    FontFileIssue f = rep.MissingCyrillicFonts[i];
                    lines.Add(string.Format("  [NO-CYR] {0} ({1:F0} КБ)", f.RelativePath, f.SizeBytes / 1024.0));
                }
            }
            var fontCodeFiles = rep.AffectedCodeFiles.Where(ci => ci.BuiltinHits + ci.CustomTtfHits > 0).ToList();
            if (fontCodeFiles.Count > 0)
            {
                lines.Add("Файлы кода с латинскими шрифтами (.lua/.xml):");
                for (int i = 0; i < fontCodeFiles.Count; i++)
                {
                    CodeFontIssue ci = fontCodeFiles[i];
                    lines.Add(string.Format("  {0}  [+{1} путей: {2}]",
                        ci.RelativePath, ci.BuiltinHits + ci.CustomTtfHits,
                        string.Join(", ", ci.MatchedFontNames.ToArray())));
                }
            }
            var symCodeFiles = rep.AffectedCodeFiles.Where(ci => ci.SymbolHits > 0).ToList();
            if (symCodeFiles.Count > 0)
            {
                lines.Add("Файлы .lua со спецсимволами □ (вне комментариев и CJK):");
                for (int i = 0; i < symCodeFiles.Count; i++)
                {
                    CodeFontIssue ci = symCodeFiles[i];
                    lines.Add(string.Format("  {0}  [{1} шт.: {2}]",
                        ci.RelativePath, ci.SymbolHits,
                        string.Join(", ", ci.MatchedSymbols.ToArray())));
                }
            }
            txtFontDetails.Text = string.Join(Environment.NewLine, lines.ToArray());
        }

        private async void BtnFontApply_Click(object sender, EventArgs e)
        {
            if (fontsScanning || fontsApplying) return;
            List<AddonFontReport> selected = fontReports.Where(r => r.SelectedForFix).ToList();
            if (selected.Count == 0) return;

            if (!chkFontPatchCode.Checked && !chkFontReplaceTtf.Checked && !chkFontReplaceSymbols.Checked)
            {
                MessageBox.Show(this, "Включите хотя бы один способ исправления (шрифты в коде, замену .ttf или спецсимволы в .lua).", "Ничего не выбрано", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var opts = new FontFixOptions
            {
                TargetMode = (cmbFontTarget.SelectedIndex == 1) ? FontTargetMode.WowArialNarrow : FontTargetMode.WowCyrillicDefault,
                PatchLuaXml = chkFontPatchCode.Checked,
                ReplaceTtfBinaries = chkFontReplaceTtf.Checked,
                ReplaceUnsupportedSymbols = chkFontReplaceSymbols.Checked
            };

            DialogResult confirm = MessageBox.Show(this,
                string.Format("Применить кириллический фикс для {0} аддон(ов)?\n\nРежим: {1}\nПеред изменением будет создан бэкап в _FontFixBackup_*, чтобы при проблеме со спейсингом можно было откатить любой аддон отдельно.",
                    selected.Count, cmbFontTarget.Text),
                "Подтверждение фикса кириллицы", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            fontsApplying = true;
            btnFontApply.Enabled = false;
            btnFontScan.Enabled = false;
            btnFontRollback.Enabled = false;
            lblFontSummary.ForeColor = ColWarn;
            lblFontSummary.Text = "Применение фикса и создание резервной копии...";

            bool appliedOk = false;
            try
            {
                FontFixResult res = await Task.Run(() => FontFixEngine.ApplyFixes(currentFontAddOnsDir, selected, opts, null));
                if (this.IsDisposed) return;
                appliedOk = true;

                if (res.FixedAddonsCount == 0)
                {
                    MessageBox.Show(this, "Не найдено файлов, которые требуется изменить по выбранным опциям.", "Изменений не требуется", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    lblFontBottom.ForeColor = ColGood;
                    lblFontBottom.Text = string.Format("Готово! Исправлено аддонов: {0} (шрифты: {1} файл., TTF: {2}, спецсимволы □: {3} в {4} .lua). Бэкап сохранён.",
                        res.FixedAddonsCount, res.PatchedCodeFilesCount, res.ReplacedTtfFilesCount,
                        res.ReplacedSymbolsCount, res.PatchedSymbolFilesCount);

                    MessageBox.Show(this,
                        string.Format("Фикс успешно применён!\n\nИсправлено аддонов: {0}\nПропатчено путей шрифтов: {1} файл.\nЗаменено .ttf файлов: {2}{3}\nЗаменено спецсимволов □: {4} (в {5} .lua)\n\nРезервная копия:\n{6}\n\nЕсли игра открыта — напишите /reload в чате.\nЕсли где-то поплыл спейсинг или вид текста, нажмите «Откатить фикс...» и верните нужный аддон.",
                            res.FixedAddonsCount, res.PatchedCodeFilesCount, res.ReplacedTtfFilesCount,
                            !string.IsNullOrEmpty(res.ReplacementFontSource) ? (" (шрифт Windows: " + res.ReplacementFontSource + ")") : "",
                            res.ReplacedSymbolsCount, res.PatchedSymbolFilesCount,
                            res.BackupDir),
                        "Фикс применён", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка при применении фикса:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                fontsApplying = false;
                if (!this.IsDisposed)
                {
                    btnFontScan.Enabled = true;
                    btnFontRollback.Enabled = true;
                }
            }

            if (appliedOk && !this.IsDisposed)
            {
                await ScanFontsDirectoryAsync();
            }
        }

        private async void BtnFontRollback_Click(object sender, EventArgs e)
        {
            string dir = AnalyzerEngine.NormalizeAddOnsDir(cmbFontClients.Text);
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                MessageBox.Show(this, "Сначала укажите папку AddOns.", "Нет папки", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            currentFontAddOnsDir = dir;

            List<FontBackupBatch> batches = FontFixEngine.ListBackups(dir);
            if (batches.Count == 0)
            {
                MessageBox.Show(this, "Резервных копий фикса шрифтов (_FontFixBackup_*) пока не найдено.", "Бэкапов нет", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var dlg = new FontRestoreDialog(dir, batches, dpiScale))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    lblFontBottom.ForeColor = ColGood;
                    lblFontBottom.Text = "Выбранные аддоны восстановлены в исходное состояние. Для применения в игре напишите /reload.";
                    await ScanFontsDirectoryAsync();
                }
            }
        }

        // ==================== VIEW 3: MACRO CALCULATOR + CLASS PICKER + SPELLBOOK + CASTSEQUENCE ====================
        private sealed class DoubleBufferedPanel : Panel
        {
            public DoubleBufferedPanel()
            {
                this.DoubleBuffered = true;
                this.ResizeRedraw = true;
            }
        }

        private void BuildMacrosView()
        {
            int viewTop = S(10);
            int viewH = S(594);

            BuildMacroClassPickerScreen(viewTop, viewH);
            BuildMacroWorkspaceScreen(viewTop, viewH);

            pnlMacroClassPicker.Visible = true;
            pnlMacroWorkspace.Visible = false;

            if (string.Equals(initialMacroScreen, "paladin", StringComparison.OrdinalIgnoreCase))
            {
                OpenMacroClassWorkspace(MacroBuilder.GetClassProfile("Паладин"), false, false);
            }
            else if (string.Equals(initialMacroScreen, "paladin-list", StringComparison.OrdinalIgnoreCase))
            {
                OpenMacroClassWorkspace(MacroBuilder.GetClassProfile("Паладин"), true, false);
            }
            else if (string.Equals(initialMacroScreen, "seq", StringComparison.OrdinalIgnoreCase))
            {
                OpenMacroClassWorkspace(MacroBuilder.GetClassProfile("Паладин"), false, true);
            }
            else if (string.Equals(initialMacroScreen, "paladin-popular", StringComparison.OrdinalIgnoreCase))
            {
                OpenMacroClassWorkspace(MacroBuilder.GetClassProfile("Паладин"), false, false);
                ShowPopularMacrosPanel(true);
            }
        }

        private void BuildMacroClassPickerScreen(int viewTop, int viewH)
        {
            pnlMacroClassPicker = new DoubleBufferedPanel
            {
                BackColor = Color.Transparent,
                Location = new Point(pad, viewTop),
                Size = new Size(innerW, viewH)
            };
            pnlViewMacros.Controls.Add(pnlMacroClassPicker);

            pnlMacroClassPicker.Controls.Add(new Label
            {
                Text = "Выберите класс для создания макроса",
                Font = new Font("Georgia", 13.5f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(0, S(2)),
                Size = new Size(S(680), S(26))
            });

            pnlMacroClassPicker.Controls.Add(new Label
            {
                Text = "Откроется Книга заклинаний класса (живые иконки без уровней или списком) и готовые пресеты",
                Font = new Font("Segoe UI", 9.1f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(0, S(28)),
                Size = new Size(innerW, S(20))
            });

            List<WowClassProfile> profiles = MacroBuilder.GetAllClassProfiles();
            classPickerCards = new WowPanel[profiles.Count];

            int gapX = S(17);
            int gapY = S(14);
            int cardW = S(330);
            int cardH = S(150);
            int startY = S(54);

            for (int idx = 0; idx < profiles.Count; idx++)
            {
                WowClassProfile profile = profiles[idx];
                int col = idx % 3;
                int row = idx / 3;
                int cx = col * (cardW + gapX);
                int cy = startY + row * (cardH + gapY);

                var card = new WowPanel
                {
                    UseCardFrame = true,
                    DrawCornerOrnaments = true,
                    DrawAccentBar = true,
                    AccentColor = profile.ClassColor,
                    TopColor = WowPalette.CardTop,
                    BottomColor = WowPalette.CardBot,
                    DpiScale = dpiScale,
                    Location = new Point(cx, cy),
                    Size = new Size(cardW, cardH),
                    Cursor = Cursors.Hand,
                    Tag = profile
                };

                bool isHovered = false;
                WowClassProfile captured = profile;
                WowPanel capturedCard = card;

                card.Paint += delegate(object s, PaintEventArgs pe)
                {
                    Rectangle slotRect = new Rectangle(S(14), S(20), S(64), S(64));
                    Image img = GetCachedMacroIcon(captured.IconName);
                    SpellbookRenderer.DrawOctagonalSpellSlot(pe.Graphics, slotRect, img, isHovered, dpiScale);
                };

                int textX = S(92);
                int textW = cardW - S(106);

                var lblName = new Label
                {
                    Text = profile.Name,
                    Font = new Font("Georgia", 12.2f, FontStyle.Bold),
                    ForeColor = profile.ClassColor,
                    BackColor = Color.Transparent,
                    Location = new Point(textX, S(18)),
                    Size = new Size(textW, S(24)),
                    Cursor = Cursors.Hand
                };
                card.Controls.Add(lblName);

                var lblRoles = new Label
                {
                    Text = profile.RolesText,
                    Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                    ForeColor = ColMuted,
                    BackColor = Color.Transparent,
                    Location = new Point(textX, S(44)),
                    Size = new Size(textW, S(18)),
                    Cursor = Cursors.Hand
                };
                card.Controls.Add(lblRoles);

                var lblMeta = new Label
                {
                    Text = string.Format("{0} умений  •  {1} частых макросов", profile.Spells.Count, PopularMacrosCatalog.GetForClass(profile.Name).Count),
                    Font = new Font("Segoe UI", 8.4f, FontStyle.Regular),
                    ForeColor = WowPalette.GoldMuted,
                    BackColor = Color.Transparent,
                    Location = new Point(textX, S(65)),
                    Size = new Size(textW, S(18)),
                    Cursor = Cursors.Hand
                };
                card.Controls.Add(lblMeta);

                var btnPick = CreateButton("Открыть книгу класса →", S(14), S(100), cardW - S(28), S(36), WowButtonStyle.DarkIron);
                btnPick.Font = new Font("Segoe UI", 9.1f, FontStyle.Bold);
                btnPick.Click += delegate { OpenMacroClassWorkspace(captured, false, false); };
                card.Controls.Add(btnPick);

                EventHandler openHandler = delegate { OpenMacroClassWorkspace(captured, false, false); };
                EventHandler enterHandler = delegate { isHovered = true; capturedCard.Invalidate(); };
                EventHandler leaveHandler = delegate
                {
                    Point pt = capturedCard.PointToClient(Cursor.Position);
                    if (!capturedCard.ClientRectangle.Contains(pt))
                    {
                        isHovered = false;
                        capturedCard.Invalidate();
                    }
                };

                card.Click += openHandler;
                lblName.Click += openHandler;
                lblRoles.Click += openHandler;
                lblMeta.Click += openHandler;

                card.MouseEnter += enterHandler;
                lblName.MouseEnter += enterHandler;
                lblRoles.MouseEnter += enterHandler;
                lblMeta.MouseEnter += enterHandler;
                btnPick.MouseEnter += enterHandler;

                card.MouseLeave += leaveHandler;

                classPickerCards[idx] = card;
                pnlMacroClassPicker.Controls.Add(card);
            }

            WowButton btnCustomMacro = CreateButton(
                "Создать кастомный макрос (своё заклинание, без привязки к классу) →",
                0, S(544), innerW, S(44), WowButtonStyle.AmberGold);
            btnCustomMacro.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            btnCustomMacro.Click += delegate { OpenMacroClassWorkspace(null, false, false); };
            pnlMacroClassPicker.Controls.Add(btnCustomMacro);
        }

        private void BuildMacroWorkspaceScreen(int viewTop, int viewH)
        {
            pnlMacroWorkspace = new DoubleBufferedPanel
            {
                BackColor = Color.Transparent,
                Location = new Point(pad, viewTop),
                Size = new Size(innerW, viewH)
            };
            pnlViewMacros.Controls.Add(pnlMacroWorkspace);

            // Top Toolbar
            WowPanel pnlToolbar = CreateCard(0, 0, innerW, S(44), false, WowPalette.AmberGold);
            pnlMacroWorkspace.Controls.Add(pnlToolbar);

            WowButton btnBackClasses = CreateButton("← Классы", S(8), S(7), S(96), S(30), WowButtonStyle.DarkIron);
            btnBackClasses.Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            btnBackClasses.Click += delegate { ShowMacroClassPicker(); };
            pnlToolbar.Controls.Add(btnBackClasses);

            picWorkspaceClassIcon = new DoubleBufferedPanel
            {
                BackColor = Color.Transparent,
                Location = new Point(S(112), S(6)),
                Size = new Size(S(32), S(32))
            };
            picWorkspaceClassIcon.Paint += delegate(object s, PaintEventArgs pe)
            {
                if (selectedClassProfile != null)
                {
                    Image img = GetCachedMacroIcon(selectedClassProfile.IconName);
                    SpellbookRenderer.DrawOctagonalSpellSlot(pe.Graphics, new Rectangle(0, 0, S(31), S(31)), img, false, dpiScale);
                }
            };
            pnlToolbar.Controls.Add(picWorkspaceClassIcon);

            lblWorkspaceClass = new Label
            {
                Text = "Паладин",
                Font = new Font("Georgia", 10.6f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(S(150), S(8)),
                Size = new Size(S(154), S(28))
            };
            pnlToolbar.Controls.Add(lblWorkspaceClass);

            btnPopularMacros = CreateButton("★ Частые макросы", S(310), S(6), S(168), S(32), WowButtonStyle.Emerald);
            btnPopularMacros.Font = new Font("Segoe UI", 8.9f, FontStyle.Bold);
            btnPopularMacros.Click += delegate { ShowPopularMacrosPanel(!isShowingPopularMacros); };
            pnlToolbar.Controls.Add(btnPopularMacros);

            btnSpellViewIcons = CreateButton("Книга", S(486), S(7), S(78), S(30), WowButtonStyle.AmberGold);
            btnSpellViewIcons.Font = new Font("Segoe UI", 8.7f, FontStyle.Bold);
            btnSpellViewIcons.Click += delegate
            {
                if (isShowingPopularMacros) ShowPopularMacrosPanel(false);
                SetSpellbookViewMode(false);
            };
            pnlToolbar.Controls.Add(btnSpellViewIcons);

            btnSpellViewList = CreateButton("Список", S(570), S(7), S(78), S(30), WowButtonStyle.DarkIron);
            btnSpellViewList.Font = new Font("Segoe UI", 8.7f, FontStyle.Bold);
            btnSpellViewList.Click += delegate
            {
                if (isShowingPopularMacros) ShowPopularMacrosPanel(false);
                SetSpellbookViewMode(true);
            };
            pnlToolbar.Controls.Add(btnSpellViewList);

            lblSpellInsertTarget = new Label
            {
                Text = "Клик →",
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleRight,
                Location = new Point(S(652), S(10)),
                Size = new Size(S(56), S(24))
            };
            pnlToolbar.Controls.Add(lblSpellInsertTarget);

            cmbSpellInsertTarget = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(S(712), S(9)),
                Size = new Size(S(304), S(26))
            };
            cmbSpellInsertTarget.Items.Add("Основной спелл / в Кастсеквенс");
            cmbSpellInsertTarget.Items.Add("В слот с Модом 1");
            cmbSpellInsertTarget.Items.Add("В слот с Модом 2");
            cmbSpellInsertTarget.Items.Add("+ Добавить в Кастсеквенс");
            cmbSpellInsertTarget.SelectedIndex = 0;
            pnlToolbar.Controls.Add(cmbSpellInsertTarget);

            int colY = S(52);
            int colH = S(536);

            // Column 1: Spellbook (Parchment Icons or Compact List)
            pnlSpellbookCol = CreateCard(0, colY, S(296), colH, true, WowPalette.CopperFlame);
            pnlMacroWorkspace.Controls.Add(pnlSpellbookCol);

            pnlSpellbookCol.Controls.Add(new Label
            {
                Text = "Книга заклинаний",
                Font = new Font("Georgia", 10.6f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(10)),
                Size = new Size(S(272), S(22))
            });

            pnlSpellbookCol.Controls.Add(new Label
            {
                Text = "Клик по умению подставит его в макрос",
                Font = new Font("Segoe UI", 8.2f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(32)),
                Size = new Size(S(272), S(16))
            });

            pnlSpellbookIcons = new DoubleBufferedPanel
            {
                BackColor = Color.FromArgb(204, 173, 126),
                BorderStyle = BorderStyle.FixedSingle,
                AutoScroll = true,
                Location = new Point(S(10), S(52)),
                Size = new Size(S(276), S(472))
            };
            pnlSpellbookCol.Controls.Add(pnlSpellbookIcons);

            pnlSpellbookList = new DoubleBufferedPanel
            {
                BackColor = Color.Transparent,
                Visible = false,
                Location = new Point(S(10), S(52)),
                Size = new Size(S(276), S(472))
            };
            pnlSpellbookCol.Controls.Add(pnlSpellbookList);

            lstSpellbook = new ListBox
            {
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = S(30),
                IntegralHeight = false,
                Location = new Point(0, 0),
                Size = new Size(S(276), S(472))
            };
            lstSpellbook.DrawItem += LstSpellbook_DrawItem;
            lstSpellbook.MouseClick += LstSpellbook_MouseClick;
            pnlSpellbookList.Controls.Add(lstSpellbook);

            // Column 2: Macro Builder
            pnlMacroBuildCol = CreateCard(S(308), colY, S(364), colH, true, WowPalette.AmberGold);
            pnlMacroWorkspace.Controls.Add(pnlMacroBuildCol);
            BuildMacroBuilderColumn();

            // Column 3: Result, Presets, Explanation, Direct Save
            pnlMacroResultCol = CreateCard(S(684), colY, S(340), colH, true, WowPalette.GoldBright);
            pnlMacroWorkspace.Controls.Add(pnlMacroResultCol);
            BuildMacroResultColumn();

            // Alternate view: Popular Macros Catalog & Circumstances
            BuildPopularMacrosPanel(colY, colH);

            WireMacroRebuildEvents();
            LayoutMacroWorkspaceColumns();
            RebuildMacroOutput();
        }

        private void BuildPopularMacrosPanel(int colY, int colH)
        {
            pnlPopularMacros = new DoubleBufferedPanel
            {
                BackColor = Color.Transparent,
                Visible = false,
                Location = new Point(0, colY),
                Size = new Size(innerW, colH)
            };
            pnlMacroWorkspace.Controls.Add(pnlPopularMacros);

            WowPanel pnlPopLeft = CreateCard(0, 0, S(420), colH, true, WowPalette.CopperFlame);
            pnlPopularMacros.Controls.Add(pnlPopLeft);

            lblPopListHeader = new Label
            {
                Text = "Частые макросы класса",
                Font = new Font("Georgia", 10.6f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(10)),
                Size = new Size(S(396), S(22))
            };
            pnlPopLeft.Controls.Add(lblPopListHeader);

            pnlPopLeft.Controls.Add(new Label
            {
                Text = "Выберите макрос — справа готовый код и обстоятельства применения",
                Font = new Font("Segoe UI", 8.1f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(33)),
                Size = new Size(S(396), S(16))
            });

            lstPopularMacros = new ListBox
            {
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = S(58),
                IntegralHeight = false,
                Location = new Point(S(12), S(54)),
                Size = new Size(S(396), S(468))
            };
            lstPopularMacros.DrawItem += LstPopularMacros_DrawItem;
            lstPopularMacros.SelectedIndexChanged += delegate { OnPopularMacroSelected(); };
            pnlPopLeft.Controls.Add(lstPopularMacros);

            WowPanel pnlPopRight = CreateCard(S(434), 0, S(590), colH, true, WowPalette.AmberGold);
            pnlPopularMacros.Controls.Add(pnlPopRight);

            int rw = S(562);

            lblPopDetailTitle = new Label
            {
                Text = "Макрос",
                Font = new Font("Georgia", 11.4f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(10)),
                Size = new Size(S(358), S(24))
            };
            pnlPopRight.Controls.Add(lblPopDetailTitle);

            lblPopVerifyBadge = new Label
            {
                Text = "✓ Проверен",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = ColGood,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleRight,
                Location = new Point(S(374), S(10)),
                Size = new Size(S(202), S(24))
            };
            pnlPopRight.Controls.Add(lblPopVerifyBadge);

            pnlPopRight.Controls.Add(new Label
            {
                Text = "Готовый макрос (для /m или записи в игру):",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(38)),
                Size = new Size(rw, S(17))
            });

            txtPopCode = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 9.2f, FontStyle.Regular),
                Location = new Point(S(14), S(57)),
                Size = new Size(rw, S(100)),
                TabStop = false
            };
            pnlPopRight.Controls.Add(txtPopCode);

            pnlPopRight.Controls.Add(new Label
            {
                Text = "Когда и при каких обстоятельствах используется:",
                Font = new Font("Segoe UI", 8.7f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(164)),
                Size = new Size(rw, S(18))
            });

            txtPopCircumstances = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(24, 21, 18),
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 8.7f, FontStyle.Regular),
                Location = new Point(S(14), S(184)),
                Size = new Size(rw, S(142)),
                TabStop = false
            };
            pnlPopRight.Controls.Add(txtPopCircumstances);

            pnlPopRight.Controls.Add(new Label
            {
                Text = "Как сработает в игре:",
                Font = new Font("Segoe UI", 8.7f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(333)),
                Size = new Size(rw, S(18))
            });

            txtPopHowItWorks = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(24, 21, 18),
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                Location = new Point(S(14), S(353)),
                Size = new Size(rw, S(96)),
                TabStop = false
            };
            pnlPopRight.Controls.Add(txtPopHowItWorks);

            WowButton btnPopCopy = CreateButton("Скопировать макрос", S(14), S(462), S(182), S(36), WowButtonStyle.AmberGold);
            btnPopCopy.Font = new Font("Segoe UI", 9.0f, FontStyle.Bold);
            btnPopCopy.Click += delegate
            {
                string txt = txtPopCode.Text;
                if (string.IsNullOrWhiteSpace(txt)) return;
                try
                {
                    Clipboard.SetText(txt);
                    lblPopStatus.ForeColor = ColGood;
                    lblPopStatus.Text = "Скопировано! В WoW нажмите /m и вставьте Ctrl+V.";
                }
                catch (Exception ex)
                {
                    lblPopStatus.ForeColor = ColErr;
                    lblPopStatus.Text = "Ошибка буфера: " + ex.Message;
                }
            };
            pnlPopRight.Controls.Add(btnPopCopy);

            WowButton btnPopWriteWow = CreateButton("Записать в WoW", S(204), S(462), S(178), S(36), WowButtonStyle.Emerald);
            btnPopWriteWow.Font = new Font("Segoe UI", 9.0f, FontStyle.Bold);
            btnPopWriteWow.Click += BtnPopWriteWow_Click;
            pnlPopRight.Controls.Add(btnPopWriteWow);

            WowButton btnPopBackBuilder = CreateButton("← В конструктор", S(390), S(462), S(186), S(36), WowButtonStyle.DarkIron);
            btnPopBackBuilder.Font = new Font("Segoe UI", 9.0f, FontStyle.Bold);
            btnPopBackBuilder.Click += delegate { ShowPopularMacrosPanel(false); };
            pnlPopRight.Controls.Add(btnPopBackBuilder);

            lblPopStatus = new Label
            {
                Text = string.Empty,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = ColGood,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(504)),
                Size = new Size(rw, S(22))
            };
            pnlPopRight.Controls.Add(lblPopStatus);
        }

        private void ShowPopularMacrosPanel(bool show)
        {
            isShowingPopularMacros = show && (selectedClassProfile != null);

            if (isShowingPopularMacros)
            {
                pnlSpellbookCol.Visible = false;
                pnlMacroBuildCol.Visible = false;
                pnlMacroResultCol.Visible = false;
                pnlPopularMacros.Visible = true;
                btnPopularMacros.Text = "← В конструктор";
                btnPopularMacros.ButtonStyle = WowButtonStyle.AmberGold;
                btnPopularMacros.Invalidate();
                PopulatePopularMacrosForClass(selectedClassProfile);
            }
            else
            {
                pnlPopularMacros.Visible = false;
                pnlMacroBuildCol.Visible = true;
                pnlMacroResultCol.Visible = true;
                if (btnPopularMacros != null)
                {
                    btnPopularMacros.Text = "★ Частые макросы";
                    btnPopularMacros.ButtonStyle = WowButtonStyle.Emerald;
                    btnPopularMacros.Invalidate();
                }
                LayoutMacroWorkspaceColumns();
            }
        }

        private void PopulatePopularMacrosForClass(WowClassProfile profile)
        {
            if (profile == null) return;
            lblPopListHeader.Text = "Частые макросы: " + profile.Name;
            lblPopListHeader.ForeColor = profile.ClassColor;

            currentPopularMacros = PopularMacrosCatalog.GetForClass(profile.Name);
            lstPopularMacros.BeginUpdate();
            lstPopularMacros.Items.Clear();
            for (int i = 0; i < currentPopularMacros.Count; i++)
            {
                lstPopularMacros.Items.Add(currentPopularMacros[i]);
            }
            lstPopularMacros.EndUpdate();
            lblPopStatus.Text = string.Empty;

            if (lstPopularMacros.Items.Count > 0)
            {
                lstPopularMacros.SelectedIndex = 0;
            }
        }

        private void LstPopularMacros_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= lstPopularMacros.Items.Count) return;
            var item = lstPopularMacros.Items[e.Index] as PopularMacroEntry;
            if (item == null) return;

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color bg = selected ? Color.FromArgb(62, 50, 34) : ((e.Index % 2 == 0) ? ColInput : Color.FromArgb(28, 25, 22));
            using (var br = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(br, e.Bounds);
            }

            using (var pen = new Pen(Color.FromArgb(46, 38, 28)))
            {
                e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            }

            string cat = "[" + item.Category + "]";
            string lenTxt = string.Format("{0}/255", item.MacroText.Length);

            using (var catFont = new Font("Segoe UI", 7.8f, FontStyle.Bold))
            using (var titleFont = new Font("Segoe UI", 8.8f, FontStyle.Bold))
            using (var sumFont = new Font("Segoe UI", 8.0f, FontStyle.Regular))
            using (var lenFont = new Font("Segoe UI", 7.6f, FontStyle.Regular))
            using (var catBrush = new SolidBrush(WowPalette.AmberGold))
            using (var titleBrush = new SolidBrush(selected ? ColGold : ColText))
            using (var sumBrush = new SolidBrush(ColMuted))
            {
                var catRect = new Rectangle(e.Bounds.X + S(8), e.Bounds.Y + S(6), S(106), S(18));
                var titleRect = new Rectangle(e.Bounds.X + S(116), e.Bounds.Y + S(6), e.Bounds.Width - S(168), S(18));
                var lenRect = new Rectangle(e.Bounds.Right - S(50), e.Bounds.Y + S(6), S(44), S(18));
                var sumRect = new Rectangle(e.Bounds.X + S(8), e.Bounds.Y + S(29), e.Bounds.Width - S(16), S(20));

                var sfNoWrap = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                var sfRight = new StringFormat { Alignment = StringAlignment.Far, FormatFlags = StringFormatFlags.NoWrap };

                e.Graphics.DrawString(cat, catFont, catBrush, catRect, sfNoWrap);
                e.Graphics.DrawString(item.Title, titleFont, titleBrush, titleRect, sfNoWrap);
                e.Graphics.DrawString(lenTxt, lenFont, sumBrush, lenRect, sfRight);
                e.Graphics.DrawString(item.ShortSummary, sumFont, sumBrush, sumRect, sfNoWrap);
            }

            if (selected) e.DrawFocusRectangle();
        }

        private void OnPopularMacroSelected()
        {
            int idx = lstPopularMacros.SelectedIndex;
            if (idx < 0 || idx >= currentPopularMacros.Count) return;
            PopularMacroEntry entry = currentPopularMacros[idx];

            lblPopDetailTitle.Text = entry.Title;
            txtPopCode.Text = entry.MacroText.Replace("\n", "\r\n");
            txtPopCircumstances.Text = entry.Circumstances.Replace("\n", "\r\n");
            txtPopHowItWorks.Text = entry.HowItWorks.Replace("\n", "\r\n");

            string err;
            bool ok = PopularMacrosCatalog.ValidateMacro(entry, out err);
            lblPopVerifyBadge.ForeColor = ok ? ColGood : ColErr;
            lblPopVerifyBadge.Text = ok
                ? string.Format("✓ Проверен • {0} / 255", entry.MacroText.Length)
                : ("Ошибка: " + err);
            lblPopStatus.Text = string.Empty;
        }

        private void BtnPopWriteWow_Click(object sender, EventArgs e)
        {
            int idx = lstPopularMacros.SelectedIndex;
            if (idx < 0 || idx >= currentPopularMacros.Count) return;
            PopularMacroEntry entry = currentPopularMacros[idx];
            WriteNamedMacroToSelectedTarget(entry.MacroName, entry.MacroText, lblPopStatus);
        }

        private void BuildMacroBuilderColumn()
        {
            int cw = S(340);

            pnlMacroBuildCol.Controls.Add(new Label
            {
                Text = "Конструктор макроса",
                Font = new Font("Georgia", 10.8f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(10)),
                Size = new Size(cw, S(22)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            });

            pnlMacroBuildCol.Controls.Add(new Label
            {
                Text = "Режим срабатывания:",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(34)),
                Size = new Size(cw, S(16))
            });

            rbMacroMouseover = new RadioButton
            {
                Text = "Маусовер (@mouseover)",
                Font = new Font("Segoe UI", 8.6f, FontStyle.Regular),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(52)),
                Size = new Size(S(168), S(22))
            };
            pnlMacroBuildCol.Controls.Add(rbMacroMouseover);

            rbMacroModifier = new RadioButton
            {
                Text = "Через мод (Shift/Alt)",
                Font = new Font("Segoe UI", 8.6f, FontStyle.Regular),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(184), S(52)),
                Size = new Size(S(172), S(22))
            };
            pnlMacroBuildCol.Controls.Add(rbMacroModifier);

            rbMacroCombo = new RadioButton
            {
                Text = "Маусовер + Мод",
                Checked = true,
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(75)),
                Size = new Size(S(170), S(22))
            };
            pnlMacroBuildCol.Controls.Add(rbMacroCombo);

            rbMacroSequence = new RadioButton
            {
                Text = "Кастсеквенс (серия)",
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                ForeColor = WowPalette.AmberGold,
                BackColor = Color.Transparent,
                Location = new Point(S(184), S(75)),
                Size = new Size(S(172), S(22))
            };
            pnlMacroBuildCol.Controls.Add(rbMacroSequence);

            pnlMacroBuildCol.Controls.Add(new Label
            {
                Text = "Кому применять:",
                Font = new Font("Segoe UI", 8.3f, FontStyle.Bold),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(100)),
                Size = new Size(S(170), S(16))
            });

            pnlMacroBuildCol.Controls.Add(new Label
            {
                Text = "Язык уровней:",
                Font = new Font("Segoe UI", 8.3f, FontStyle.Bold),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(190), S(100)),
                Size = new Size(S(162), S(16))
            });

            cmbMacroTarget = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(S(12), S(118)),
                Size = new Size(S(172), S(26))
            };
            cmbMacroTarget.Items.Add("Союзник (help)");
            cmbMacroTarget.Items.Add("Враг (harm)");
            cmbMacroTarget.Items.Add("Любая цель (exists)");
            cmbMacroTarget.SelectedIndex = 0;
            pnlMacroBuildCol.Controls.Add(cmbMacroTarget);

            cmbMacroLocale = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(S(190), S(118)),
                Size = new Size(S(162), S(26)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            cmbMacroLocale.Items.Add("ruRU: (Уровень N)");
            cmbMacroLocale.Items.Add("enUS: (Rank N)");
            cmbMacroLocale.SelectedIndex = 0;
            pnlMacroBuildCol.Controls.Add(cmbMacroLocale);

            // Dynamic input area (Standard vs CastSequence)
            pnlMacroDynamic = new DoubleBufferedPanel
            {
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(148)),
                Size = new Size(cw, S(238))
            };
            pnlMacroBuildCol.Controls.Add(pnlMacroDynamic);

            // 1. Standard inputs (Mouseover / Mod / Combo)
            pnlMacroStandardInputs = new DoubleBufferedPanel
            {
                BackColor = Color.Transparent,
                Location = new Point(0, 0),
                Size = new Size(cw, S(238))
            };
            pnlMacroDynamic.Controls.Add(pnlMacroStandardInputs);

            pnlMacroStandardInputs.Controls.Add(new Label
            {
                Text = "1. Обычное нажатие (без мода):",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(0, S(2)),
                Size = new Size(S(246), S(17))
            });
            pnlMacroStandardInputs.Controls.Add(new Label
            {
                Text = "Уровень:",
                Font = new Font("Segoe UI", 8.2f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(254), S(2)),
                Size = new Size(S(86), S(17)),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            });

            txtMacroBaseSpell = new TextBox
            {
                Text = "Свет небес",
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(0, S(20)),
                Size = new Size(S(246), S(25)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            pnlMacroStandardInputs.Controls.Add(txtMacroBaseSpell);

            txtMacroBaseRank = new TextBox
            {
                Text = string.Empty,
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(254), S(20)),
                Size = new Size(S(86), S(25)),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            pnlMacroStandardInputs.Controls.Add(txtMacroBaseRank);

            pnlMacroStandardInputs.Controls.Add(new Label { Text = "2. Мод 1:", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = ColGold, BackColor = Color.Transparent, Location = new Point(0, S(51)), Size = new Size(S(78), S(17)) });
            pnlMacroStandardInputs.Controls.Add(new Label { Text = "Способность (пусто = та же):", Font = new Font("Segoe UI", 8.1f), ForeColor = ColMuted, BackColor = Color.Transparent, Location = new Point(S(84), S(51)), Size = new Size(S(164), S(17)) });
            pnlMacroStandardInputs.Controls.Add(new Label { Text = "Уровень:", Font = new Font("Segoe UI", 8.1f), ForeColor = ColMuted, BackColor = Color.Transparent, Location = new Point(S(254), S(51)), Size = new Size(S(86), S(17)), Anchor = AnchorStyles.Top | AnchorStyles.Right });

            cmbMacroMod1Key = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(0, S(69)),
                Size = new Size(S(78), S(26))
            };
            cmbMacroMod1Key.Items.AddRange(new object[] { "Shift", "Alt", "Ctrl" });
            cmbMacroMod1Key.SelectedIndex = 0;
            pnlMacroStandardInputs.Controls.Add(cmbMacroMod1Key);

            txtMacroMod1Spell = new TextBox
            {
                Text = string.Empty,
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(84), S(69)),
                Size = new Size(S(162), S(25)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            pnlMacroStandardInputs.Controls.Add(txtMacroMod1Spell);

            txtMacroMod1Rank = new TextBox
            {
                Text = "1",
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(254), S(69)),
                Size = new Size(S(86), S(25)),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            pnlMacroStandardInputs.Controls.Add(txtMacroMod1Rank);

            pnlMacroStandardInputs.Controls.Add(new Label { Text = "3. Мод 2:", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = WowPalette.GoldMuted, BackColor = Color.Transparent, Location = new Point(0, S(101)), Size = new Size(S(78), S(17)) });
            pnlMacroStandardInputs.Controls.Add(new Label { Text = "Способность (опц.):", Font = new Font("Segoe UI", 8.1f), ForeColor = ColMuted, BackColor = Color.Transparent, Location = new Point(S(84), S(101)), Size = new Size(S(164), S(17)) });
            pnlMacroStandardInputs.Controls.Add(new Label { Text = "Уровень:", Font = new Font("Segoe UI", 8.1f), ForeColor = ColMuted, BackColor = Color.Transparent, Location = new Point(S(254), S(101)), Size = new Size(S(86), S(17)), Anchor = AnchorStyles.Top | AnchorStyles.Right });

            cmbMacroMod2Key = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(0, S(119)),
                Size = new Size(S(78), S(26))
            };
            cmbMacroMod2Key.Items.AddRange(new object[] { "Нет", "Alt", "Ctrl", "Shift" });
            cmbMacroMod2Key.SelectedIndex = 0;
            pnlMacroStandardInputs.Controls.Add(cmbMacroMod2Key);

            txtMacroMod2Spell = new TextBox
            {
                Text = string.Empty,
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(84), S(119)),
                Size = new Size(S(162), S(25)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            pnlMacroStandardInputs.Controls.Add(txtMacroMod2Spell);

            txtMacroMod2Rank = new TextBox
            {
                Text = string.Empty,
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(254), S(119)),
                Size = new Size(S(86), S(25)),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            pnlMacroStandardInputs.Controls.Add(txtMacroMod2Rank);

            pnlMacroStandardInputs.Controls.Add(new Label
            {
                Text = "Подсказка: пустой «Уровень» = максимальный изученный ранг. Если «Способность» у Мода 1 пустая, а Ур.=1 — сработает пониженный ранг того же спелла для экономии маны или быстрой подхилки.",
                Font = new Font("Segoe UI", 8.1f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.FromArgb(24, 21, 18),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(S(6), S(5), S(6), S(5)),
                Location = new Point(0, S(156)),
                Size = new Size(cw, S(76)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            });

            // 2. CastSequence inputs
            pnlMacroSequenceInputs = new DoubleBufferedPanel
            {
                BackColor = Color.Transparent,
                Visible = false,
                Location = new Point(0, 0),
                Size = new Size(cw, S(238))
            };
            pnlMacroDynamic.Controls.Add(pnlMacroSequenceInputs);

            pnlMacroSequenceInputs.Controls.Add(new Label
            {
                Text = "Добавить шаг в /castsequence:",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(0, S(2)),
                Size = new Size(S(210), S(17))
            });

            lblSeqRank = new Label
            {
                Text = "Ур.:",
                Font = new Font("Segoe UI", 8.1f),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(216), S(2)),
                Size = new Size(S(48), S(17))
            };
            pnlMacroSequenceInputs.Controls.Add(lblSeqRank);

            txtSeqSpell = new TextBox
            {
                Text = string.Empty,
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(0, S(20)),
                Size = new Size(S(210), S(24))
            };
            pnlMacroSequenceInputs.Controls.Add(txtSeqSpell);

            txtSeqRank = new TextBox
            {
                Text = string.Empty,
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(216), S(20)),
                Size = new Size(S(48), S(24))
            };
            pnlMacroSequenceInputs.Controls.Add(txtSeqRank);

            btnSeqAdd = CreateButton("+ Доб.", S(270), S(19), S(70), S(26), WowButtonStyle.AmberGold);
            btnSeqAdd.Font = new Font("Segoe UI", 8.3f, FontStyle.Bold);
            btnSeqAdd.Click += delegate
            {
                AddSequenceStep(txtSeqSpell.Text, txtSeqRank.Text);
                txtSeqSpell.Text = string.Empty;
                txtSeqRank.Text = string.Empty;
                txtSeqSpell.Focus();
            };
            pnlMacroSequenceInputs.Controls.Add(btnSeqAdd);

            pnlMacroSequenceInputs.Controls.Add(new Label
            {
                Text = "Очередь нажатий (срабатывают по кругу):",
                Font = new Font("Segoe UI", 8.3f, FontStyle.Bold),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(0, S(49)),
                Size = new Size(cw, S(16))
            });

            lstSeqSteps = new ListBox
            {
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                IntegralHeight = false,
                Location = new Point(0, S(67)),
                Size = new Size(S(264), S(96))
            };
            pnlMacroSequenceInputs.Controls.Add(lstSeqSteps);

            btnSeqUp = CreateButton("↑ Вверх", S(270), S(67), S(70), S(22), WowButtonStyle.DarkIron);
            btnSeqUp.Font = new Font("Segoe UI", 8f, FontStyle.Regular);
            btnSeqUp.Click += delegate { MoveSequenceStep(-1); };
            pnlMacroSequenceInputs.Controls.Add(btnSeqUp);

            btnSeqDown = CreateButton("↓ Вниз", S(270), S(91), S(70), S(22), WowButtonStyle.DarkIron);
            btnSeqDown.Font = new Font("Segoe UI", 8f, FontStyle.Regular);
            btnSeqDown.Click += delegate { MoveSequenceStep(1); };
            pnlMacroSequenceInputs.Controls.Add(btnSeqDown);

            btnSeqRemove = CreateButton("Убрать", S(270), S(115), S(70), S(22), WowButtonStyle.Danger);
            btnSeqRemove.Font = new Font("Segoe UI", 8f, FontStyle.Regular);
            btnSeqRemove.Click += delegate { RemoveSelectedSequenceStep(); };
            pnlMacroSequenceInputs.Controls.Add(btnSeqRemove);

            btnSeqClear = CreateButton("Очистить", S(270), S(139), S(70), S(22), WowButtonStyle.DarkIron);
            btnSeqClear.Font = new Font("Segoe UI", 8f, FontStyle.Regular);
            btnSeqClear.Click += delegate
            {
                currentSeqSteps.Clear();
                RefreshSequenceListBox();
                RebuildMacroOutput();
            };
            pnlMacroSequenceInputs.Controls.Add(btnSeqClear);

            pnlMacroSequenceInputs.Controls.Add(new Label
            {
                Text = "Сброс серии на 1-й шаг (reset=...):",
                Font = new Font("Segoe UI", 8.3f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(0, S(169)),
                Size = new Size(cw, S(16))
            });

            chkSeqResetTarget = new CheckBox
            {
                Text = "смена цели",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.2f),
                Location = new Point(0, S(187)),
                Size = new Size(S(102), S(22))
            };
            pnlMacroSequenceInputs.Controls.Add(chkSeqResetTarget);

            chkSeqResetCombat = new CheckBox
            {
                Text = "выход из боя",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.2f),
                Location = new Point(S(104), S(187)),
                Size = new Size(S(118), S(22))
            };
            pnlMacroSequenceInputs.Controls.Add(chkSeqResetCombat);

            lblSeqResetSec = new Label
            {
                Text = "сек:",
                Font = new Font("Segoe UI", 8.2f),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(232), S(189)),
                Size = new Size(S(32), S(18))
            };
            pnlMacroSequenceInputs.Controls.Add(lblSeqResetSec);

            nudSeqResetSec = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 120,
                Value = 8,
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(268), S(187)),
                Size = new Size(S(64), S(22))
            };
            pnlMacroSequenceInputs.Controls.Add(nudSeqResetSec);

            pnlMacroSequenceInputs.Controls.Add(new Label
            {
                Text = "Мод:",
                Font = new Font("Segoe UI", 8.2f),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(0, S(215)),
                Size = new Size(S(38), S(18))
            });

            cmbSeqResetMod = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(S(40), S(212)),
                Size = new Size(S(88), S(24))
            };
            cmbSeqResetMod.Items.AddRange(new object[] { "Нет", "shift", "ctrl", "alt" });
            cmbSeqResetMod.SelectedIndex = 0;
            pnlMacroSequenceInputs.Controls.Add(cmbSeqResetMod);

            chkSeqMouseover = new CheckBox
            {
                Text = "@mouseover для серии",
                Checked = false,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.2f),
                Location = new Point(S(136), S(213)),
                Size = new Size(S(204), S(22))
            };
            pnlMacroSequenceInputs.Controls.Add(chkSeqMouseover);

            // Directives & Options
            pnlMacroBuildCol.Controls.Add(new Label
            {
                Text = "Дополнительные директивы WoW 3.3.5a:",
                Font = new Font("Segoe UI", 8.4f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(392)),
                Size = new Size(cw, S(17))
            });

            chkMacroTooltip = new CheckBox
            {
                Text = "#showtooltip",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.4f),
                Location = new Point(S(12), S(412)),
                Size = new Size(S(112), S(22))
            };
            pnlMacroBuildCol.Controls.Add(chkMacroTooltip);

            chkMacroSelf = new CheckBox
            {
                Text = "[@player] себе",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.4f),
                Location = new Point(S(128), S(412)),
                Size = new Size(S(122), S(22))
            };
            pnlMacroBuildCol.Controls.Add(chkMacroSelf);

            chkMacroStopCast = new CheckBox
            {
                Text = "/stopcasting",
                Checked = false,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.4f),
                Location = new Point(S(252), S(412)),
                Size = new Size(S(104), S(22))
            };
            pnlMacroBuildCol.Controls.Add(chkMacroStopCast);

            chkMacroStartAttack = new CheckBox
            {
                Text = "/startattack",
                Checked = false,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.4f),
                Location = new Point(S(12), S(438)),
                Size = new Size(S(112), S(22))
            };
            pnlMacroBuildCol.Controls.Add(chkMacroStartAttack);

            chkMacroTrinkets = new CheckBox
            {
                Text = "/use 13 и /use 14 (аксессуары)",
                Checked = false,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.4f),
                Location = new Point(S(128), S(438)),
                Size = new Size(S(228), S(22))
            };
            pnlMacroBuildCol.Controls.Add(chkMacroTrinkets);

            WowButton btnMacroClear = CreateButton("Очистить форму", S(12), S(476), S(148), S(36), WowButtonStyle.DarkIron);
            btnMacroClear.Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            btnMacroClear.Click += delegate
            {
                suppressMacroUpdate = true;
                try
                {
                    txtMacroBaseSpell.Text = string.Empty;
                    txtMacroBaseRank.Text = string.Empty;
                    txtMacroMod1Spell.Text = string.Empty;
                    txtMacroMod1Rank.Text = string.Empty;
                    txtMacroMod2Spell.Text = string.Empty;
                    txtMacroMod2Rank.Text = string.Empty;
                    cmbMacroMod2Key.SelectedIndex = 0;
                    currentSeqSteps.Clear();
                    RefreshSequenceListBox();
                    lblMacroCopyStatus.Text = string.Empty;
                }
                finally { suppressMacroUpdate = false; }
                RebuildMacroOutput();
            };
            pnlMacroBuildCol.Controls.Add(btnMacroClear);

            pnlMacroBuildCol.Controls.Add(new Label
            {
                Text = "Макрос пересчитывается\nавтоматически при вводе",
                Font = new Font("Segoe UI", 8.1f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(170), S(477)),
                Size = new Size(S(184), S(34))
            });
        }

        private void BuildMacroResultColumn()
        {
            int cw = S(316);

            pnlMacroResultCol.Controls.Add(new Label
            {
                Text = "Пресеты (в 1 клик):",
                Font = new Font("Georgia", 10.2f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(10)),
                Size = new Size(cw, S(20))
            });

            for (int i = 0; i < 4; i++)
            {
                int capturedIdx = i;
                btnMacroPresets[i] = CreateButton("", S(12), S(34), S(154), S(26), WowButtonStyle.DarkIron);
                btnMacroPresets[i].Font = new Font("Segoe UI", 8.2f, FontStyle.Regular);
                btnMacroPresets[i].Click += delegate { OnPresetButtonClicked(capturedIdx); };
                pnlMacroResultCol.Controls.Add(btnMacroPresets[i]);
            }

            pnlMacroResultCol.Controls.Add(new Label
            {
                Text = "Готовый макрос:",
                Font = new Font("Segoe UI", 8.7f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(96)),
                Size = new Size(S(150), S(20))
            });

            WowButton btnMacroCopy = CreateButton("Скопировать", S(214), S(92), S(114), S(26), WowButtonStyle.AmberGold);
            btnMacroCopy.Font = new Font("Segoe UI", 8.6f, FontStyle.Bold);
            btnMacroCopy.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnMacroCopy.Click += delegate
            {
                string txt = txtMacroOutput.Text;
                if (string.IsNullOrWhiteSpace(txt))
                {
                    lblMacroCopyStatus.ForeColor = ColWarn;
                    lblMacroCopyStatus.Text = "Сначала добавьте заклинание.";
                    return;
                }
                try
                {
                    Clipboard.SetText(txt);
                    lblMacroCopyStatus.ForeColor = ColGood;
                    lblMacroCopyStatus.Text = "Скопировано! В WoW нажмите /m и Ctrl+V.";
                }
                catch (Exception ex)
                {
                    lblMacroCopyStatus.ForeColor = ColErr;
                    lblMacroCopyStatus.Text = "Ошибка буфера: " + ex.Message;
                }
            };
            pnlMacroResultCol.Controls.Add(btnMacroCopy);

            txtMacroOutput = new TextBox
            {
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 9.1f, FontStyle.Regular),
                Location = new Point(S(12), S(122)),
                Size = new Size(cw, S(92)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            pnlMacroResultCol.Controls.Add(txtMacroOutput);

            lblMacroLength = new Label
            {
                Text = "Длина: 0 / 255 символов",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = ColGood,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(218)),
                Size = new Size(cw, S(18)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            pnlMacroResultCol.Controls.Add(lblMacroLength);

            pnlMacroResultCol.Controls.Add(new Label
            {
                Text = "Что сделает и сценарии использования:",
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(240)),
                Size = new Size(cw, S(18))
            });

            txtMacroExplain = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(24, 21, 18),
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 8.3f, FontStyle.Regular),
                Location = new Point(S(12), S(260)),
                Size = new Size(cw, S(146)),
                TabStop = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            pnlMacroResultCol.Controls.Add(txtMacroExplain);

            pnlMacroResultCol.Controls.Add(new Label
            {
                Text = "Записать в игру (macros-cache.txt):",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(412)),
                Size = new Size(cw, S(18))
            });

            pnlMacroResultCol.Controls.Add(new Label
            {
                Text = "Имя:",
                Font = new Font("Segoe UI", 8.2f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(437)),
                Size = new Size(S(36), S(18))
            });

            txtMacroSaveName = new TextBox
            {
                Text = "Свет+",
                MaxLength = 16,
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(50), S(434)),
                Size = new Size(S(108), S(24))
            };
            pnlMacroResultCol.Controls.Add(txtMacroSaveName);

            pnlMacroResultCol.Controls.Add(new Label
            {
                Text = "Перс:",
                Font = new Font("Segoe UI", 8.2f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(164), S(437)),
                Size = new Size(S(40), S(18))
            });

            cmbMacroSaveTarget = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(S(206), S(433)),
                Size = new Size(S(122), S(26)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            pnlMacroResultCol.Controls.Add(cmbMacroSaveTarget);

            WowButton btnMacroWriteWow = CreateButton("Сохранить макрос в WoW (с бэкапом)", S(12), S(466), cw, S(34), WowButtonStyle.Emerald);
            btnMacroWriteWow.Font = new Font("Segoe UI", 9.1f, FontStyle.Bold);
            btnMacroWriteWow.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnMacroWriteWow.Click += BtnMacroWriteWow_Click;
            pnlMacroResultCol.Controls.Add(btnMacroWriteWow);

            lblMacroCopyStatus = new Label
            {
                Text = string.Empty,
                Font = new Font("Segoe UI", 8.4f, FontStyle.Bold),
                ForeColor = ColGood,
                BackColor = Color.Transparent,
                Location = new Point(S(12), S(504)),
                Size = new Size(cw, S(22)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            pnlMacroResultCol.Controls.Add(lblMacroCopyStatus);
        }

        private void WireMacroRebuildEvents()
        {
            EventHandler rebuildHandler = delegate
            {
                if (!suppressMacroUpdate) RebuildMacroOutput();
            };
            rbMacroMouseover.CheckedChanged += rebuildHandler;
            rbMacroModifier.CheckedChanged += rebuildHandler;
            rbMacroCombo.CheckedChanged += rebuildHandler;
            rbMacroSequence.CheckedChanged += rebuildHandler;
            cmbMacroTarget.SelectedIndexChanged += rebuildHandler;
            cmbMacroLocale.SelectedIndexChanged += delegate
            {
                RefreshSequenceListBox();
                if (!suppressMacroUpdate) RebuildMacroOutput();
            };
            txtMacroBaseSpell.TextChanged += rebuildHandler;
            txtMacroBaseRank.TextChanged += rebuildHandler;
            cmbMacroMod1Key.SelectedIndexChanged += rebuildHandler;
            txtMacroMod1Spell.TextChanged += rebuildHandler;
            txtMacroMod1Rank.TextChanged += rebuildHandler;
            cmbMacroMod2Key.SelectedIndexChanged += rebuildHandler;
            txtMacroMod2Spell.TextChanged += rebuildHandler;
            txtMacroMod2Rank.TextChanged += rebuildHandler;
            chkSeqResetTarget.CheckedChanged += rebuildHandler;
            chkSeqResetCombat.CheckedChanged += rebuildHandler;
            nudSeqResetSec.ValueChanged += rebuildHandler;
            cmbSeqResetMod.SelectedIndexChanged += rebuildHandler;
            chkSeqMouseover.CheckedChanged += rebuildHandler;
            chkMacroTooltip.CheckedChanged += rebuildHandler;
            chkMacroSelf.CheckedChanged += rebuildHandler;
            chkMacroStopCast.CheckedChanged += rebuildHandler;
            chkMacroStartAttack.CheckedChanged += rebuildHandler;
            chkMacroTrinkets.CheckedChanged += rebuildHandler;
        }

        private async void EnsureMacrosInitializedAsync()
        {
            if (macrosInitialized) return;
            macrosInitialized = true;

            string wowDir = await ResolveWowDirAsync();
            if (this.IsDisposed || string.IsNullOrEmpty(wowDir)) return;

            Task<List<WowMacroTarget>> targetsTask = Task.Run(() => MacroFileStore.DiscoverTargets(wowDir));
            Task iconsTask = PreloadMacroIconsAsync(wowDir);

            List<WowMacroTarget> targets = await targetsTask;
            if (!this.IsDisposed && targets != null)
            {
                macroSaveTargets = targets;
                cmbMacroSaveTarget.Items.Clear();
                for (int i = 0; i < macroSaveTargets.Count; i++)
                {
                    cmbMacroSaveTarget.Items.Add(macroSaveTargets[i]);
                }
                if (cmbMacroSaveTarget.Items.Count > 0) cmbMacroSaveTarget.SelectedIndex = 0;
            }

            await iconsTask;
        }

        private async Task PreloadMacroIconsAsync(string wowDir)
        {
            if (macroIconsLoaded || string.IsNullOrEmpty(wowDir)) return;
            macroIconsLoaded = true;

            List<WowClassProfile> profiles = MacroBuilder.GetAllClassProfiles();
            Dictionary<string, Image> batch = await Task.Run(() =>
            {
                var map = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
                int iconSize = S(56);
                for (int i = 0; i < profiles.Count; i++)
                {
                    WowClassProfile p = profiles[i];
                    if (!map.ContainsKey(p.IconName))
                    {
                        map[p.IconName] = WowIconCache.GetIcon(wowDir, p.IconName, p.ClassColor, p.Name, iconSize);
                    }
                    for (int j = 0; j < p.Spells.Count; j++)
                    {
                        ClassSpellEntry sp = p.Spells[j];
                        if (!map.ContainsKey(sp.IconName))
                        {
                            map[sp.IconName] = WowIconCache.GetIcon(wowDir, sp.IconName, sp.FallbackColor, sp.Name, iconSize);
                        }
                    }
                }
                return map;
            });

            if (this.IsDisposed) return;

            foreach (KeyValuePair<string, Image> kv in batch)
            {
                loadedMacroIcons[kv.Key] = kv.Value;
            }

            RefreshMacroIconsInUi();
        }

        private Image GetCachedMacroIcon(string iconName)
        {
            if (string.IsNullOrEmpty(iconName)) return null;
            Image img;
            if (loadedMacroIcons.TryGetValue(iconName, out img)) return img;
            return null;
        }

        private void RefreshMacroIconsInUi()
        {
            if (classPickerCards != null)
            {
                for (int i = 0; i < classPickerCards.Length; i++)
                {
                    if (classPickerCards[i] != null) classPickerCards[i].Invalidate();
                }
            }
            if (picWorkspaceClassIcon != null) picWorkspaceClassIcon.Invalidate();
            if (pnlSpellbookIcons != null)
            {
                foreach (Control ctrl in pnlSpellbookIcons.Controls) ctrl.Invalidate();
            }
        }

        private void ShowMacroClassPicker()
        {
            pnlMacroWorkspace.Visible = false;
            pnlMacroClassPicker.Visible = true;
        }

        private void OpenMacroClassWorkspace(WowClassProfile profile, bool startInListMode, bool startInSequenceMode)
        {
            selectedClassProfile = profile;
            hoveredSpellKey = null;
            selectedSpellKey = null;

            bool hasClass = (profile != null);
            btnPopularMacros.Visible = hasClass;
            btnSpellViewIcons.Visible = hasClass;
            btnSpellViewList.Visible = hasClass;
            lblSpellInsertTarget.Visible = hasClass;
            cmbSpellInsertTarget.Visible = hasClass;
            picWorkspaceClassIcon.Visible = hasClass;

            if (hasClass)
            {
                lblWorkspaceClass.Location = new Point(S(150), S(8));
                lblWorkspaceClass.Size = new Size(S(154), S(28));
                lblWorkspaceClass.Text = profile.Name;
                lblWorkspaceClass.ForeColor = profile.ClassColor;
                PopulateSpellbookControls(profile);
                SetSpellbookViewMode(startInListMode);
            }
            else
            {
                lblWorkspaceClass.Location = new Point(S(112), S(8));
                lblWorkspaceClass.Size = new Size(S(360), S(28));
                lblWorkspaceClass.Text = "Кастомный макрос (своё заклинание)";
                lblWorkspaceClass.ForeColor = ColGold;
            }

            ShowPopularMacrosPanel(false);
            LayoutMacroWorkspaceColumns();
            RefreshClassPresetButtons();

            if (startInSequenceMode)
            {
                OnPresetButtonClicked(3);
            }
            else if (hasClass && currentClassPresets.Count > 0)
            {
                OnPresetButtonClicked(0);
            }
            else
            {
                RebuildMacroOutput();
            }

            pnlMacroClassPicker.Visible = false;
            pnlMacroWorkspace.Visible = true;
            picWorkspaceClassIcon.Invalidate();
        }

        private void LayoutMacroWorkspaceColumns()
        {
            int colY = S(52);
            int colH = S(536);

            if (selectedClassProfile != null)
            {
                pnlSpellbookCol.Visible = true;
                pnlMacroBuildCol.Location = new Point(S(308), colY);
                pnlMacroBuildCol.Size = new Size(S(364), colH);
                pnlMacroResultCol.Location = new Point(S(684), colY);
                pnlMacroResultCol.Size = new Size(S(340), colH);
            }
            else
            {
                pnlSpellbookCol.Visible = false;
                pnlMacroBuildCol.Location = new Point(0, colY);
                pnlMacroBuildCol.Size = new Size(S(504), colH);
                pnlMacroResultCol.Location = new Point(S(520), colY);
                pnlMacroResultCol.Size = new Size(S(504), colH);
            }

            int buildW = pnlMacroBuildCol.Width - S(24);
            pnlMacroDynamic.Bounds = new Rectangle(S(12), S(148), buildW, S(238));
            pnlMacroStandardInputs.Bounds = new Rectangle(0, 0, buildW, S(238));
            pnlMacroSequenceInputs.Bounds = new Rectangle(0, 0, buildW, S(238));

            int rightBtnW = S(70);
            int rankW = S(48);
            int gap = S(6);
            int seqSpellW = buildW - rightBtnW - rankW - gap * 2;
            txtSeqSpell.Bounds = new Rectangle(0, S(20), seqSpellW, S(24));
            lblSeqRank.Bounds = new Rectangle(seqSpellW + gap, S(2), rankW, S(17));
            txtSeqRank.Bounds = new Rectangle(seqSpellW + gap, S(20), rankW, S(24));
            btnSeqAdd.Bounds = new Rectangle(buildW - rightBtnW, S(19), rightBtnW, S(26));

            int listW = buildW - rightBtnW - gap;
            lstSeqSteps.Bounds = new Rectangle(0, S(67), listW, S(96));
            btnSeqUp.Bounds = new Rectangle(buildW - rightBtnW, S(67), rightBtnW, S(22));
            btnSeqDown.Bounds = new Rectangle(buildW - rightBtnW, S(91), rightBtnW, S(22));
            btnSeqRemove.Bounds = new Rectangle(buildW - rightBtnW, S(115), rightBtnW, S(22));
            btnSeqClear.Bounds = new Rectangle(buildW - rightBtnW, S(139), rightBtnW, S(22));

            int nudW = S(64);
            int secLblW = S(32);
            nudSeqResetSec.Bounds = new Rectangle(buildW - nudW, S(187), nudW, S(22));
            lblSeqResetSec.Bounds = new Rectangle(buildW - nudW - secLblW - S(4), S(189), secLblW, S(18));
            chkSeqMouseover.Bounds = new Rectangle(S(136), S(213), buildW - S(136), S(22));

            int pW = (pnlMacroResultCol.Width - S(32)) / 2;
            int pH = S(26);
            btnMacroPresets[0].Location = new Point(S(12), S(34));
            btnMacroPresets[0].Size = new Size(pW, pH);
            btnMacroPresets[1].Location = new Point(S(12) + pW + S(8), S(34));
            btnMacroPresets[1].Size = new Size(pW, pH);
            btnMacroPresets[2].Location = new Point(S(12), S(64));
            btnMacroPresets[2].Size = new Size(pW, pH);
            btnMacroPresets[3].Location = new Point(S(12) + pW + S(8), S(64));
            btnMacroPresets[3].Size = new Size(pW, pH);
        }

        private void SetSpellbookViewMode(bool listMode)
        {
            macroSpellListMode = listMode;
            pnlSpellbookIcons.Visible = !listMode;
            pnlSpellbookList.Visible = listMode;

            btnSpellViewIcons.ButtonStyle = listMode ? WowButtonStyle.DarkIron : WowButtonStyle.AmberGold;
            btnSpellViewList.ButtonStyle = listMode ? WowButtonStyle.AmberGold : WowButtonStyle.DarkIron;
            btnSpellViewIcons.Invalidate();
            btnSpellViewList.Invalidate();
        }

        private void PopulateSpellbookControls(WowClassProfile profile)
        {
            pnlSpellbookIcons.SuspendLayout();
            while (pnlSpellbookIcons.Controls.Count > 0)
            {
                Control c = pnlSpellbookIcons.Controls[0];
                pnlSpellbookIcons.Controls.RemoveAt(0);
                c.Dispose();
            }

            lstSpellbook.Items.Clear();

            if (profile != null)
            {
                int tileX = S(4);
                int tileW = S(244);
                int tileH = S(58);
                int gapY = S(6);

                for (int i = 0; i < profile.Spells.Count; i++)
                {
                    ClassSpellEntry sp = profile.Spells[i];
                    lstSpellbook.Items.Add(sp);

                    int y = S(4) + i * (tileH + gapY);
                    var tile = new DoubleBufferedPanel
                    {
                        BackColor = Color.FromArgb(204, 173, 126),
                        Location = new Point(tileX, y),
                        Size = new Size(tileW, tileH),
                        Cursor = Cursors.Hand
                    };

                    ClassSpellEntry capturedSpell = sp;
                    tile.Paint += delegate(object s, PaintEventArgs pe)
                    {
                        bool hov = string.Equals(hoveredSpellKey, capturedSpell.Name, StringComparison.OrdinalIgnoreCase);
                        bool sel = string.Equals(selectedSpellKey, capturedSpell.Name, StringComparison.OrdinalIgnoreCase);
                        Image img = GetCachedMacroIcon(capturedSpell.IconName);
                        SpellbookRenderer.DrawSpellbookTile(pe.Graphics, new Rectangle(0, 0, tile.Width - 1, tile.Height - 1), img, capturedSpell.Name, hov, sel, dpiScale);
                    };

                    tile.MouseEnter += delegate
                    {
                        hoveredSpellKey = capturedSpell.Name;
                        tile.Invalidate();
                    };
                    tile.MouseLeave += delegate
                    {
                        if (string.Equals(hoveredSpellKey, capturedSpell.Name, StringComparison.OrdinalIgnoreCase))
                        {
                            hoveredSpellKey = null;
                            tile.Invalidate();
                        }
                    };
                    tile.MouseClick += delegate { OnSpellbookEntryClicked(capturedSpell); };

                    pnlSpellbookIcons.Controls.Add(tile);
                }
            }

            pnlSpellbookIcons.AutoScrollMargin = new Size(0, S(6));
            pnlSpellbookIcons.ResumeLayout(true);
        }

        private void LstSpellbook_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= lstSpellbook.Items.Count) return;
            var sp = lstSpellbook.Items[e.Index] as ClassSpellEntry;
            if (sp == null) return;

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color bg = selected ? Color.FromArgb(62, 50, 34) : ((e.Index % 2 == 0) ? ColInput : Color.FromArgb(28, 25, 22));
            using (var br = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(br, e.Bounds);
            }

            string tag = "[" + sp.Category + "]";
            using (var tagFont = new Font("Segoe UI", 8.0f, FontStyle.Bold))
            using (var nameFont = new Font("Segoe UI", 8.9f, FontStyle.Regular))
            using (var tagBrush = new SolidBrush(WowPalette.AmberGold))
            using (var nameBrush = new SolidBrush(ColText))
            {
                var tagRect = new Rectangle(e.Bounds.X + S(6), e.Bounds.Y + S(5), S(68), e.Bounds.Height - S(8));
                var nameRect = new Rectangle(e.Bounds.X + S(74), e.Bounds.Y + S(5), e.Bounds.Width - S(80), e.Bounds.Height - S(8));
                e.Graphics.DrawString(tag, tagFont, tagBrush, tagRect);
                e.Graphics.DrawString(sp.Name, nameFont, nameBrush, nameRect);
            }

            if (selected) e.DrawFocusRectangle();
        }

        private void LstSpellbook_MouseClick(object sender, MouseEventArgs e)
        {
            int idx = lstSpellbook.IndexFromPoint(e.Location);
            if (idx < 0 || idx >= lstSpellbook.Items.Count) return;
            var sp = lstSpellbook.Items[idx] as ClassSpellEntry;
            if (sp != null) OnSpellbookEntryClicked(sp);
        }

        private void OnSpellbookEntryClicked(ClassSpellEntry spell)
        {
            if (spell == null) return;
            selectedSpellKey = spell.Name;
            foreach (Control c in pnlSpellbookIcons.Controls) c.Invalidate();

            int slotMode = cmbSpellInsertTarget.SelectedIndex;
            bool forceSeq = (slotMode == 3) || (slotMode == 0 && rbMacroSequence.Checked);

            if (forceSeq)
            {
                if (!rbMacroSequence.Checked)
                {
                    suppressMacroUpdate = true;
                    rbMacroSequence.Checked = true;
                    suppressMacroUpdate = false;
                }
                AddSequenceStep(spell.Name, string.Empty);
                lblMacroCopyStatus.ForeColor = ColGood;
                lblMacroCopyStatus.Text = "В серию добавлено: " + spell.Name;
                return;
            }

            suppressMacroUpdate = true;
            try
            {
                if (rbMacroSequence.Checked) rbMacroCombo.Checked = true;

                if (slotMode == 1)
                {
                    txtMacroMod1Spell.Text = spell.Name;
                    lblMacroCopyStatus.Text = "В Мод 1 подставлено: " + spell.Name;
                }
                else if (slotMode == 2)
                {
                    if (cmbMacroMod2Key.SelectedIndex == 0) cmbMacroMod2Key.SelectedIndex = 1;
                    txtMacroMod2Spell.Text = spell.Name;
                    lblMacroCopyStatus.Text = "В Мод 2 подставлено: " + spell.Name;
                }
                else
                {
                    txtMacroBaseSpell.Text = spell.Name;
                    cmbMacroTarget.SelectedIndex = (spell.RecommendedTarget == MacroTargetType.EnemyHarm)
                        ? 1
                        : (spell.RecommendedTarget == MacroTargetType.AnyExists ? 2 : 0);
                    lblMacroCopyStatus.Text = "В основу подставлено: " + spell.Name;
                }
                lblMacroCopyStatus.ForeColor = ColGold;
            }
            finally
            {
                suppressMacroUpdate = false;
            }

            RebuildMacroOutput();
        }

        private void AddSequenceStep(string spell, string rank)
        {
            string s = (spell ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(s)) return;
            currentSeqSteps.Add(new SequenceStep(s, (rank ?? string.Empty).Trim()));
            RefreshSequenceListBox();
            RebuildMacroOutput();
        }

        private void MoveSequenceStep(int delta)
        {
            int idx = lstSeqSteps.SelectedIndex;
            if (idx < 0) return;
            int next = idx + delta;
            if (next < 0 || next >= currentSeqSteps.Count) return;

            SequenceStep item = currentSeqSteps[idx];
            currentSeqSteps.RemoveAt(idx);
            currentSeqSteps.Insert(next, item);
            RefreshSequenceListBox();
            lstSeqSteps.SelectedIndex = next;
            RebuildMacroOutput();
        }

        private void RemoveSelectedSequenceStep()
        {
            int idx = lstSeqSteps.SelectedIndex;
            if (idx < 0 || idx >= currentSeqSteps.Count) return;
            currentSeqSteps.RemoveAt(idx);
            RefreshSequenceListBox();
            if (currentSeqSteps.Count > 0)
            {
                lstSeqSteps.SelectedIndex = Math.Min(idx, currentSeqSteps.Count - 1);
            }
            RebuildMacroOutput();
        }

        private void RefreshSequenceListBox()
        {
            lstSeqSteps.BeginUpdate();
            lstSeqSteps.Items.Clear();
            MacroRankLocale loc = (cmbMacroLocale != null && cmbMacroLocale.SelectedIndex == 1)
                ? MacroRankLocale.EnglishRank
                : MacroRankLocale.RussianUroven;
            for (int i = 0; i < currentSeqSteps.Count; i++)
            {
                string stepText = MacroBuilder.FormatSpellWithRank(currentSeqSteps[i].Spell, currentSeqSteps[i].Rank, loc);
                lstSeqSteps.Items.Add(string.Format("{0}. {1}", i + 1, stepText));
            }
            lstSeqSteps.EndUpdate();
        }

        private void RefreshClassPresetButtons()
        {
            if (selectedClassProfile != null)
            {
                currentClassPresets = MacroBuilder.GetPresetsForClass(selectedClassProfile.Name);
            }
            else
            {
                currentClassPresets = new List<ClassMacroPreset>
                {
                    new ClassMacroPreset
                    {
                        Title = "Хил по маусоверу",
                        MacroName = "ХилMO",
                        Spec = new MacroSpec
                        {
                            Mode = MacroMode.MouseoverOnly,
                            TargetType = MacroTargetType.FriendlyHelp,
                            BaseSpell = "Быстрое исцеление",
                            IncludeShowTooltip = true,
                            FallbackSelfPlayer = true
                        }
                    },
                    new ClassMacroPreset
                    {
                        Title = "Мод Shift (ранг)",
                        MacroName = "Ранг",
                        Spec = new MacroSpec
                        {
                            Mode = MacroMode.MouseoverAndModifier,
                            TargetType = MacroTargetType.FriendlyHelp,
                            BaseSpell = "Волна исцеления",
                            Mod1Key = "Shift",
                            Mod1Rank = "1",
                            IncludeShowTooltip = true,
                            FallbackSelfPlayer = true
                        }
                    },
                    new ClassMacroPreset
                    {
                        Title = "Сбитие каста MO",
                        MacroName = "Кик",
                        Spec = new MacroSpec
                        {
                            Mode = MacroMode.MouseoverOnly,
                            TargetType = MacroTargetType.EnemyHarm,
                            BaseSpell = "Удар щитом",
                            IncludeShowTooltip = true,
                            IncludeStopCasting = true
                        }
                    },
                    new ClassMacroPreset
                    {
                        Title = "Кастсеквенс (серия)",
                        MacroName = "Серия",
                        Spec = new MacroSpec
                        {
                            Mode = MacroMode.CastSequence,
                            TargetType = MacroTargetType.FriendlyHelp,
                            SequenceSteps = new List<SequenceStep>
                            {
                                new SequenceStep("Обновление", ""),
                                new SequenceStep("Слово силы: Щит", "")
                            },
                            ResetOnTarget = true,
                            ResetOnCombat = true,
                            ResetSeconds = 8,
                            SequenceUseMouseover = true,
                            IncludeShowTooltip = true
                        }
                    }
                };
            }

            for (int i = 0; i < 4; i++)
            {
                if (i < currentClassPresets.Count)
                {
                    btnMacroPresets[i].Text = currentClassPresets[i].Title;
                    btnMacroPresets[i].Enabled = true;
                }
                else
                {
                    btnMacroPresets[i].Text = "—";
                    btnMacroPresets[i].Enabled = false;
                }
            }
        }

        private void OnPresetButtonClicked(int idx)
        {
            if (idx < 0 || idx >= currentClassPresets.Count) return;
            ClassMacroPreset p = currentClassPresets[idx];
            ApplyMacroPreset(p.Spec, p.MacroName);
        }

        private void ApplyMacroPreset(MacroSpec s, string macroName)
        {
            if (s == null) return;
            suppressMacroUpdate = true;
            try
            {
                rbMacroMouseover.Checked = (s.Mode == MacroMode.MouseoverOnly);
                rbMacroModifier.Checked = (s.Mode == MacroMode.ModifierOnly);
                rbMacroCombo.Checked = (s.Mode == MacroMode.MouseoverAndModifier);
                rbMacroSequence.Checked = (s.Mode == MacroMode.CastSequence);

                cmbMacroTarget.SelectedIndex = (s.TargetType == MacroTargetType.EnemyHarm) ? 1 : (s.TargetType == MacroTargetType.AnyExists ? 2 : 0);
                txtMacroBaseSpell.Text = s.BaseSpell ?? string.Empty;
                txtMacroBaseRank.Text = s.BaseRank ?? string.Empty;

                SelectComboItem(cmbMacroMod1Key, string.IsNullOrEmpty(s.Mod1Key) ? "Shift" : s.Mod1Key);
                txtMacroMod1Spell.Text = s.Mod1Spell ?? string.Empty;
                txtMacroMod1Rank.Text = s.Mod1Rank ?? string.Empty;

                SelectComboItem(cmbMacroMod2Key, string.IsNullOrEmpty(s.Mod2Key) ? "Нет" : s.Mod2Key);
                txtMacroMod2Spell.Text = s.Mod2Spell ?? string.Empty;
                txtMacroMod2Rank.Text = s.Mod2Rank ?? string.Empty;

                currentSeqSteps.Clear();
                if (s.SequenceSteps != null)
                {
                    for (int i = 0; i < s.SequenceSteps.Count; i++)
                    {
                        currentSeqSteps.Add(new SequenceStep(s.SequenceSteps[i].Spell, s.SequenceSteps[i].Rank));
                    }
                }
                chkSeqResetTarget.Checked = s.ResetOnTarget;
                chkSeqResetCombat.Checked = s.ResetOnCombat;
                nudSeqResetSec.Value = Math.Max(0, Math.Min(120, s.ResetSeconds));
                SelectComboItem(cmbSeqResetMod, string.IsNullOrEmpty(s.ResetModKey) ? "Нет" : s.ResetModKey);
                chkSeqMouseover.Checked = s.SequenceUseMouseover;
                RefreshSequenceListBox();

                chkMacroTooltip.Checked = s.IncludeShowTooltip;
                chkMacroSelf.Checked = s.FallbackSelfPlayer;
                chkMacroStopCast.Checked = s.IncludeStopCasting;
                chkMacroStartAttack.Checked = s.IncludeStartAttack;
                chkMacroTrinkets.Checked = s.IncludeTrinkets;
                if (!string.IsNullOrEmpty(macroName)) txtMacroSaveName.Text = macroName;
                lblMacroCopyStatus.Text = string.Empty;
            }
            finally
            {
                suppressMacroUpdate = false;
            }
            RebuildMacroOutput();
        }

        private static void SelectComboItem(ComboBox cmb, string val)
        {
            for (int i = 0; i < cmb.Items.Count; i++)
            {
                if (string.Equals(cmb.Items[i].ToString(), val, StringComparison.OrdinalIgnoreCase))
                {
                    cmb.SelectedIndex = i;
                    return;
                }
            }
            if (cmb.Items.Count > 0) cmb.SelectedIndex = 0;
        }

        private void RebuildMacroOutput()
        {
            MacroMode mode = rbMacroSequence.Checked
                ? MacroMode.CastSequence
                : (rbMacroMouseover.Checked
                    ? MacroMode.MouseoverOnly
                    : (rbMacroModifier.Checked ? MacroMode.ModifierOnly : MacroMode.MouseoverAndModifier));

            bool isSeq = (mode == MacroMode.CastSequence);
            pnlMacroSequenceInputs.Visible = isSeq;
            pnlMacroStandardInputs.Visible = !isSeq;

            bool modsEnabled = (!isSeq && mode != MacroMode.MouseoverOnly);
            cmbMacroMod1Key.Enabled = modsEnabled;
            txtMacroMod1Spell.Enabled = modsEnabled;
            txtMacroMod1Rank.Enabled = modsEnabled;
            cmbMacroMod2Key.Enabled = modsEnabled;
            txtMacroMod2Spell.Enabled = modsEnabled && (cmbMacroMod2Key.SelectedIndex > 0);
            txtMacroMod2Rank.Enabled = modsEnabled && (cmbMacroMod2Key.SelectedIndex > 0);

            MacroTargetType tt = (cmbMacroTarget.SelectedIndex == 1)
                ? MacroTargetType.EnemyHarm
                : (cmbMacroTarget.SelectedIndex == 2 ? MacroTargetType.AnyExists : MacroTargetType.FriendlyHelp);

            chkMacroSelf.Enabled = isSeq
                ? (chkSeqMouseover.Checked && tt == MacroTargetType.FriendlyHelp)
                : (mode != MacroMode.ModifierOnly && tt == MacroTargetType.FriendlyHelp);
            chkMacroStartAttack.Enabled = (tt == MacroTargetType.EnemyHarm);

            string m2 = (cmbMacroMod2Key.SelectedIndex > 0) ? cmbMacroMod2Key.Text : string.Empty;
            string resetMod = (cmbSeqResetMod.SelectedIndex > 0) ? cmbSeqResetMod.Text : string.Empty;

            var spec = new MacroSpec
            {
                Mode = mode,
                TargetType = tt,
                RankLocale = (cmbMacroLocale.SelectedIndex == 1) ? MacroRankLocale.EnglishRank : MacroRankLocale.RussianUroven,
                BaseSpell = txtMacroBaseSpell.Text,
                BaseRank = txtMacroBaseRank.Text,
                Mod1Key = cmbMacroMod1Key.Text,
                Mod1Spell = txtMacroMod1Spell.Text,
                Mod1Rank = txtMacroMod1Rank.Text,
                Mod2Key = m2,
                Mod2Spell = txtMacroMod2Spell.Text,
                Mod2Rank = txtMacroMod2Rank.Text,
                SequenceSteps = new List<SequenceStep>(currentSeqSteps),
                ResetOnTarget = chkSeqResetTarget.Checked,
                ResetOnCombat = chkSeqResetCombat.Checked,
                ResetSeconds = (int)nudSeqResetSec.Value,
                ResetModKey = resetMod,
                SequenceUseMouseover = chkSeqMouseover.Checked,
                IncludeShowTooltip = chkMacroTooltip.Checked,
                FallbackSelfPlayer = chkMacroSelf.Checked,
                IncludeStopCasting = chkMacroStopCast.Checked,
                IncludeStartAttack = chkMacroStartAttack.Checked,
                IncludeTrinkets = chkMacroTrinkets.Checked
            };

            MacroBuildResult res = MacroBuilder.Build(spec);
            txtMacroOutput.Text = res.MacroText;
            txtMacroExplain.Text = res.ExplanationText;
            lblMacroLength.ForeColor = res.ExceedsWowLimit ? ColErr : (res.CharCount > 0 ? ColGood : ColMuted);
            lblMacroLength.Text = res.CharCount > 0
                ? string.Format("Длина: {0} / 255 символов — {1}", res.CharCount, res.ExceedsWowLimit ? "ПРЕВЫШЕН ЛИМИТ WoW!" : "ОК")
                : res.StatusHint;
        }

        private void BtnMacroWriteWow_Click(object sender, EventArgs e)
        {
            WriteNamedMacroToSelectedTarget(txtMacroSaveName.Text, txtMacroOutput.Text, lblMacroCopyStatus);
        }

        private void WriteNamedMacroToSelectedTarget(string macroName, string macroBody, Label statusLabel)
        {
            if (macroSaveTargets.Count == 0 || cmbMacroSaveTarget.SelectedIndex < 0)
            {
                MessageBox.Show(this, "Аккаунты/персонажи WoW не найдены (нужна папка WTF\\Account).", "Нет цели записи", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (BackupManager.IsWowRunning())
            {
                DialogResult warn = MessageBox.Show(this,
                    "World of Warcraft сейчас запущен! Игра перезаписывает macros-cache.txt при выходе из клиента.\nДля надёжной записи лучше сначала закрыть игру.\n\nВсё равно записать сейчас?",
                    "Игра запущена", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (warn != DialogResult.Yes) return;
            }

            WowMacroTarget target = macroSaveTargets[cmbMacroSaveTarget.SelectedIndex];
            try
            {
                bool updated;
                string bakPath;
                MacroFileStore.SaveMacroToFile(target.CacheFilePath, macroName, macroBody, target.IsCharacter, out updated, out bakPath);
                if (statusLabel != null)
                {
                    statusLabel.ForeColor = ColGood;
                    statusLabel.Text = updated
                        ? string.Format("Макрос «{0}» обновлён в игре!", macroName)
                        : string.Format("Макрос «{0}» добавлен в игру!", macroName);
                }
                MessageBox.Show(this,
                    string.Format("Макрос «{0}» успешно {1} в:\n{2}{3}\n\nЗапустите игру и откройте /m.",
                        (macroName ?? string.Empty).Trim(), updated ? "обновлён" : "добавлен", target.CacheFilePath,
                        !string.IsNullOrEmpty(bakPath) ? ("\n\nБэкап файла:\n" + bakPath) : ""),
                    "Записано в WoW", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось записать макрос:\n" + ex.Message, "Ошибка записи", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ==================== VIEW 4: FPS, CVAR & WTF MAINTENANCE ====================
        private void BuildTweaksView()
        {
            btnSubTweakCvar = CreateButton("1. FPS, CPU и настройки CVar (Config.wtf)", pad, S(12), S(380), S(34), WowButtonStyle.Copper);
            btnSubTweakCvar.Font = new Font("Segoe UI", 9.3f, FontStyle.Bold);
            btnSubTweakCvar.Click += delegate { SwitchTweakSubTab(0); };
            pnlViewTweaks.Controls.Add(btnSubTweakCvar);

            btnSubTweakMaint = CreateButton("2. Очистка мусора и Бэкап настроек (WTF)", pad + S(390), S(12), S(380), S(34), WowButtonStyle.DarkIron);
            btnSubTweakMaint.Font = new Font("Segoe UI", 9.3f, FontStyle.Bold);
            btnSubTweakMaint.Click += delegate { SwitchTweakSubTab(1); };
            pnlViewTweaks.Controls.Add(btnSubTweakMaint);

            int yBar = S(54);
            pnlViewTweaks.Controls.Add(new Label
            {
                Text = "Клиент WoW:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ColGold,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(pad, yBar + S(2)),
                Size = new Size(S(108), S(28))
            });

            txtTweakWowDir = new TextBox
            {
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(pad + S(112), yBar + S(2)),
                Size = new Size(innerW - S(358), S(28))
            };
            pnlViewTweaks.Controls.Add(txtTweakWowDir);

            WowButton btnTwBrowse = CreateButton("Обзор...", pad + innerW - S(236), yBar, S(108), S(32), WowButtonStyle.DarkIron);
            btnTwBrowse.Click += delegate
            {
                using (var dlg = new FolderBrowserDialog())
                {
                    dlg.Description = "Выберите папку игры WoW (_forever_)";
                    dlg.ShowNewFolderButton = false;
                    if (Directory.Exists(txtTweakWowDir.Text)) dlg.SelectedPath = txtTweakWowDir.Text;
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        string norm = IconsCore.NormalizeWowDir(dlg.SelectedPath);
                        txtTweakWowDir.Text = !string.IsNullOrEmpty(norm) ? norm : dlg.SelectedPath;
                        RefreshAllTweaksDataAsync();
                    }
                }
            };
            pnlViewTweaks.Controls.Add(btnTwBrowse);

            WowButton btnTwRefresh = CreateButton("Обновить", pad + innerW - S(120), yBar, S(120), S(32), WowButtonStyle.Teal);
            btnTwRefresh.Click += delegate { RefreshAllTweaksDataAsync(); };
            pnlViewTweaks.Controls.Add(btnTwRefresh);

            pnlTweaksCvarSub = new Panel
            {
                BackColor = ColBg,
                Location = new Point(0, S(94)),
                Size = new Size(totalW, bodyH - S(94))
            };
            pnlViewTweaks.Controls.Add(pnlTweaksCvarSub);

            pnlTweaksMaintSub = new Panel
            {
                BackColor = ColBg,
                Location = new Point(0, S(94)),
                Size = new Size(totalW, bodyH - S(94)),
                Visible = false
            };
            pnlViewTweaks.Controls.Add(pnlTweaksMaintSub);

            BuildTweaksCvarSubView();
            BuildTweaksMaintSubView();
        }

        private void SwitchTweakSubTab(int subTab)
        {
            activeTweakSubTab = (subTab == 1) ? 1 : 0;
            pnlTweaksCvarSub.Visible = (activeTweakSubTab == 0);
            pnlTweaksMaintSub.Visible = (activeTweakSubTab == 1);
            btnSubTweakCvar.ButtonStyle = (activeTweakSubTab == 0) ? WowButtonStyle.Copper : WowButtonStyle.DarkIron;
            btnSubTweakMaint.ButtonStyle = (activeTweakSubTab == 1) ? WowButtonStyle.Copper : WowButtonStyle.DarkIron;
        }

        private void BuildTweaksCvarSubView()
        {
            int y = S(4);
            pnlTweaksCvarSub.Controls.Add(new Label
            {
                Text = "Быстрые пресеты:",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                ForeColor = ColMuted,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(pad, y),
                Size = new Size(S(142), S(32))
            });

            WowButton btnQuiet = CreateButton("Тихий ПК (144 FPS / фон 30)", pad + S(148), y, S(260), S(32), WowButtonStyle.DarkIron);
            btnQuiet.Click += delegate
            {
                chkCvarUseMaxFps.Checked = true; nudCvarMaxFps.Value = 144;
                chkCvarUseMaxFpsBk.Checked = true; nudCvarMaxFpsBk.Value = 30;
                nudCvarSqw.Value = 150;
                chkCvarPreload.Checked = true;
                lblCvarStatus.ForeColor = ColGold;
                lblCvarStatus.Text = "Выбран пресет «Тихий ПК» — нажмите «Применить к Config.wtf».";
            };
            pnlTweaksCvarSub.Controls.Add(btnQuiet);

            WowButton btnRaid = CreateButton("Макс. рейд (240 FPS / 100 мс)", pad + S(418), y, S(270), S(32), WowButtonStyle.DarkIron);
            btnRaid.Click += delegate
            {
                chkCvarUseMaxFps.Checked = true; nudCvarMaxFps.Value = 240;
                chkCvarUseMaxFpsBk.Checked = true; nudCvarMaxFpsBk.Value = 45;
                nudCvarSqw.Value = 100;
                chkCvarRawMouse.Checked = true;
                cmbCvarWeather.SelectedIndex = 0;
                chkCvarNoGlow.Checked = true;
                chkCvarNoDeath.Checked = true;
                nudCvarCamera.Value = 2.6m;
                chkCvarAutoLoot.Checked = true;
                lblCvarStatus.ForeColor = ColGold;
                lblCvarStatus.Text = "Выбран пресет «Макс. рейд» — нажмите «Применить к Config.wtf».";
            };
            pnlTweaksCvarSub.Controls.Add(btnRaid);

            WowButton btnComfort = CreateButton("Комфорт (без мыла + камера)", pad + S(698), y, innerW - S(698), S(32), WowButtonStyle.DarkIron);
            btnComfort.Click += delegate
            {
                nudCvarCamera.Value = 2.6m;
                chkCvarNoGlow.Checked = true;
                chkCvarNoDeath.Checked = true;
                chkCvarAutoLoot.Checked = true;
                chkCvarRawMouse.Checked = true;
                lblCvarStatus.ForeColor = ColGold;
                lblCvarStatus.Text = "Выбран пресет «Комфорт» — нажмите «Применить к Config.wtf».";
            };
            pnlTweaksCvarSub.Controls.Add(btnComfort);
            y += S(44);

            int colW = S(502);
            int cardH = S(404);

            // Left Card: FPS, CPU & Network
            WowPanel pnlLeft = CreateCard(pad, y, colW, cardH, true, WowPalette.CopperFlame);
            int ly = S(14);
            pnlLeft.Controls.Add(new Label
            {
                Text = "FPS, температура CPU и отклик",
                Font = new Font("Georgia", 11f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(colW - S(32), S(26))
            });
            ly += S(38);

            chkCvarUseMaxFps = new CheckBox
            {
                Text = "Ограничить FPS в игре (useMaxFPS):",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(S(310), S(26))
            };
            pnlLeft.Controls.Add(chkCvarUseMaxFps);

            nudCvarMaxFps = new NumericUpDown
            {
                Minimum = 30, Maximum = 360, Value = 144, Increment = 5,
                BackColor = ColInput, ForeColor = ColText, BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(colW - S(136), ly), Size = new Size(S(120), S(28))
            };
            pnlLeft.Controls.Add(nudCvarMaxFps);
            ly += S(44);

            chkCvarUseMaxFpsBk = new CheckBox
            {
                Text = "Ограничить FPS в фоне Alt-Tab (useMaxFPSBk):",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(S(340), S(26))
            };
            pnlLeft.Controls.Add(chkCvarUseMaxFpsBk);

            nudCvarMaxFpsBk = new NumericUpDown
            {
                Minimum = 15, Maximum = 144, Value = 30, Increment = 5,
                BackColor = ColInput, ForeColor = ColText, BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(colW - S(136), ly), Size = new Size(S(120), S(28))
            };
            pnlLeft.Controls.Add(nudCvarMaxFpsBk);
            ly += S(48);

            pnlLeft.Controls.Add(new Label
            {
                Text = "Окно очереди заклинаний (SpellQueueWindow, мс):",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(colW - S(32), S(22))
            });
            ly += S(26);

            nudCvarSqw = new NumericUpDown
            {
                Minimum = 50, Maximum = 400, Value = 150, Increment = 10,
                BackColor = ColInput, ForeColor = ColText, BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(16), ly), Size = new Size(S(116), S(28))
            };
            pnlLeft.Controls.Add(nudCvarSqw);

            WowButton bSq100 = CreateButton("100 мс (резче)", S(142), ly - S(1), S(116), S(30), WowButtonStyle.DarkIron);
            bSq100.Click += delegate { nudCvarSqw.Value = 100; };
            pnlLeft.Controls.Add(bSq100);

            WowButton bSq150 = CreateButton("150 мс", S(266), ly - S(1), S(86), S(30), WowButtonStyle.DarkIron);
            bSq150.Click += delegate { nudCvarSqw.Value = 150; };
            pnlLeft.Controls.Add(bSq150);

            WowButton bSq400 = CreateButton("400 (дефолт)", S(360), ly - S(1), S(124), S(30), WowButtonStyle.DarkIron);
            bSq400.Click += delegate { nudCvarSqw.Value = 400; };
            pnlLeft.Controls.Add(bSq400);
            ly += S(48);

            chkCvarRawMouse = new CheckBox
            {
                Text = "Прямой ввод мыши без скачков (rawMouseEnable=1)",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(colW - S(32), S(26))
            };
            pnlLeft.Controls.Add(chkCvarRawMouse);
            ly += S(34);

            chkCvarPreload = new CheckBox
            {
                Text = "Не фризить подгрузкой моделей (worldPreloadNonCritical=0)",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(colW - S(32), S(26))
            };
            pnlLeft.Controls.Add(chkCvarPreload);
            ly += S(42);

            pnlLeft.Controls.Add(new Label
            {
                Text = "Совет: ограничение FPS до частоты монитора (144/240) и 30 FPS в фоне резко снижает нагрев и нагрузку на процессор.",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(colW - S(32), S(56))
            });

            pnlTweaksCvarSub.Controls.Add(pnlLeft);

            // Right Card: Camera & Visual Comfort
            WowPanel pnlRight = CreateCard(pad + colW + S(20), y, colW, cardH, true, WowPalette.GoldBright);
            int ry = S(14);
            pnlRight.Controls.Add(new Label
            {
                Text = "Камера, графика и комфорт",
                Font = new Font("Georgia", 11f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(colW - S(32), S(26))
            });
            ry += S(40);

            pnlRight.Controls.Add(new Label
            {
                Text = "Макс. отдаление камеры (1.0 – 2.6):",
                ForeColor = ColText,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(S(16), ry),
                Size = new Size(S(310), S(28))
            });
            nudCvarCamera = new NumericUpDown
            {
                DecimalPlaces = 1, Minimum = 1.0m, Maximum = 2.6m, Value = 2.6m, Increment = 0.2m,
                BackColor = ColInput, ForeColor = ColText, BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(colW - S(136), ry), Size = new Size(S(120), S(28))
            };
            pnlRight.Controls.Add(nudCvarCamera);
            ry += S(46);

            pnlRight.Controls.Add(new Label
            {
                Text = "Плотность дождя и снега (weatherDensity):",
                ForeColor = ColText,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(S(16), ry),
                Size = new Size(S(290), S(28))
            });
            cmbCvarWeather = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput, ForeColor = ColText, FlatStyle = FlatStyle.Flat,
                Location = new Point(colW - S(186), ry), Size = new Size(S(170), S(28))
            };
            cmbCvarWeather.Items.AddRange(new object[] { "0 — выкл", "1 — минимум", "2 — средне", "3 — максимум" });
            cmbCvarWeather.SelectedIndex = 1;
            pnlRight.Controls.Add(cmbCvarWeather);
            ry += S(50);

            chkCvarNoGlow = new CheckBox
            {
                Text = "Убрать мыльное полноэкранное свечение (ffxGlow=0)",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(colW - S(32), S(26))
            };
            pnlRight.Controls.Add(chkCvarNoGlow);
            ry += S(34);

            chkCvarNoDeath = new CheckBox
            {
                Text = "Убрать мыльный эффект призрака при смерти (ffxDeath=0)",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(colW - S(32), S(26))
            };
            pnlRight.Controls.Add(chkCvarNoDeath);
            ry += S(34);

            chkCvarAutoLoot = new CheckBox
            {
                Text = "Включить автолут по умолчанию (autoLootDefault=1)",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(colW - S(32), S(26))
            };
            pnlRight.Controls.Add(chkCvarAutoLoot);
            ry += S(44);

            pnlRight.Controls.Add(new Label
            {
                Text = "Перед любым сохранением старый Config.wtf копируется в папку WTF\\_ConfigBackups\\.\nЕсли игра сейчас запущена — закройте её перед записью (иначе клиент перезапишет настройки при выходе).",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(colW - S(32), S(68))
            });

            pnlTweaksCvarSub.Controls.Add(pnlRight);

            int botY = y + cardH + S(14);
            WowButton btnCvarApply = CreateButton("Применить к Config.wtf", pad, botY, S(260), S(38), WowButtonStyle.Emerald);
            btnCvarApply.Font = new Font("Segoe UI", 9.6f, FontStyle.Bold);
            btnCvarApply.Click += BtnCvarApply_Click;
            pnlTweaksCvarSub.Controls.Add(btnCvarApply);

            btnCvarRollback = CreateButton("Откатить Config.wtf", pad + S(272), botY, S(210), S(38), WowButtonStyle.DarkIron);
            btnCvarRollback.Click += BtnCvarRollback_Click;
            pnlTweaksCvarSub.Controls.Add(btnCvarRollback);

            lblCvarStatus = new Label
            {
                Text = "Настройки загружаются из Config.wtf...",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColMuted,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(pad + S(494), botY + S(4)),
                Size = new Size(innerW - S(494), S(30))
            };
            pnlTweaksCvarSub.Controls.Add(lblCvarStatus);
        }

        private void BuildTweaksMaintSubView()
        {
            int colW = S(502);
            int cardH = S(466);
            int y = S(4);

            // Left Card: Junk + Orphan SavedVariables
            WowPanel pnlLeft = CreateCard(pad, y, colW, cardH, true, WowPalette.HordeCrimson);
            int ly = S(14);
            pnlLeft.Controls.Add(new Label
            {
                Text = "Очистка мусора и сиротских SavedVariables",
                Font = new Font("Georgia", 10.6f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(colW - S(32), S(26))
            });
            ly += S(32);

            chkCleanCache = new CheckBox
            {
                Text = "Cache — кэш предметов/моделей (0 МБ)",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(colW - S(32), S(24))
            };
            pnlLeft.Controls.Add(chkCleanCache);
            ly += S(26);

            chkCleanErrors = new CheckBox
            {
                Text = "Errors — дампы крашей игры (0 МБ)",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(colW - S(32), S(24))
            };
            pnlLeft.Controls.Add(chkCleanErrors);
            ly += S(26);

            chkCleanLogs = new CheckBox
            {
                Text = "Logs — старые логи боя и чата (0 МБ)",
                Checked = false,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(colW - S(32), S(24))
            };
            pnlLeft.Controls.Add(chkCleanLogs);
            ly += S(32);

            pnlLeft.Controls.Add(new Label
            {
                Text = "Сиротские SavedVariables (от уже удалённых аддонов):",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(colW - S(32), S(20))
            });
            ly += S(22);

            clbOrphanSv = new CheckedListBox
            {
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                CheckOnClick = true,
                Location = new Point(S(16), ly),
                Size = new Size(colW - S(32), S(234))
            };
            pnlLeft.Controls.Add(clbOrphanSv);
            Win32.EnableDarkScrollBar(clbOrphanSv.Handle);

            btnCleanExecute = CreateButton("Очистить выбранное", S(16), cardH - S(50), S(254), S(36), WowButtonStyle.HordeCrimson);
            btnCleanExecute.Font = new Font("Segoe UI", 9.4f, FontStyle.Bold);
            btnCleanExecute.Click += BtnCleanExecute_Click;
            pnlLeft.Controls.Add(btnCleanExecute);

            WowButton btnOrphanToggle = CreateButton("Снять/выбрать сиротские", S(282), cardH - S(50), colW - S(298), S(36), WowButtonStyle.DarkIron);
            btnOrphanToggle.Click += delegate
            {
                bool anyUnchecked = false;
                for (int i = 0; i < clbOrphanSv.Items.Count; i++)
                {
                    if (!clbOrphanSv.GetItemChecked(i)) { anyUnchecked = true; break; }
                }
                for (int i = 0; i < clbOrphanSv.Items.Count; i++)
                {
                    clbOrphanSv.SetItemChecked(i, anyUnchecked);
                }
            };
            pnlLeft.Controls.Add(btnOrphanToggle);
            pnlTweaksMaintSub.Controls.Add(pnlLeft);

            // Right Card: WTF ZIP Snapshot & Restore
            WowPanel pnlRight = CreateCard(pad + colW + S(20), y, colW, cardH, true, WowPalette.SapphireTeal);
            int ry = S(14);
            pnlRight.Controls.Add(new Label
            {
                Text = "Резервная копия всей папки WTF (ZIP)",
                Font = new Font("Georgia", 10.6f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(colW - S(32), S(26))
            });
            ry += S(32);

            pnlRight.Controls.Add(new Label
            {
                Text = "Архивирует настройки всех аддонов, позиции окон, макросы и Config.wtf в папку _WTFBackups\\.",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(colW - S(32), S(38))
            });
            ry += S(44);

            btnWtfCreateZip = CreateButton("Создать ZIP-бэкап WTF сейчас", S(16), ry, colW - S(32), S(38), WowButtonStyle.Teal);
            btnWtfCreateZip.Font = new Font("Segoe UI", 9.6f, FontStyle.Bold);
            btnWtfCreateZip.Click += BtnWtfCreateZip_Click;
            pnlRight.Controls.Add(btnWtfCreateZip);
            ry += S(48);

            pnlRight.Controls.Add(new Label
            {
                Text = "Доступные архивы бэкапов:",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(colW - S(32), S(20))
            });
            ry += S(22);

            lstWtfBackups = new ListBox
            {
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                ItemHeight = S(24),
                Location = new Point(S(16), ry),
                Size = new Size(colW - S(32), S(210)),
                IntegralHeight = false
            };
            pnlRight.Controls.Add(lstWtfBackups);
            Win32.EnableDarkScrollBar(lstWtfBackups.Handle);

            btnWtfRestoreZip = CreateButton("Восстановить из ZIP", S(16), cardH - S(50), S(254), S(36), WowButtonStyle.AmberGold);
            btnWtfRestoreZip.Font = new Font("Segoe UI", 9.4f, FontStyle.Bold);
            btnWtfRestoreZip.Click += BtnWtfRestoreZip_Click;
            pnlRight.Controls.Add(btnWtfRestoreZip);

            WowButton btnOpenBak = CreateButton("Папка бэкапов", S(282), cardH - S(50), colW - S(298), S(36), WowButtonStyle.DarkIron);
            btnOpenBak.Click += delegate
            {
                string wowDir = IconsCore.NormalizeWowDir(txtTweakWowDir.Text);
                if (string.IsNullOrEmpty(wowDir)) return;
                string bdir = MaintenanceManager.GetWtfBackupsDir(wowDir);
                if (!Directory.Exists(bdir)) Directory.CreateDirectory(bdir);
                try { Process.Start(new ProcessStartInfo(bdir) { UseShellExecute = true }); } catch { }
            };
            pnlRight.Controls.Add(btnOpenBak);
            pnlTweaksMaintSub.Controls.Add(pnlRight);

            lblMaintStatus = new Label
            {
                Text = "Очистка сиротских SavedVariables переносит их в резервную папку WTF\\_OrphanSVBackup_*.",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(pad, y + cardH + S(12)),
                Size = new Size(innerW, S(24))
            };
            pnlTweaksMaintSub.Controls.Add(lblMaintStatus);
        }

        private async void EnsureTweaksInitializedAsync()
        {
            if (tweaksInitialized) return;
            tweaksInitialized = true;

            lblCvarStatus.ForeColor = ColWarn;
            lblCvarStatus.Text = "Поиск папки _forever_ и чтение Config.wtf...";
            string wowDir = await ResolveWowDirAsync();
            if (this.IsDisposed) return;

            if (!string.IsNullOrEmpty(wowDir)) txtTweakWowDir.Text = wowDir;
            RefreshAllTweaksDataAsync();
        }

        private async void RefreshAllTweaksDataAsync()
        {
            string wowDir = IconsCore.NormalizeWowDir(txtTweakWowDir.Text);
            if (!string.IsNullOrEmpty(wowDir)) cachedWowDir = wowDir;

            if (string.IsNullOrEmpty(wowDir) || !Directory.Exists(wowDir))
            {
                lblCvarStatus.ForeColor = ColErr;
                lblCvarStatus.Text = "Папка клиента WoW (_forever_) не найдена.";
                return;
            }

            Dictionary<string, string> cvars = null;
            List<string> cfgBaks = null;
            JunkStats stats = null;
            List<OrphanSvItem> orphans = null;
            List<WtfBackupInfo> zips = null;

            await Task.Run(delegate
            {
                cvars = ConfigWtfManager.ReadCVars(wowDir);
                cfgBaks = ConfigWtfManager.ListConfigBackups(wowDir);
                stats = MaintenanceManager.ScanJunk(wowDir);
                orphans = MaintenanceManager.FindOrphanSavedVariables(wowDir);
                zips = MaintenanceManager.ListWtfSnapshots(wowDir);
            });
            if (this.IsDisposed) return;

            ApplyCVarsToUi(cvars);
            btnCvarRollback.Enabled = (cfgBaks != null && cfgBaks.Count > 0);
            lblCvarStatus.ForeColor = ColGood;
            lblCvarStatus.Text = string.Format("Config.wtf прочитан (параметров: {0}, бэкапов: {1}).",
                cvars != null ? cvars.Count : 0, cfgBaks != null ? cfgBaks.Count : 0);

            if (stats != null)
            {
                chkCleanCache.Text = string.Format("Cache — кэш предметов/моделей ({0:F1} МБ, {1} файл.)", stats.CacheBytes / (1024.0 * 1024.0), stats.CacheFiles);
                chkCleanErrors.Text = string.Format("Errors — дампы крашей игры ({0:F1} МБ, {1} файл.)", stats.ErrorsBytes / (1024.0 * 1024.0), stats.ErrorsFiles);
                chkCleanLogs.Text = string.Format("Logs — старые логи боя и чата ({0:F1} МБ, {1} файл.)", stats.LogsBytes / (1024.0 * 1024.0), stats.LogsFiles);
            }

            orphanItems = orphans ?? new List<OrphanSvItem>();
            clbOrphanSv.BeginUpdate();
            clbOrphanSv.Items.Clear();
            for (int i = 0; i < orphanItems.Count; i++) clbOrphanSv.Items.Add(orphanItems[i], true);
            clbOrphanSv.EndUpdate();

            wtfBackups = zips ?? new List<WtfBackupInfo>();
            lstWtfBackups.BeginUpdate();
            lstWtfBackups.Items.Clear();
            for (int i = 0; i < wtfBackups.Count; i++) lstWtfBackups.Items.Add(wtfBackups[i]);
            lstWtfBackups.EndUpdate();
            if (wtfBackups.Count > 0) lstWtfBackups.SelectedIndex = 0;
            btnWtfRestoreZip.Enabled = wtfBackups.Count > 0;
        }

        private void ApplyCVarsToUi(Dictionary<string, string> cvars)
        {
            if (cvars == null) return;
            string v;

            if (cvars.TryGetValue("useMaxFPS", out v)) chkCvarUseMaxFps.Checked = (v == "1");
            if (cvars.TryGetValue("maxFPS", out v)) SetNudSafe(nudCvarMaxFps, v);
            if (cvars.TryGetValue("useMaxFPSBk", out v)) chkCvarUseMaxFpsBk.Checked = (v == "1");
            if (cvars.TryGetValue("maxFPSBk", out v)) SetNudSafe(nudCvarMaxFpsBk, v);
            if (cvars.TryGetValue("SpellQueueWindow", out v)) SetNudSafe(nudCvarSqw, v);
            if (cvars.TryGetValue("rawMouseEnable", out v)) chkCvarRawMouse.Checked = (v == "1");
            if (cvars.TryGetValue("worldPreloadNonCritical", out v)) chkCvarPreload.Checked = (v == "0");
            if (cvars.TryGetValue("cameraDistanceMaxZoomFactor", out v)) SetNudDecimalSafe(nudCvarCamera, v);
            if (cvars.TryGetValue("weatherDensity", out v))
            {
                int w;
                if (int.TryParse(v, out w) && w >= 0 && w <= 3) cmbCvarWeather.SelectedIndex = w;
            }
            if (cvars.TryGetValue("ffxGlow", out v)) chkCvarNoGlow.Checked = (v == "0");
            if (cvars.TryGetValue("ffxDeath", out v)) chkCvarNoDeath.Checked = (v == "0");
            if (cvars.TryGetValue("autoLootDefault", out v)) chkCvarAutoLoot.Checked = (v == "1");
        }

        private static void SetNudSafe(NumericUpDown nud, string raw)
        {
            decimal parsed;
            if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out parsed))
            {
                nud.Value = Math.Max(nud.Minimum, Math.Min(nud.Maximum, parsed));
            }
        }

        private static void SetNudDecimalSafe(NumericUpDown nud, string raw)
        {
            decimal parsed;
            if (decimal.TryParse(raw.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out parsed))
            {
                nud.Value = Math.Max(nud.Minimum, Math.Min(nud.Maximum, parsed));
            }
        }

        private async void BtnCvarApply_Click(object sender, EventArgs e)
        {
            string wowDir = IconsCore.NormalizeWowDir(txtTweakWowDir.Text);
            if (string.IsNullOrEmpty(wowDir) || !Directory.Exists(wowDir)) return;

            if (BackupManager.IsWowRunning())
            {
                DialogResult warn = MessageBox.Show(this,
                    "World of Warcraft сейчас запущен — клиент может перезаписать Config.wtf при выходе.\nПродолжить сохранение?",
                    "Игра запущена", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (warn != DialogResult.Yes) return;
            }

            var updates = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            updates["useMaxFPS"] = chkCvarUseMaxFps.Checked ? "1" : "0";
            updates["maxFPS"] = ((int)nudCvarMaxFps.Value).ToString(CultureInfo.InvariantCulture);
            updates["useMaxFPSBk"] = chkCvarUseMaxFpsBk.Checked ? "1" : "0";
            updates["maxFPSBk"] = ((int)nudCvarMaxFpsBk.Value).ToString(CultureInfo.InvariantCulture);
            updates["SpellQueueWindow"] = ((int)nudCvarSqw.Value).ToString(CultureInfo.InvariantCulture);
            updates["rawMouseEnable"] = chkCvarRawMouse.Checked ? "1" : "0";
            updates["worldPreloadNonCritical"] = chkCvarPreload.Checked ? "0" : "1";
            updates["cameraDistanceMaxZoomFactor"] = nudCvarCamera.Value.ToString("0.0", CultureInfo.InvariantCulture);
            updates["weatherDensity"] = Math.Max(0, cmbCvarWeather.SelectedIndex).ToString(CultureInfo.InvariantCulture);
            updates["ffxGlow"] = chkCvarNoGlow.Checked ? "0" : "1";
            updates["ffxDeath"] = chkCvarNoDeath.Checked ? "0" : "1";
            updates["autoLootDefault"] = chkCvarAutoLoot.Checked ? "1" : "0";

            try
            {
                string bakPath = string.Empty;
                await Task.Run(() => ConfigWtfManager.ApplyCVars(wowDir, updates, out bakPath));
                lblCvarStatus.ForeColor = ColGood;
                lblCvarStatus.Text = "Настройки сохранены в Config.wtf (бэкап создан)!";
                btnCvarRollback.Enabled = true;
                MessageBox.Show(this,
                    string.Format("Настройки FPS, камеры и CVar записаны в Config.wtf!{0}",
                        !string.IsNullOrEmpty(bakPath) ? ("\n\nРезервная копия:\n" + bakPath) : ""),
                    "Сохранено", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка записи Config.wtf:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnCvarRollback_Click(object sender, EventArgs e)
        {
            string wowDir = IconsCore.NormalizeWowDir(txtTweakWowDir.Text);
            if (string.IsNullOrEmpty(wowDir)) return;

            List<string> baks = ConfigWtfManager.ListConfigBackups(wowDir);
            if (baks.Count == 0)
            {
                MessageBox.Show(this, "Бэкапов Config.wtf пока нет.", "Нет бэкапов", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult confirm = MessageBox.Show(this,
                "Откатить Config.wtf к последней сохранённой копии:\n" + Path.GetFileName(baks[0]) + "?",
                "Откат Config.wtf", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            try
            {
                ConfigWtfManager.RestoreConfigBackup(wowDir, baks[0]);
                Dictionary<string, string> cv = await Task.Run(() => ConfigWtfManager.ReadCVars(wowDir));
                ApplyCVarsToUi(cv);
                lblCvarStatus.ForeColor = ColGood;
                lblCvarStatus.Text = "Config.wtf восстановлен из " + Path.GetFileName(baks[0]);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка отката Config.wtf:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnCleanExecute_Click(object sender, EventArgs e)
        {
            string wowDir = IconsCore.NormalizeWowDir(txtTweakWowDir.Text);
            if (string.IsNullOrEmpty(wowDir) || !Directory.Exists(wowDir)) return;

            var selectedOrphans = new List<OrphanSvItem>();
            for (int i = 0; i < orphanItems.Count; i++)
            {
                if (i < clbOrphanSv.Items.Count && clbOrphanSv.GetItemChecked(i))
                {
                    selectedOrphans.Add(orphanItems[i]);
                }
            }

            if (!chkCleanCache.Checked && !chkCleanErrors.Checked && !chkCleanLogs.Checked && selectedOrphans.Count == 0)
            {
                MessageBox.Show(this, "Не выбрано ни одной категории для очистки.", "Ничего не выбрано", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult confirm = MessageBox.Show(this,
                string.Format("Выполнить очистку выбранных папок (Cache={0}, Errors={1}, Logs={2}) и перенести сиротских SavedVariables: {3} шт. в бэкап?",
                    chkCleanCache.Checked ? "да" : "нет", chkCleanErrors.Checked ? "да" : "нет",
                    chkCleanLogs.Checked ? "да" : "нет", selectedOrphans.Count),
                "Подтверждение очистки", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            btnCleanExecute.Enabled = false;
            try
            {
                long freed = 0;
                int junkFiles = 0;
                int movedOrph = 0;
                string orphBak = string.Empty;

                await Task.Run(delegate
                {
                    junkFiles = MaintenanceManager.CleanJunk(wowDir, chkCleanCache.Checked, chkCleanErrors.Checked, chkCleanLogs.Checked, out freed);
                    if (selectedOrphans.Count > 0)
                    {
                        movedOrph = MaintenanceManager.BackupAndRemoveOrphans(wowDir, selectedOrphans, out orphBak);
                    }
                });

                lblMaintStatus.ForeColor = ColGood;
                lblMaintStatus.Text = string.Format("Очищено файлов: {0} ({1:F1} МБ), перенесено SavedVariables в бэкап: {2}.",
                    junkFiles, freed / (1024.0 * 1024.0), movedOrph);

                MessageBox.Show(this,
                    string.Format("Очистка завершена!\nУдалено файлов мусора: {0} ({1:F1} МБ)\nПеренесено сиротских SavedVariables: {2}{3}",
                        junkFiles, freed / (1024.0 * 1024.0), movedOrph,
                        !string.IsNullOrEmpty(orphBak) ? ("\nБэкап:\n" + orphBak) : ""),
                    "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);

                RefreshAllTweaksDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка очистки:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!this.IsDisposed) btnCleanExecute.Enabled = true;
            }
        }

        private async void BtnWtfCreateZip_Click(object sender, EventArgs e)
        {
            string wowDir = IconsCore.NormalizeWowDir(txtTweakWowDir.Text);
            if (string.IsNullOrEmpty(wowDir) || !Directory.Exists(wowDir)) return;

            btnWtfCreateZip.Enabled = false;
            btnWtfRestoreZip.Enabled = false;
            lblMaintStatus.ForeColor = ColWarn;
            lblMaintStatus.Text = "Создание ZIP-архива WTF...";

            try
            {
                string zipPath = await Task.Run(() => MaintenanceManager.CreateWtfSnapshot(wowDir, delegate(int pct, string msg)
                {
                    if (!this.IsDisposed && this.IsHandleCreated)
                    {
                        this.BeginInvoke((Action)delegate { if (!this.IsDisposed) lblMaintStatus.Text = msg; });
                    }
                }));

                lblMaintStatus.ForeColor = ColGood;
                lblMaintStatus.Text = "ZIP-бэкап создан: " + Path.GetFileName(zipPath);
                RefreshAllTweaksDataAsync();
                MessageBox.Show(this, "Полная резервная копия папки WTF сохранена:\n" + zipPath, "Бэкап создан", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                lblMaintStatus.ForeColor = ColErr;
                lblMaintStatus.Text = "Ошибка создания ZIP: " + ex.Message;
                MessageBox.Show(this, "Не удалось создать ZIP-бэкап:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!this.IsDisposed) btnWtfCreateZip.Enabled = true;
            }
        }

        private async void BtnWtfRestoreZip_Click(object sender, EventArgs e)
        {
            string wowDir = IconsCore.NormalizeWowDir(txtTweakWowDir.Text);
            int idx = lstWtfBackups.SelectedIndex;
            if (string.IsNullOrEmpty(wowDir) || idx < 0 || idx >= wtfBackups.Count) return;

            WtfBackupInfo zip = wtfBackups[idx];
            DialogResult confirm = MessageBox.Show(this,
                string.Format("Восстановить всю папку WTF (аддоны, макросы, Config.wtf) из архива:\n{0}?\n\nУбедитесь, что игра сейчас закрыта.", zip.FileName),
                "Восстановление WTF", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            btnWtfRestoreZip.Enabled = false;
            btnWtfCreateZip.Enabled = false;
            try
            {
                int restored = await Task.Run(() => MaintenanceManager.RestoreWtfSnapshot(wowDir, zip.FullPath));
                lblMaintStatus.ForeColor = ColGood;
                lblMaintStatus.Text = string.Format("Восстановлено файлов в WTF: {0}.", restored);
                RefreshAllTweaksDataAsync();
                MessageBox.Show(this, string.Format("Папка WTF восстановлена (файлов: {0}).", restored), "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка восстановления ZIP:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!this.IsDisposed) btnWtfCreateZip.Enabled = true;
            }
        }

        // ==================== VIEW 5: HD ICONS ====================
        private void BuildIconsView()
        {
            int cardW = S(780);
            int leftX = (totalW - cardW) / 2;
            int y = S(22);

            pnlViewIcons.Controls.Add(new Label
            {
                Text = "Forever Icons — иконки HD 256×256",
                Font = new Font("Georgia", 13f, FontStyle.Bold),
                ForeColor = ColGold,
                Location = new Point(leftX, y),
                Size = new Size(cardW - S(190), S(28))
            });

            lblIconRelease = new Label
            {
                Text = string.Format("Пакет: {0}", currentIconRelease.TagName),
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = ColMuted,
                TextAlign = ContentAlignment.MiddleRight,
                Location = new Point(leftX + cardW - S(185), y + S(3)),
                Size = new Size(S(185), S(24))
            };
            pnlViewIcons.Controls.Add(lblIconRelease);
            y += S(32);

            pnlViewIcons.Controls.Add(new Label
            {
                Text = "Официальный релиз hastecraft/forever-icons (GitHub). Аддоны (AddOns) и настройки (WTF) при распаковке не затрагиваются.",
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(leftX, y),
                Size = new Size(cardW, S(24))
            });
            y += S(34);

            WowPanel pnlPath = CreateCard(leftX, y, cardW, S(122), true, WowPalette.SapphireTeal);
            pnlPath.Controls.Add(new Label
            {
                Text = "Папка клиента World of Warcraft (_forever_):",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(10)),
                Size = new Size(cardW - S(28), S(24))
            });

            txtIconPath = new TextBox
            {
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(14), S(40)),
                Size = new Size(cardW - S(244), S(28))
            };
            txtIconPath.TextChanged += delegate { if (iconsInitialized) ValidateIconWowDirAsync(txtIconPath.Text); };
            pnlPath.Controls.Add(txtIconPath);

            btnIconBrowse = CreateButton("Обзор...", cardW - S(222), S(39), S(100), S(30), WowButtonStyle.DarkIron);
            btnIconBrowse.Click += BtnIconBrowse_Click;
            pnlPath.Controls.Add(btnIconBrowse);

            btnIconOpen = CreateButton("Открыть", cardW - S(114), S(39), S(100), S(30), WowButtonStyle.DarkIron);
            btnIconOpen.Enabled = false;
            btnIconOpen.Click += BtnIconOpen_Click;
            pnlPath.Controls.Add(btnIconOpen);

            lblIconPathInfo = new Label
            {
                Text = "Поиск папки _forever_ рядом с Wow.exe...",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(78)),
                Size = new Size(cardW - S(28), S(32))
            };
            pnlPath.Controls.Add(lblIconPathInfo);
            pnlViewIcons.Controls.Add(pnlPath);
            y += S(136);

            WowPanel pnlVar = CreateCard(leftX, y, cardW, S(158), true, WowPalette.GoldBright);
            pnlVar.Controls.Add(new Label
            {
                Text = "Вариант оформления иконок:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(10)),
                Size = new Size(cardW - S(28), S(24))
            });

            rbBlackFrame = new RadioButton
            {
                Text = "Чёрная рамка (Black-frame) — ~902 МБ скачать / ~1.3 ГБ на диске",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), S(40)),
                Size = new Size(cardW - S(32), S(26))
            };
            pnlVar.Controls.Add(rbBlackFrame);

            pnlVar.Controls.Add(new Label
            {
                Text = "Рекомендуется для стандартных панелей команд и стандартного интерфейса.",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(38), S(68)),
                Size = new Size(cardW - S(52), S(22))
            });

            rbOriginal = new RadioButton
            {
                Text = "Оригинальная рамка Blizzard — ~1.05 ГБ скачать / ~2.0 ГБ на диске",
                Checked = false,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), S(98)),
                Size = new Size(cardW - S(32), S(26))
            };
            pnlVar.Controls.Add(rbOriginal);

            pnlVar.Controls.Add(new Label
            {
                Text = "Выбирайте этот вариант, если используете ElvUI или Masque (свои рамки).",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(38), S(126)),
                Size = new Size(cardW - S(52), S(22))
            });
            pnlViewIcons.Controls.Add(pnlVar);
            y += S(172);

            chkHighTex = new CheckBox
            {
                Text = "Включить высокое качество текстур в Config.wtf (чтобы иконки не мылились)",
                Checked = true,
                ForeColor = ColText,
                BackColor = ColBg,
                Location = new Point(leftX + S(2), y),
                Size = new Size(cardW - S(4), S(28))
            };
            pnlViewIcons.Controls.Add(chkHighTex);
            y += S(38);

            iconProgressBar = new WowProgressBar
            {
                Minimum = 0, Maximum = 1000, Value = 0,
                Location = new Point(leftX, y), Size = new Size(cardW, S(24))
            };
            pnlViewIcons.Controls.Add(iconProgressBar);
            y += S(32);

            lblIconStatus = new Label
            {
                Text = "Готово к установке. Нажмите «Установить / Обновить», чтобы скачать пакет иконок.",
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(leftX, y),
                Size = new Size(cardW, S(36))
            };
            pnlViewIcons.Controls.Add(lblIconStatus);
            y += S(44);

            btnIconInstall = CreateButton("Установить / Обновить", leftX, y, S(245), S(40), WowButtonStyle.Teal);
            btnIconInstall.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            btnIconInstall.Click += BtnIconInstall_Click;
            pnlViewIcons.Controls.Add(btnIconInstall);

            btnIconCancel = CreateButton("Отмена", leftX + S(258), y, S(130), S(40), WowButtonStyle.DarkIron);
            btnIconCancel.Enabled = false;
            btnIconCancel.Click += BtnIconCancel_Click;
            pnlViewIcons.Controls.Add(btnIconCancel);

            btnIconUninstall = CreateButton("Удалить иконки", leftX + cardW - S(190), y, S(190), S(40), WowButtonStyle.Danger);
            btnIconUninstall.Click += BtnIconUninstall_Click;
            pnlViewIcons.Controls.Add(btnIconUninstall);
        }

        private async void EnsureIconsInitializedAsync()
        {
            if (iconsInitialized) return;
            iconsInitialized = true;

            lblIconPathInfo.ForeColor = ColWarn;
            lblIconPathInfo.Text = "Поиск папки _forever_ на дисках...";

            string detected = await ResolveWowDirAsync();
            if (this.IsDisposed) return;

            if (!string.IsNullOrEmpty(detected)) txtIconPath.Text = detected;
            ValidateIconWowDirAsync(txtIconPath.Text);

            try
            {
                ReleaseInfo rel = await IconsCore.ResolveReleaseAssetsAsync();
                if (this.IsDisposed) return;
                currentIconRelease = rel;
                lblIconRelease.Text = rel.FromApi ? string.Format("GitHub: {0}", rel.TagName) : string.Format("Пакет: {0}", rel.TagName);
                double blackMb = rel.BlackFrameSize / (1024.0 * 1024.0);
                double origGb = rel.OriginalSize / (1024.0 * 1024.0 * 1024.0);
                rbBlackFrame.Text = string.Format("Чёрная рамка (Black-frame) — ~{0:F0} МБ скачать / ~1.3 ГБ на диске", blackMb);
                rbOriginal.Text = string.Format("Оригинальная рамка Blizzard — ~{0:F2} ГБ скачать / ~2.0 ГБ на диске", origGb);
            }
            catch { }
        }

        private async void ValidateIconWowDirAsync(string raw)
        {
            int seq = Interlocked.Increment(ref iconValidateSeq);
            string norm = IconsCore.NormalizeWowDir(raw);

            if (!string.IsNullOrEmpty(norm) && IconsCore.IsValidWowForeverDir(norm))
            {
                currentWowDir = norm;
                cachedWowDir = norm;
                btnIconOpen.Enabled = true;
                lblIconPathInfo.ForeColor = ColWarn;
                lblIconPathInfo.Text = "Клиент найден. Подсчёт установленных иконок...";

                int icons = await Task.Run(() => IconsCore.CountInstalledIcons(norm));
                if (this.IsDisposed || seq != iconValidateSeq) return;

                lblIconPathInfo.ForeColor = ColGood;
                lblIconPathInfo.Text = icons > 0
                    ? string.Format("Клиент найден. Уже установлено иконок в Interface\\Icons: {0}", icons)
                    : "Клиент найден. HD-иконки ещё не установлены (готово к установке).";
            }
            else if (!string.IsNullOrEmpty(norm) && Directory.Exists(norm))
            {
                currentWowDir = norm;
                lblIconPathInfo.ForeColor = ColWarn;
                lblIconPathInfo.Text = "Папка существует, но внутри не найден Wow.exe или Interface — убедитесь, что это папка _forever_.";
                btnIconOpen.Enabled = true;
            }
            else
            {
                currentWowDir = null;
                lblIconPathInfo.ForeColor = ColErr;
                lblIconPathInfo.Text = "Папка клиента не найдена. Нажмите «Обзор...» и выберите папку World of Warcraft\\_forever_.";
                btnIconOpen.Enabled = false;
            }
        }

        private void BtnIconBrowse_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Выберите папку с игрой (World of Warcraft\\_forever_)";
                dlg.ShowNewFolderButton = false;
                if (!string.IsNullOrEmpty(currentWowDir) && Directory.Exists(currentWowDir)) dlg.SelectedPath = currentWowDir;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    string norm = IconsCore.NormalizeWowDir(dlg.SelectedPath);
                    txtIconPath.Text = !string.IsNullOrEmpty(norm) ? norm : dlg.SelectedPath;
                    ValidateIconWowDirAsync(txtIconPath.Text);
                }
            }
        }

        private void BtnIconOpen_Click(object sender, EventArgs e)
        {
            string dir = IconsCore.NormalizeWowDir(txtIconPath.Text);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) Process.Start(new ProcessStartInfo(dir) { UseShellExecute = true });
        }

        private void SetIconBusyState(bool busy)
        {
            isIconBusy = busy;
            btnIconInstall.Enabled = !busy;
            btnIconUninstall.Enabled = !busy;
            btnIconBrowse.Enabled = !busy;
            txtIconPath.Enabled = !busy;
            rbBlackFrame.Enabled = !busy;
            rbOriginal.Enabled = !busy;
            chkHighTex.Enabled = !busy;
            btnIconCancel.Enabled = busy;
        }

        private async void BtnIconInstall_Click(object sender, EventArgs e)
        {
            string targetDir = IconsCore.NormalizeWowDir(txtIconPath.Text);
            if (string.IsNullOrEmpty(targetDir) || !Directory.Exists(targetDir))
            {
                MessageBox.Show(this, "Сначала укажите существующую папку клиента World of Warcraft\\_forever_.", "Папка не выбрана", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!IconsCore.IsValidWowForeverDir(targetDir))
            {
                DialogResult confirm = MessageBox.Show(this,
                    string.Format("В папке:\n{0}\nне найден файл Wow.exe или папки Interface/WTF.\nВсё равно установить сюда?", targetDir),
                    "Подтверждение папки", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (confirm != DialogResult.Yes) return;
            }

            if (BackupManager.IsWowRunning())
            {
                DialogResult runningRes = MessageBox.Show(this,
                    "Похоже, сейчас запущен World of Warcraft.\nРекомендуется сначала закрыть игру, чтобы клиент сразу подхватил все новые иконки.\n\nПродолжить установку при запущенной игре?",
                    "Игра запущена", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (runningRes != DialogResult.Yes) return;
            }

            try { IconsCore.CheckWritePermission(targetDir); }
            catch (UnauthorizedAccessException)
            {
                DialogResult uac = MessageBox.Show(this,
                    "Нет прав на запись в выбранную папку (например, если игра в Program Files).\nПерезапустить программу от имени администратора?",
                    "Нужны права администратора", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (uac == DialogResult.Yes)
                {
                    if (Win32.RelaunchAsAdministrator(string.Format("--view=icons --path=\"{0}\"", targetDir))) Application.Exit();
                }
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка доступа к папке:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            bool useBlack = rbBlackFrame.Checked;
            string url = useBlack ? currentIconRelease.BlackFrameUrl : currentIconRelease.OriginalUrl;
            long expectedSize = useBlack ? currentIconRelease.BlackFrameSize : currentIconRelease.OriginalSize;
            long extractNeeded = useBlack ? 1400L * 1024L * 1024L : 2200L * 1024L * 1024L;
            long totalNeeded = expectedSize + extractNeeded + 250L * 1024L * 1024L;

            try
            {
                string root = Path.GetPathRoot(Path.GetFullPath(targetDir));
                var drive = new DriveInfo(root);
                if (drive.IsReady && drive.AvailableFreeSpace < totalNeeded)
                {
                    MessageBox.Show(this,
                        string.Format("Недостаточно свободного места на диске {0}\nСвободно: {1:F2} ГБ\nТребуется: ~{2:F2} ГБ",
                            root, drive.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0), totalNeeded / (1024.0 * 1024.0 * 1024.0)),
                        "Мало места на диске", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            catch { }

            if (iconCts != null) iconCts.Dispose();
            iconCts = new CancellationTokenSource();
            string tempZipPath = Path.Combine(targetDir, "_forever_icons_tmp.zip");

            SetIconBusyState(true);
            iconProgressBar.Value = 0;
            lblIconStatus.ForeColor = ColText;
            lblIconStatus.Text = "Подключение к GitHub...";

            try
            {
                await IconsCore.DownloadFileAsync(url, expectedSize, tempZipPath, iconCts.Token,
                    delegate(int barVal, string msg)
                    {
                        if (this.IsDisposed) return;
                        this.BeginInvoke((Action)delegate
                        {
                            if (this.IsDisposed) return;
                            iconProgressBar.Value = Math.Max(0, Math.Min(1000, barVal));
                            lblIconStatus.Text = msg;
                        });
                    });

                if (!this.IsDisposed) lblIconStatus.Text = "Открытие архива и подготовка к распаковке...";

                int extracted = await IconsCore.ExtractZipSafeAsync(tempZipPath, targetDir, iconCts.Token,
                    delegate(int barVal, int count, string msg)
                    {
                        if (this.IsDisposed) return;
                        this.BeginInvoke((Action)delegate
                        {
                            if (this.IsDisposed) return;
                            iconProgressBar.Value = Math.Max(0, Math.Min(1000, barVal));
                            lblIconStatus.Text = msg;
                        });
                    });

                string texNote = string.Empty;
                if (chkHighTex.Checked) IconsCore.EnsureHighTextures(targetDir, false, out texNote);

                iconProgressBar.Value = 1000;
                ValidateIconWowDirAsync(targetDir);
                lblIconStatus.ForeColor = ColGood;
                lblIconStatus.Text = string.Format("Готово! Установлено файлов: {0}.", extracted);

                string doneMsg = string.Format("HD-иконки успешно установлены!\nРаспаковано файлов: {0}", extracted);
                if (!string.IsNullOrEmpty(texNote)) doneMsg += "\n\n" + texNote;
                doneMsg += BackupManager.IsWowRunning() ? "\n\nПерезапустите World of Warcraft, чтобы иконки обновились." : "\n\nМожно запускать игру!";

                MessageBox.Show(this, doneMsg, "Установка завершена", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (OperationCanceledException)
            {
                iconProgressBar.Value = 0;
                lblIconStatus.ForeColor = ColWarn;
                lblIconStatus.Text = "Установка отменена пользователем.";
            }
            catch (Exception ex)
            {
                iconProgressBar.Value = 0;
                lblIconStatus.ForeColor = ColErr;
                lblIconStatus.Text = "Ошибка установки: " + ex.Message;
                MessageBox.Show(this, "Не удалось скачать или установить иконки:\n\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                try { if (File.Exists(tempZipPath)) File.Delete(tempZipPath); } catch { }
                if (!this.IsDisposed) SetIconBusyState(false);
            }
        }

        private void BtnIconCancel_Click(object sender, EventArgs e)
        {
            if (iconCts != null && !iconCts.IsCancellationRequested)
            {
                btnIconCancel.Enabled = false;
                lblIconStatus.Text = "Отмена операции...";
                iconCts.Cancel();
            }
        }

        private async void BtnIconUninstall_Click(object sender, EventArgs e)
        {
            string targetDir = IconsCore.NormalizeWowDir(txtIconPath.Text);
            if (string.IsNullOrEmpty(targetDir) || !Directory.Exists(targetDir))
            {
                MessageBox.Show(this, "Укажите корректную папку клиента _forever_.", "Папка не выбрана", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (BackupManager.IsWowRunning())
            {
                DialogResult runWarn = MessageBox.Show(this,
                    "World of Warcraft сейчас запущен. Лучше закрыть игру перед удалением иконок.\nВсё равно продолжить?",
                    "Игра запущена", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (runWarn != DialogResult.Yes) return;
            }

            DialogResult confirm = MessageBox.Show(this,
                "Удалить HD-иконки (Interface\\Icons и файлы связки ключей) и вернуть стандартные иконки Blizzard?\n\nВаши аддоны (AddOns) и настройки (WTF) останутся нетронутыми.",
                "Удаление HD-иконок", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            SetIconBusyState(true);
            btnIconCancel.Enabled = false;
            lblIconStatus.ForeColor = ColText;
            lblIconStatus.Text = "Удаление HD-иконок...";

            try
            {
                int removed = await Task.Run<int>(() => IconsCore.UninstallIcons(targetDir));
                ValidateIconWowDirAsync(targetDir);
                iconProgressBar.Value = 0;
                lblIconStatus.ForeColor = ColGood;
                lblIconStatus.Text = string.Format("Удаление завершено (удалено файлов: {0}).", removed);
                MessageBox.Show(this, string.Format("HD-иконки удалены (файлов удалено: {0}). Игра вернётся к стандартным иконкам.", removed),
                    "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                lblIconStatus.ForeColor = ColErr;
                lblIconStatus.Text = "Ошибка удаления: " + ex.Message;
                MessageBox.Show(this, "Не удалось удалить иконки:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!this.IsDisposed) SetIconBusyState(false);
            }
        }

        // ==================== VIEW 6: BACKGROUND ENTER CLICKER ====================
        private void BuildClickerView()
        {
            int cw = S(960);
            int leftX = (totalW - cw) / 2;
            int y = S(18);

            WowPanel pnlTarget = CreateCard(leftX, y, cw, S(122), true, WowPalette.FelEmerald);
            pnlTarget.Controls.Add(new Label
            {
                Text = "Целевое окно (куда отправлять нажатия Enter в фоне):",
                Font = new Font("Georgia", 10.6f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), S(10)),
                Size = new Size(cw - S(32), S(24))
            });

            cmbClickWindows = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput, ForeColor = ColText, FlatStyle = FlatStyle.Flat,
                Location = new Point(S(16), S(42)),
                Size = new Size(cw - S(364), S(30))
            };
            cmbClickWindows.SelectedIndexChanged += delegate { UpdateSelectedClickWindowFromCombo(); };
            pnlTarget.Controls.Add(cmbClickWindows);

            btnClickRefresh = CreateButton("Обновить", cw - S(338), S(41), S(136), S(32), WowButtonStyle.DarkIron);
            btnClickRefresh.Click += async delegate { await RefreshClickerWindowsAsync(); };
            pnlTarget.Controls.Add(btnClickRefresh);

            btnClickCapture = CreateButton("Захват (3 сек)", cw - S(192), S(41), S(176), S(32), WowButtonStyle.Teal);
            btnClickCapture.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            btnClickCapture.Click += BtnClickCapture_Click;
            pnlTarget.Controls.Add(btnClickCapture);

            lblClickWinStatus = new Label
            {
                Text = "Список окон загрузится при открытии раздела...",
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), S(82)),
                Size = new Size(cw - S(32), S(28))
            };
            pnlTarget.Controls.Add(lblClickWinStatus);
            pnlViewClicker.Controls.Add(pnlTarget);
            y += S(136);

            int colW = S(470);
            int colH = S(396);

            WowPanel pnlSet = CreateCard(leftX, y, colW, colH, true, WowPalette.GoldBright);
            int sw = colW - S(32);
            int sy = S(14);

            pnlSet.Controls.Add(new Label
            {
                Text = "Настройки нажатий",
                Font = new Font("Georgia", 11.2f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), sy),
                Size = new Size(sw, S(26))
            });
            sy += S(36);

            nudClickInterval = AddNumericSettingRow(pnlSet, "Интервал (мс):", sy, 50, 60000, 500, 50, colW);
            sy += S(44);

            nudClickJitter = AddNumericSettingRow(pnlSet, "Случайный разброс ± (мс):", sy, 0, 10000, 50, 10, colW);
            sy += S(44);

            nudClickHold = AddNumericSettingRow(pnlSet, "Удержание клавиши (мс):", sy, 10, 500, 40, 5, colW);
            sy += S(46);

            pnlSet.Controls.Add(new Label
            {
                Text = "Горячая клавиша Старт/Стоп:",
                Font = new Font("Segoe UI", 9.4f, FontStyle.Regular),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(S(16), sy),
                Size = new Size(S(240), S(28))
            });

            cmbClickHotkey = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput, ForeColor = ColText, FlatStyle = FlatStyle.Flat,
                Location = new Point(colW - S(160), sy),
                Size = new Size(S(144), S(30))
            };
            cmbClickHotkey.Items.AddRange(new object[] { "F8", "F9", "F10", "Pause", "Выкл" });
            cmbClickHotkey.SelectedIndex = 0;
            cmbClickHotkey.SelectedIndexChanged += delegate { UpdateClickerToggleButtonVisual(); };
            pnlSet.Controls.Add(cmbClickHotkey);
            sy += S(46);

            chkClickSendChar = new CheckBox
            {
                Text = "Также отправлять WM_CHAR (если окно игнорирует KEYDOWN)",
                Checked = false,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), sy),
                Size = new Size(sw, S(26))
            };
            pnlSet.Controls.Add(chkClickSendChar);
            sy += S(30);

            chkClickTopMost = new CheckBox
            {
                Text = "Закрепить окно программы поверх всех окон",
                Checked = false,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), sy),
                Size = new Size(sw, S(26))
            };
            chkClickTopMost.CheckedChanged += delegate { this.TopMost = chkClickTopMost.Checked; };
            pnlSet.Controls.Add(chkClickTopMost);
            sy += S(30);

            chkClickTray = new CheckBox
            {
                Text = "Сворачивать в системный трей при работе кликера",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), sy),
                Size = new Size(sw, S(26))
            };
            pnlSet.Controls.Add(chkClickTray);

            pnlViewClicker.Controls.Add(pnlSet);

            // Right Card: Controls & Stats
            WowPanel pnlCtrl = CreateCard(leftX + colW + S(20), y, colW, colH, true, WowPalette.FelEmerald);
            int rw = colW - S(32);
            int ry = S(14);

            pnlCtrl.Controls.Add(new Label
            {
                Text = "Управление и статус",
                Font = new Font("Georgia", 11.2f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(26))
            });
            ry += S(38);

            btnClickToggle = CreateButton("▶ СТАРТ (F8)", S(16), ry, S(254), S(46), WowButtonStyle.Emerald);
            btnClickToggle.Font = new Font("Segoe UI", 10.6f, FontStyle.Bold);
            btnClickToggle.Click += delegate
            {
                if (clickIsRunning) StopClicker();
                else StartClicker();
            };
            pnlCtrl.Controls.Add(btnClickToggle);

            btnClickTest = CreateButton("Тест (1 раз)", S(282), ry, rw - S(266), S(46), WowButtonStyle.DarkIron);
            btnClickTest.Font = new Font("Segoe UI", 9.6f, FontStyle.Bold);
            btnClickTest.Click += BtnClickTest_Click;
            pnlCtrl.Controls.Add(btnClickTest);
            ry += S(60);

            lblClickStatus = new Label
            {
                Text = "Остановлен",
                Font = new Font("Segoe UI", 9.6f, FontStyle.Bold),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(44))
            };
            pnlCtrl.Controls.Add(lblClickStatus);
            ry += S(52);

            lblClickStats = new Label
            {
                Text = "Отправлено нажатий: 0  |  Последнее: —",
                Font = new Font("Segoe UI", 9.4f, FontStyle.Regular),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(S(16), ry),
                Size = new Size(rw - S(104), S(30))
            };
            pnlCtrl.Controls.Add(lblClickStats);

            btnClickReset = CreateButton("Сброс", colW - S(112), ry, S(96), S(30), WowButtonStyle.DarkIron);
            btnClickReset.Click += delegate
            {
                Interlocked.Exchange(ref clickCount, 0);
                clickLastTime = DateTime.MinValue;
                UpdateClickerStatsLabel();
            };
            pnlCtrl.Controls.Add(btnClickReset);
            ry += S(44);

            bool isAdmin = Win32.IsAdministrator();
            lblClickAdmin = new Label
            {
                Text = isAdmin ? "Права процесса: Администратор" : "Права процесса: Обычные",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Regular),
                ForeColor = isAdmin ? ColGood : ColWarn,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(S(16), ry),
                Size = new Size(rw - S(178), S(32))
            };
            pnlCtrl.Controls.Add(lblClickAdmin);

            btnClickAdmin = CreateButton("От админа", colW - S(182), ry, S(166), S(32), WowButtonStyle.DarkIron);
            btnClickAdmin.Visible = !isAdmin;
            btnClickAdmin.Click += delegate
            {
                SaveCurrentSettings();
                if (Win32.RelaunchAsAdministrator("--view=clicker"))
                {
                    StopClicker();
                    Application.Exit();
                }
            };
            pnlCtrl.Controls.Add(btnClickAdmin);
            ry += S(48);

            pnlCtrl.Controls.Add(new Label
            {
                Text = "Важно: не сворачивайте WoW кнопкой «–» в панель задач! Просто переключитесь в другое окно через Alt-Tab — тогда Enter стабильно доходит в фоне.\n\nПри сворачивании нашей программы с активным кликером она уходит в трей.",
                Font = new Font("Segoe UI", 8.6f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, colH - ry - S(12))
            });

            pnlViewClicker.Controls.Add(pnlCtrl);

            pnlViewClicker.Controls.Add(new Label
            {
                Text = "Совет: если игра запущена от имени администратора, нажмите «От админа», чтобы Windows (UIPI) не блокировал PostMessageW.",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(leftX, y + colH + S(14)),
                Size = new Size(cw, S(24))
            });

            clickStatusTimer = new System.Windows.Forms.Timer { Interval = 500 };
            clickStatusTimer.Tick += delegate { UpdateClickWindowLiveStatus(); };

            clickCaptureTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            clickCaptureTimer.Tick += ClickCaptureTimer_Tick;

            clickHotkeyTimer = new System.Windows.Forms.Timer { Interval = 80 };
            clickHotkeyTimer.Tick += ClickHotkeyTimer_Tick;
        }

        private NumericUpDown AddNumericSettingRow(Panel parent, string labelText, int y, int min, int max, int val, int inc, int panelW)
        {
            parent.Controls.Add(new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 9.4f, FontStyle.Regular),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(S(16), y),
                Size = new Size(S(240), S(28))
            });

            var nud = new NumericUpDown
            {
                Minimum = min, Maximum = max, Value = val, Increment = inc,
                BackColor = ColInput, ForeColor = ColText, BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(panelW - S(160), y + S(1)),
                Size = new Size(S(144), S(28))
            };
            parent.Controls.Add(nud);
            return nud;
        }

        private async void EnsureClickerInitializedAsync()
        {
            if (!clickStatusTimer.Enabled) clickStatusTimer.Start();
            if (!clickHotkeyTimer.Enabled) clickHotkeyTimer.Start();

            if (clickerInitialized) return;
            clickerInitialized = true;
            await RefreshClickerWindowsAsync();
        }

        private async Task RefreshClickerWindowsAsync()
        {
            btnClickRefresh.Enabled = false;
            lblClickWinStatus.ForeColor = ColWarn;
            lblClickWinStatus.Text = "Обновление списка окон...";

            uint ownPid = (uint)Process.GetCurrentProcess().Id;
            List<WindowInfo> list = await Task.Run(() => Win32.ListWindows(ownPid));
            if (this.IsDisposed) return;

            IntPtr prevHwnd = clickTargetHwnd;
            clickWindows.Clear();
            clickWindows.AddRange(list);

            cmbClickWindows.BeginUpdate();
            cmbClickWindows.Items.Clear();
            int selIdx = -1;
            for (int i = 0; i < clickWindows.Count; i++)
            {
                cmbClickWindows.Items.Add(clickWindows[i]);
                if (prevHwnd != IntPtr.Zero && clickWindows[i].Hwnd == prevHwnd) selIdx = i;
            }
            if (selIdx < 0 && clickWindows.Count > 0) selIdx = 0;
            cmbClickWindows.EndUpdate();

            if (selIdx >= 0) cmbClickWindows.SelectedIndex = selIdx;
            btnClickRefresh.Enabled = true;
            UpdateSelectedClickWindowFromCombo();
        }

        private void UpdateSelectedClickWindowFromCombo()
        {
            int idx = cmbClickWindows.SelectedIndex;
            if (idx >= 0 && idx < clickWindows.Count)
            {
                clickTargetHwnd = clickWindows[idx].Hwnd;
                clickTargetDesc = clickWindows[idx].ToString();
            }
            else
            {
                clickTargetHwnd = IntPtr.Zero;
                clickTargetDesc = string.Empty;
            }
            UpdateClickWindowLiveStatus();
        }

        private void UpdateClickWindowLiveStatus()
        {
            if (this.IsDisposed) return;

            if (clickTargetHwnd == IntPtr.Zero)
            {
                lblClickWinStatus.ForeColor = ColMuted;
                lblClickWinStatus.Text = "Окно не выбрано. Выберите WoW в списке или нажмите «Захват (3 сек)».";
            }
            else if (!Win32.IsWindow(clickTargetHwnd))
            {
                lblClickWinStatus.ForeColor = ColErr;
                lblClickWinStatus.Text = "Выбранное окно было закрыто. Нажмите «Обновить».";
                if (clickIsRunning) StopClicker();
            }
            else if (Win32.IsIconic(clickTargetHwnd))
            {
                lblClickWinStatus.ForeColor = ColWarn;
                lblClickWinStatus.Text = "Окно свёрнуто в панель задач! Разверните его (можно перекрыть другим окном через Alt-Tab).";
            }
            else if (Win32.GetForegroundWindow() == clickTargetHwnd)
            {
                lblClickWinStatus.ForeColor = ColGood;
                lblClickWinStatus.Text = "Окно активно и готово к приёму Enter.";
            }
            else
            {
                lblClickWinStatus.ForeColor = ColGood;
                lblClickWinStatus.Text = "Окно открыто в фоне (Alt-Tab) — готово к фоновой отправке Enter.";
            }

            if (!clickIsRunning && activeView != AppView.Clicker) clickStatusTimer.Stop();
            UpdateClickerHomeAndHeaderBadges();
        }

        private void BtnClickCapture_Click(object sender, EventArgs e)
        {
            if (clickCaptureTimer.Enabled) return;
            clickCaptureSecondsLeft = 3;
            btnClickCapture.Enabled = false;
            btnClickCapture.Text = string.Format("Переключитесь ({0})...", clickCaptureSecondsLeft);
            clickCaptureTimer.Start();
        }

        private async void ClickCaptureTimer_Tick(object sender, EventArgs e)
        {
            clickCaptureSecondsLeft--;
            if (clickCaptureSecondsLeft > 0)
            {
                btnClickCapture.Text = string.Format("Переключитесь ({0})...", clickCaptureSecondsLeft);
                return;
            }

            clickCaptureTimer.Stop();
            btnClickCapture.Enabled = true;
            btnClickCapture.Text = "Захват (3 сек)";

            IntPtr fg = Win32.GetForegroundWindow();
            if (fg != IntPtr.Zero && fg != this.Handle)
            {
                clickTargetHwnd = fg;
                await RefreshClickerWindowsAsync();
                for (int i = 0; i < clickWindows.Count; i++)
                {
                    if (clickWindows[i].Hwnd == fg) { cmbClickWindows.SelectedIndex = i; break; }
                }
            }
        }

        private int GetSelectedHotkeyVk()
        {
            string hk = cmbClickHotkey.Text;
            if (hk == "F8") return Win32.VK_F8;
            if (hk == "F9") return Win32.VK_F9;
            if (hk == "F10") return Win32.VK_F10;
            if (hk == "Pause") return Win32.VK_PAUSE;
            return 0;
        }

        private void ClickHotkeyTimer_Tick(object sender, EventArgs e)
        {
            if (!clickIsRunning && activeView != AppView.Clicker)
            {
                hotkeyWasDown = false;
                clickHotkeyTimer.Stop();
                return;
            }

            int vk = GetSelectedHotkeyVk();
            if (vk == 0) { hotkeyWasDown = false; return; }

            bool isDown = (Win32.GetAsyncKeyState(vk) & 0x8000) != 0;
            if (isDown && !hotkeyWasDown)
            {
                hotkeyWasDown = true;
                if (clickIsRunning) StopClicker();
                else if (activeView == AppView.Clicker) StartClicker();
            }
            else if (!isDown) hotkeyWasDown = false;
        }

        private void BtnClickTest_Click(object sender, EventArgs e)
        {
            if (clickTargetHwnd == IntPtr.Zero || !Win32.IsWindow(clickTargetHwnd))
            {
                MessageBox.Show(this, "Сначала выберите существующее окно.", "Нет окна", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SendResult res = Win32.SendEnter(clickTargetHwnd, (int)nudClickHold.Value, chkClickSendChar.Checked, null);
            if (res.Success)
            {
                Interlocked.Increment(ref clickCount);
                clickLastTime = DateTime.Now;
                lblClickStatus.ForeColor = ColGood;
                lblClickStatus.Text = "Тестовое нажатие Enter успешно отправлено!";
                UpdateClickerStatsLabel();
            }
            else
            {
                lblClickStatus.ForeColor = ColErr;
                lblClickStatus.Text = res.Message;
            }
        }

        private void StartClicker()
        {
            if (clickIsRunning) return;
            if (clickTargetHwnd == IntPtr.Zero || !Win32.IsWindow(clickTargetHwnd))
            {
                MessageBox.Show(this, "Выберите корректное окно (например World of Warcraft).", "Нет целевого окна", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            IntPtr target = clickTargetHwnd;
            int intervalMs = (int)nudClickInterval.Value;
            int jitterMs = (int)nudClickJitter.Value;
            int holdMs = (int)nudClickHold.Value;
            bool sendChar = chkClickSendChar.Checked;

            if (clickStopEvent != null) clickStopEvent.Dispose();
            clickStopEvent = new ManualResetEventSlim(false);
            clickIsRunning = true;

            if (!clickStatusTimer.Enabled) clickStatusTimer.Start();
            if (!clickHotkeyTimer.Enabled) clickHotkeyTimer.Start();

            lblClickStatus.ForeColor = ColGood;
            lblClickStatus.Text = string.Format("Работает в фоне -> {0}", clickTargetDesc);
            UpdateClickerToggleButtonVisual();
            UpdateClickerHomeAndHeaderBadges();

            ManualResetEventSlim stopSig = clickStopEvent;
            clickWorkerThread = new Thread(delegate()
            {
                var rng = new Random();
                while (!stopSig.IsSet)
                {
                    SendResult res = Win32.SendEnter(target, holdMs, sendChar, stopSig);
                    if (stopSig.IsSet) break;

                    if (res.Success)
                    {
                        Interlocked.Increment(ref clickCount);
                        clickLastTime = DateTime.Now;
                        if (!this.IsDisposed && this.IsHandleCreated)
                        {
                            try { this.BeginInvoke((Action)delegate { if (!this.IsDisposed) UpdateClickerStatsLabel(); }); }
                            catch { }
                        }
                    }
                    else
                    {
                        if (!this.IsDisposed && this.IsHandleCreated)
                        {
                            try
                            {
                                this.BeginInvoke((Action)delegate
                                {
                                    if (this.IsDisposed) return;
                                    lblClickStatus.ForeColor = ColErr;
                                    lblClickStatus.Text = res.Message;
                                    StopClicker();
                                });
                            }
                            catch { }
                        }
                        break;
                    }

                    int delta = jitterMs > 0 ? rng.Next(-jitterMs, jitterMs + 1) : 0;
                    int waitMs = Math.Max(20, intervalMs + delta);
                    if (stopSig.Wait(waitMs)) break;
                }
            });
            clickWorkerThread.IsBackground = true;
            clickWorkerThread.Start();
        }

        private void StopClicker()
        {
            if (!clickIsRunning) return;
            clickIsRunning = false;

            if (clickStopEvent != null) { try { clickStopEvent.Set(); } catch { } }
            if (clickWorkerThread != null && clickWorkerThread.IsAlive) clickWorkerThread.Join(300);
            clickWorkerThread = null;

            if (!this.IsDisposed)
            {
                if (lblClickStatus.ForeColor != ColErr)
                {
                    lblClickStatus.ForeColor = ColMuted;
                    lblClickStatus.Text = "Остановлен";
                }
                UpdateClickerToggleButtonVisual();
                UpdateClickerHomeAndHeaderBadges();
                if (trayIcon != null && this.Visible) trayIcon.Visible = false;
            }
        }

        // ==================== VIEW 7: GUILD ADDON MANAGER (OrgrimmarWritRoute) ====================
        private void BuildWritRouteView()
        {
            int y = S(14);

            pnlViewWritRoute.Controls.Add(new Label
            {
                Text = "Папка WoW:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ColGold,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(pad, y + S(2)),
                Size = new Size(S(102), S(28))
            });

            cmbWritWowDir = new ComboBox
            {
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(pad + S(106), y + S(1)),
                Size = new Size(innerW - S(352), S(30))
            };
            cmbWritWowDir.SelectedIndexChanged += delegate
            {
                if (suppressClientSelectionChanged || !writRouteInitialized) return;
                RefreshWritRouteStatus();
            };
            pnlViewWritRoute.Controls.Add(cmbWritWowDir);

            btnWritBrowse = CreateButton("Обзор...", pad + innerW - S(236), y, S(108), S(32), WowButtonStyle.DarkIron);
            btnWritBrowse.Click += BtnWritBrowse_Click;
            pnlViewWritRoute.Controls.Add(btnWritBrowse);

            btnWritRefresh = CreateButton("Обновить", pad + innerW - S(120), y, S(120), S(32), WowButtonStyle.Teal);
            btnWritRefresh.Font = new Font("Segoe UI", 9.4f, FontStyle.Bold);
            btnWritRefresh.Click += delegate { RefreshWritRouteStatus(); };
            pnlViewWritRoute.Controls.Add(btnWritRefresh);
            y += S(44);

            int leftW = S(580);
            int rightX = pad + leftW + S(16);
            int rightW = innerW - leftW - S(16);
            int cardH = bodyH - y - S(16);

            // Left Card: Core Bundled Addon + Enable/Disable + Step-by-step overview
            WowPanel cardCore = CreateCard(pad, y, leftW, cardH, true, WowPalette.AmberGold);
            int lw = leftW - S(32);
            int ly = S(14);

            cardCore.Controls.Add(new Label
            {
                Text = "Аддон: Маршрут торговцев (OrgrimmarWritRoute)",
                Font = new Font("Georgia", 11.4f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(lw, S(26))
            });
            ly += S(30);

            lblWritStatus = new Label
            {
                Text = "Проверка статуса аддона...",
                Font = new Font("Segoe UI", 9.6f, FontStyle.Bold),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(lw, S(24))
            };
            cardCore.Controls.Add(lblWritStatus);
            ly += S(24);

            lblWritCharsSummary = new Label
            {
                Text = "Персонажи (AddOns.txt): проверка...",
                Font = new Font("Segoe UI", 8.9f, FontStyle.Regular),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(lw, S(22))
            };
            cardCore.Controls.Add(lblWritCharsSummary);
            ly += S(30);

            int halfBtn = (lw - S(12)) / 2;
            btnWritInstall = CreateButton("Установить / Обновить v" + WritRouteAddonEngine.BundledVersion, S(16), ly, halfBtn + S(60), S(38), WowButtonStyle.Emerald);
            btnWritInstall.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnWritInstall.Click += BtnWritInstall_Click;
            cardCore.Controls.Add(btnWritInstall);

            btnWritUninstall = CreateButton("Удалить аддон", S(16) + halfBtn + S(70), ly, halfBtn - S(60), S(38), WowButtonStyle.DarkIron);
            btnWritUninstall.Click += BtnWritUninstall_Click;
            cardCore.Controls.Add(btnWritUninstall);
            ly += S(48);

            cardCore.Controls.Add(new Label
            {
                Text = "Включение / выключение в WoW (AddOns.txt):",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(lw, S(22))
            });
            ly += S(24);

            cmbWritChar = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(S(16), ly),
                Size = new Size(lw, S(30))
            };
            cmbWritChar.SelectedIndexChanged += delegate { UpdateWritToggleButtonsHint(); };
            cardCore.Controls.Add(cmbWritChar);
            ly += S(36);

            btnWritEnable = CreateButton("Включить в WoW", S(16), ly, halfBtn, S(36), WowButtonStyle.Emerald);
            btnWritEnable.Font = new Font("Segoe UI", 9.4f, FontStyle.Bold);
            btnWritEnable.Click += delegate { ToggleWritAddonInWow(true); };
            cardCore.Controls.Add(btnWritEnable);

            btnWritDisable = CreateButton("Выключить в WoW", S(16) + halfBtn + S(12), ly, halfBtn, S(36), WowButtonStyle.HordeCrimson);
            btnWritDisable.Font = new Font("Segoe UI", 9.4f, FontStyle.Bold);
            btnWritDisable.Click += delegate { ToggleWritAddonInWow(false); };
            cardCore.Controls.Add(btnWritDisable);
            ly += S(46);

            cardCore.Controls.Add(new Label
            {
                Text = "Пошаговый гайд внутри аддона (/owr -> вкладка «0. Гайд»):",
                Font = new Font("Segoe UI", 8.9f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(lw, S(20))
            });
            ly += S(22);

            txtWritGuide = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = ColCard,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 8.6f, FontStyle.Regular),
                Location = new Point(S(16), ly),
                Size = new Size(lw, Math.Max(S(110), cardH - ly - S(16))),
                Text =
                    "0) Первый ящик и бумажка в Степи: купите 1 ящик + наполнение, подойдите к АХ и проспамьте кнопку покупки (клик-клик-клик). Соберите и сдайте -> получите «Ярлык доставки» к Докими.\r\n" +
                    "1) Квест у Докими (2 ящика): возьмите «Вы приняты!», купите 2 самых дешёвых ящика на АХ (проспамьте кнопку покупки).\r\n" +
                    "2) 3 ближайших заказа («Особые доставки»): 3 простые точки прямо в Ясеневом лесу (Cowardly Peon x2, Grembly x1) — скупаются на АХ в 1 очередь.\r\n" +
                    "3) Основной маршрут: жмите «Строим маршрут от Оргриммара ->» для массовой прокачки репутации (Калимдор -> ВК, порталы, нить на карте, авто-сдача).\r\n\r\n" +
                    "Команды в чате: /owr (окно) • /owr ah (окно АХ) • /owr pack (макрос сборки ящиков)"
            };
            cardCore.Controls.Add(txtWritGuide);
            pnlViewWritRoute.Controls.Add(cardCore);

            // Right Card: Optional Dependencies & Helpers
            WowPanel cardDeps = CreateCard(rightX, y, rightW, cardH, true, WowPalette.ArcaneViolet);
            int rw = rightW - S(32);
            int ry = S(14);

            cardDeps.Controls.Add(new Label
            {
                Text = "Зависимости и помощники",
                Font = new Font("Georgia", 11.4f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(26))
            });
            ry += S(30);

            cardDeps.Controls.Add(new Label
            {
                Text = "Обязательных зависимостей нет — «Маршрут торговцев» работает сам по себе.\nНиже — полезные дополнения (установка в 1 клик прямо в игру):",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(54))
            });
            ry += S(60);

            // Auctionator block
            cardDeps.Controls.Add(new Label
            {
                Text = "1. Auctionator (подсказка цен АХ до скана)",
                Font = new Font("Segoe UI", 9.6f, FontStyle.Bold),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(22))
            });
            ry += S(22);

            lblAucStatus = new Label
            {
                Text = "Статус: проверка...",
                Font = new Font("Segoe UI", 8.9f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(34))
            };
            cardDeps.Controls.Add(lblAucStatus);
            ry += S(38);

            btnAucInstall = CreateButton("Скачать и установить Auctionator", S(16), ry, rw, S(36), WowButtonStyle.Teal);
            btnAucInstall.Font = new Font("Segoe UI", 9.3f, FontStyle.Bold);
            btnAucInstall.Click += BtnAucInstall_Click;
            cardDeps.Controls.Add(btnAucInstall);
            ry += S(44);

            pbWritAuc = new WowProgressBar
            {
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(18)),
                Minimum = 0,
                Maximum = 100,
                Value = 0
            };
            cardDeps.Controls.Add(pbWritAuc);
            ry += S(34);

            // TomTom block
            cardDeps.Controls.Add(new Label
            {
                Text = "2. TomTom (стрелка направления, опционально)",
                Font = new Font("Segoe UI", 9.6f, FontStyle.Bold),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(22))
            });
            ry += S(22);

            lblTomTomStatus = new Label
            {
                Text = "Встроенная нить и метки на карте уже работают без TomTom.",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(38))
            };
            cardDeps.Controls.Add(lblTomTomStatus);
            ry += S(42);

            btnTomTom = CreateButton("Открыть TomTom на CurseForge", S(16), ry, rw, S(34), WowButtonStyle.DarkIron);
            btnTomTom.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo { FileName = WritRouteAddonEngine.TomTomCurseForgeUrl, UseShellExecute = true }); }
                catch { }
            };
            cardDeps.Controls.Add(btnTomTom);
            ry += S(48);

            cardDeps.Controls.Add(new Label
            {
                Text = "Совет: если игра запущена во время установки/включения, введите /reload или перезайдите в меню выбора персонажей.",
                Font = new Font("Segoe UI", 8.4f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), Math.Max(ry, cardH - S(58))),
                Size = new Size(rw, S(44))
            });

            pnlViewWritRoute.Controls.Add(cardDeps);
        }

        private async void EnsureWritRouteInitializedAsync()
        {
            if (writRouteInitialized)
            {
                RefreshWritRouteStatus();
                return;
            }
            writRouteInitialized = true;

            List<string> aoDirs = await GetOrDetectClientsAsync();
            if (this.IsDisposed) return;

            var wowRoots = new List<string>();
            if (!string.IsNullOrEmpty(cachedWowDir) && Directory.Exists(cachedWowDir))
            {
                wowRoots.Add(cachedWowDir);
            }
            for (int i = 0; i < aoDirs.Count; i++)
            {
                string r = WritRouteAddonEngine.NormalizeWowRoot(aoDirs[i]);
                if (!string.IsNullOrEmpty(r) && !wowRoots.Contains(r, StringComparer.OrdinalIgnoreCase))
                {
                    wowRoots.Add(r);
                }
            }

            suppressClientSelectionChanged = true;
            cmbWritWowDir.BeginUpdate();
            cmbWritWowDir.Items.Clear();
            for (int i = 0; i < wowRoots.Count; i++)
            {
                cmbWritWowDir.Items.Add(wowRoots[i]);
            }
            if (cmbWritWowDir.Items.Count > 0) cmbWritWowDir.SelectedIndex = 0;
            cmbWritWowDir.EndUpdate();
            suppressClientSelectionChanged = false;

            RefreshWritRouteStatus();
        }

        private string GetSelectedWritWowDir()
        {
            string raw = cmbWritWowDir != null ? cmbWritWowDir.Text : null;
            if (string.IsNullOrWhiteSpace(raw)) raw = cachedWowDir;
            return WritRouteAddonEngine.NormalizeWowRoot(raw);
        }

        private async void RefreshHomeWritBannerStatusAsync()
        {
            string wowDir = await ResolveWowDirAsync();
            if (this.IsDisposed || lblHomeWritStatus == null) return;
            if (string.IsNullOrWhiteSpace(wowDir) || !Directory.Exists(Path.Combine(wowDir, "Interface")))
            {
                lblHomeWritStatus.ForeColor = ColMuted;
                lblHomeWritStatus.Text = "Нажмите для установки в WoW";
                return;
            }
            WritRouteAddonStatus st = await Task.Run(() => WritRouteAddonEngine.GetStatus(wowDir));
            if (this.IsDisposed || lblHomeWritStatus == null) return;
            ApplyWritStatusToHomeBadge(st);
        }

        private void ApplyWritStatusToHomeBadge(WritRouteAddonStatus st)
        {
            if (lblHomeWritStatus == null || st == null) return;
            if (!st.IsInstalled)
            {
                lblHomeWritStatus.ForeColor = ColWarn;
                lblHomeWritStatus.Text = "Не установлен  •  Установка в 1 клик";
            }
            else if (st.NeedsUpdate)
            {
                lblHomeWritStatus.ForeColor = ColWarn;
                lblHomeWritStatus.Text = string.Format("v{0} -> Доступна v{1}", string.IsNullOrEmpty(st.InstalledVersion) ? "?" : st.InstalledVersion, WritRouteAddonEngine.BundledVersion);
            }
            else
            {
                lblHomeWritStatus.ForeColor = ColGood;
                lblHomeWritStatus.Text = string.Format("Установлен v{0}  •  Вкл: {1}/{2} перс.",
                    string.IsNullOrEmpty(st.InstalledVersion) ? WritRouteAddonEngine.BundledVersion : st.InstalledVersion,
                    st.EnabledCharsCount, st.TotalCharsCount);
            }
        }

        private void RefreshWritRouteStatus()
        {
            string wowDir = GetSelectedWritWowDir();
            if (string.IsNullOrWhiteSpace(wowDir) || !Directory.Exists(Path.Combine(wowDir, "Interface")))
            {
                lastWritStatus = null;
                lblWritStatus.ForeColor = ColWarn;
                lblWritStatus.Text = "Папка WoW не выбрана или не содержит папку Interface.";
                lblWritCharsSummary.Text = "Выберите корневую папку World of Warcraft кнопкой «Обзор...».";
                btnWritInstall.Enabled = false;
                btnWritUninstall.Enabled = false;
                btnWritEnable.Enabled = false;
                btnWritDisable.Enabled = false;
                btnAucInstall.Enabled = false;
                return;
            }

            WritRouteAddonStatus st = WritRouteAddonEngine.GetStatus(wowDir);
            lastWritStatus = st;
            ApplyWritStatusToHomeBadge(st);

            if (!st.IsInstalled)
            {
                lblWritStatus.ForeColor = ColWarn;
                lblWritStatus.Text = string.Format("Статус: Не установлен (вшита версия v{0})", WritRouteAddonEngine.BundledVersion);
                btnWritInstall.Text = "Установить аддон v" + WritRouteAddonEngine.BundledVersion;
                btnWritInstall.ButtonStyle = WowButtonStyle.Emerald;
            }
            else if (st.NeedsUpdate)
            {
                lblWritStatus.ForeColor = ColGold;
                lblWritStatus.Text = string.Format("Статус: Установлен v{0} (доступна вшитая v{1})",
                    string.IsNullOrEmpty(st.InstalledVersion) ? "?" : st.InstalledVersion,
                    WritRouteAddonEngine.BundledVersion);
                btnWritInstall.Text = "Обновить до v" + WritRouteAddonEngine.BundledVersion;
                btnWritInstall.ButtonStyle = WowButtonStyle.AmberGold;
            }
            else
            {
                lblWritStatus.ForeColor = ColGood;
                lblWritStatus.Text = string.Format("Статус: Установлена актуальная версия v{0}", st.InstalledVersion);
                btnWritInstall.Text = "Переустановить v" + WritRouteAddonEngine.BundledVersion;
                btnWritInstall.ButtonStyle = WowButtonStyle.Teal;
            }

            lblWritCharsSummary.ForeColor = (st.TotalCharsCount == 0 || st.EnabledCharsCount > 0) ? ColText : ColWarn;
            lblWritCharsSummary.Text = st.TotalCharsCount > 0
                ? string.Format("Включён в AddOns.txt: у {0} из {1} персонажей", st.EnabledCharsCount, st.TotalCharsCount)
                : "Файлы AddOns.txt появятся после первого входа персонажем в игру.";

            int prevSel = cmbWritChar.SelectedIndex;
            cmbWritChar.BeginUpdate();
            cmbWritChar.Items.Clear();
            cmbWritChar.Items.Add(string.Format("Все персонажи ({0})", st.TotalCharsCount));
            for (int i = 0; i < st.Characters.Count; i++)
            {
                CharacterAddonState ch = st.Characters[i];
                cmbWritChar.Items.Add(string.Format("{0}  [{1}]", ch.DisplayName, ch.IsEnabled ? "ВКЛ" : "ВЫКЛ"));
            }
            cmbWritChar.SelectedIndex = (prevSel >= 0 && prevSel < cmbWritChar.Items.Count) ? prevSel : 0;
            cmbWritChar.EndUpdate();

            btnWritInstall.Enabled = !writRouteBusy;
            btnWritUninstall.Enabled = !writRouteBusy && st.IsInstalled;
            bool hasChars = st.TotalCharsCount > 0;
            btnWritEnable.Enabled = !writRouteBusy && st.IsInstalled && hasChars;
            btnWritDisable.Enabled = !writRouteBusy && st.IsInstalled && hasChars;

            if (st.AuctionatorInstalled)
            {
                lblAucStatus.ForeColor = ColGood;
                lblAucStatus.Text = string.Format("Установлен (v{0}) — цены АХ подхватываются автоматически.",
                    string.IsNullOrEmpty(st.AuctionatorVersion) ? "?" : st.AuctionatorVersion);
                btnAucInstall.Text = "Переустановить Auctionator";
            }
            else
            {
                lblAucStatus.ForeColor = ColWarn;
                lblAucStatus.Text = "Не установлен (рекомендуется для подсказок цен).";
                btnAucInstall.Text = "Скачать и установить Auctionator";
            }
            btnAucInstall.Enabled = !writRouteBusy;

            if (st.TomTomInstalled)
            {
                lblTomTomStatus.ForeColor = ColGood;
                lblTomTomStatus.Text = string.Format("Установлен (v{0}).", string.IsNullOrEmpty(st.TomTomVersion) ? "?" : st.TomTomVersion);
            }
            else
            {
                lblTomTomStatus.ForeColor = ColMuted;
                lblTomTomStatus.Text = "Не установлен (опционально: встроенные метки и нить на карте уже есть).";
            }

            UpdateWritToggleButtonsHint();
        }

        private void UpdateWritToggleButtonsHint()
        {
            if (lastWritStatus == null || cmbWritChar == null) return;
            int idx = cmbWritChar.SelectedIndex;
            if (idx <= 0)
            {
                btnWritEnable.Text = "Включить всем в WoW";
                btnWritDisable.Text = "Выключить всем в WoW";
            }
            else
            {
                btnWritEnable.Text = "Включить персонажу";
                btnWritDisable.Text = "Выключить персонажу";
            }
        }

        private void BtnWritBrowse_Click(object sender, EventArgs e)
        {
            using (var fbd = new FolderBrowserDialog { Description = "Выберите корневую папку World of Warcraft Forever" })
            {
                if (fbd.ShowDialog(this) == DialogResult.OK)
                {
                    string norm = WritRouteAddonEngine.NormalizeWowRoot(fbd.SelectedPath);
                    if (!Directory.Exists(Path.Combine(norm, "Interface")))
                    {
                        MessageBox.Show(this, "В выбранной папке не найдена папка Interface.", "Некорректная папка WoW", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    cmbWritWowDir.Text = norm;
                    cachedWowDir = norm;
                    RefreshWritRouteStatus();
                }
            }
        }

        private void BtnWritInstall_Click(object sender, EventArgs e)
        {
            if (writRouteBusy) return;
            string wowDir = GetSelectedWritWowDir();
            if (string.IsNullOrWhiteSpace(wowDir) || !Directory.Exists(Path.Combine(wowDir, "Interface"))) return;

            try
            {
                int files = WritRouteAddonEngine.InstallOrUpdateBundledAddon(wowDir, true);
                RefreshWritRouteStatus();
                MessageBox.Show(this,
                    string.Format("Аддон «Маршрут торговцев» v{0} установлен ({1} файлов) и включён в AddOns.txt!\n\nКоманда в игре: /owr\nЕсли игра уже запущена, пропишите /reload.",
                        WritRouteAddonEngine.BundledVersion, files),
                    "Установка завершена", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка установки аддона:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnWritUninstall_Click(object sender, EventArgs e)
        {
            if (writRouteBusy) return;
            string wowDir = GetSelectedWritWowDir();
            if (MessageBox.Show(this, "Удалить папку OrgrimmarWritRoute из Interface\\AddOns?",
                "Удаление аддона", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            try
            {
                WritRouteAddonEngine.UninstallAddon(wowDir);
                RefreshWritRouteStatus();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось удалить аддон:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ToggleWritAddonInWow(bool enable)
        {
            if (writRouteBusy || lastWritStatus == null) return;
            string wowDir = GetSelectedWritWowDir();
            int idx = cmbWritChar.SelectedIndex;
            string specificPath = (idx > 0 && (idx - 1) < lastWritStatus.Characters.Count)
                ? lastWritStatus.Characters[idx - 1].AddOnsTxtPath
                : null;

            try
            {
                int updated = WritRouteAddonEngine.SetAddonEnabled(wowDir, WritRouteAddonEngine.AddonFolderName, enable, specificPath);
                RefreshWritRouteStatus();
                MessageBox.Show(this,
                    string.Format("Аддон {0} в {1} файл(ах) AddOns.txt.\n\nЧтобы WoW подхватил изменение, перезайдите на экран выбора персонажей (или выйдите и запустите игру).",
                        enable ? "ВКЛЮЧЁН" : "ВЫКЛЮЧЕН", updated),
                    enable ? "Аддон включён" : "Аддон выключен",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось обновить AddOns.txt:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnAucInstall_Click(object sender, EventArgs e)
        {
            if (writRouteBusy) return;
            string wowDir = GetSelectedWritWowDir();
            if (string.IsNullOrWhiteSpace(wowDir) || !Directory.Exists(Path.Combine(wowDir, "Interface"))) return;

            writRouteBusy = true;
            btnAucInstall.Enabled = false;
            btnWritInstall.Enabled = false;
            btnWritUninstall.Enabled = false;
            pbWritAuc.Value = 0;
            lblAucStatus.ForeColor = ColGold;
            lblAucStatus.Text = "Подключение к GitHub...";

            if (writAucCts != null) writAucCts.Dispose();
            writAucCts = new CancellationTokenSource();

            try
            {
                int count = await WritRouteAddonEngine.DownloadAndInstallAuctionatorAsync(wowDir, writAucCts.Token,
                    delegate(int pct, string msg)
                    {
                        if (this.IsDisposed) return;
                        this.BeginInvoke((Action)delegate
                        {
                            if (this.IsDisposed) return;
                            pbWritAuc.Value = Math.Max(0, Math.Min(100, pct));
                            lblAucStatus.ForeColor = ColGold;
                            lblAucStatus.Text = msg;
                        });
                    });

                RefreshWritRouteStatus();
                MessageBox.Show(this,
                    string.Format("Auctionator успешно установлен ({0} файлов) и включён в AddOns.txt!\nВведите /reload в игре.", count),
                    "Auctionator установлен", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                lblAucStatus.ForeColor = ColErr;
                lblAucStatus.Text = "Ошибка загрузки: " + ex.Message;
                MessageBox.Show(this, "Не удалось установить Auctionator:\n" + ex.Message, "Ошибка загрузки", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                writRouteBusy = false;
                if (!this.IsDisposed) RefreshWritRouteStatus();
            }
        }

        private void UpdateClickerToggleButtonVisual()
        {
            string hk = cmbClickHotkey.Text;
            string hkSuffix = string.IsNullOrEmpty(hk) || hk == "Выкл" ? string.Empty : (" (" + hk + ")");
            if (clickIsRunning)
            {
                btnClickToggle.ButtonStyle = WowButtonStyle.Danger;
                btnClickToggle.Text = "■ СТОП" + hkSuffix;
            }
            else
            {
                btnClickToggle.ButtonStyle = WowButtonStyle.Emerald;
                btnClickToggle.Text = "▶ СТАРТ" + hkSuffix;
            }
            if (trayClickerMenuItem != null)
            {
                trayClickerMenuItem.Text = clickIsRunning ? ("Остановить кликер" + hkSuffix) : ("Запустить кликер" + hkSuffix);
            }
        }

        private void UpdateClickerStatsLabel()
        {
            long cnt = Interlocked.Read(ref clickCount);
            string ts = (clickLastTime == DateTime.MinValue) ? "—" : clickLastTime.ToString("HH:mm:ss");
            lblClickStats.Text = string.Format("Отправлено нажатий: {0}  |  Последнее: {1}", cnt, ts);
            UpdateClickerHomeAndHeaderBadges();
        }

        private void UpdateClickerHomeAndHeaderBadges()
        {
            if (this.IsDisposed) return;

            bool changedVis = (lblHeaderClickerPill.Visible != clickIsRunning);
            lblHeaderClickerPill.Visible = clickIsRunning;
            if (clickIsRunning)
            {
                string hk = cmbClickHotkey != null ? cmbClickHotkey.Text : "F8";
                lblHeaderClickerPill.Text = (hk != "Выкл" && !string.IsNullOrEmpty(hk))
                    ? string.Format("● Кликер ({0})", hk)
                    : "● Кликер активен";
            }
            if (changedVis) UpdateHeaderLayout();

            if (lblHomeClickerState != null)
            {
                if (clickIsRunning)
                {
                    lblHomeClickerState.ForeColor = ColGood;
                    lblHomeClickerState.Text = string.Format("● Работает в фоне  •  Нажатий: {0}", Interlocked.Read(ref clickCount));
                }
                else
                {
                    string hk = cmbClickHotkey != null ? cmbClickHotkey.Text : "F8";
                    lblHomeClickerState.ForeColor = ColText;
                    lblHomeClickerState.Text = string.Format("Остановлен  •  Клавиша: {0}", hk);
                }
            }
        }

        // ==================== SETTINGS PERSISTENCE & SHARED HELPERS ====================
        private void LoadSettingsAndApply()
        {
            userSettings = SettingsStore.Load(null);
            settingsLoaded = true;

            if (!string.IsNullOrEmpty(userSettings.LastWowDir) && string.IsNullOrEmpty(cachedWowDir) && Directory.Exists(userSettings.LastWowDir))
            {
                cachedWowDir = userSettings.LastWowDir;
            }

            if (nudClickInterval != null) nudClickInterval.Value = userSettings.ClickerIntervalMs;
            if (nudClickJitter != null) nudClickJitter.Value = userSettings.ClickerJitterMs;
            if (nudClickHold != null) nudClickHold.Value = userSettings.ClickerHoldMs;
            if (cmbClickHotkey != null) SelectComboItem(cmbClickHotkey, userSettings.ClickerHotkey);
            if (chkClickSendChar != null) chkClickSendChar.Checked = userSettings.ClickerSendChar;
            if (chkClickTopMost != null) chkClickTopMost.Checked = userSettings.ClickerTopMost;
            if (chkClickTray != null) chkClickTray.Checked = userSettings.ClickerMinimizeToTray;

            if (cmbMacroLocale != null && userSettings.MacroRankLocaleIndex >= 0 && userSettings.MacroRankLocaleIndex < cmbMacroLocale.Items.Count)
            {
                cmbMacroLocale.SelectedIndex = userSettings.MacroRankLocaleIndex;
            }
            UpdateClickerToggleButtonVisual();
        }

        private void SaveCurrentSettings()
        {
            if (!settingsLoaded) return;
            try
            {
                if (!string.IsNullOrEmpty(cachedWowDir)) userSettings.LastWowDir = cachedWowDir;
                if (!string.IsNullOrEmpty(currentAddOnsDir)) userSettings.LastAddOnsDir = currentAddOnsDir;

                if (nudClickInterval != null) userSettings.ClickerIntervalMs = (int)nudClickInterval.Value;
                if (nudClickJitter != null) userSettings.ClickerJitterMs = (int)nudClickJitter.Value;
                if (nudClickHold != null) userSettings.ClickerHoldMs = (int)nudClickHold.Value;
                if (cmbClickHotkey != null) userSettings.ClickerHotkey = cmbClickHotkey.Text;
                if (chkClickSendChar != null) userSettings.ClickerSendChar = chkClickSendChar.Checked;
                if (chkClickTopMost != null) userSettings.ClickerTopMost = chkClickTopMost.Checked;
                if (chkClickTray != null) userSettings.ClickerMinimizeToTray = chkClickTray.Checked;

                if (cmbMacroLocale != null) userSettings.MacroRankLocaleIndex = cmbMacroLocale.SelectedIndex;

                SettingsStore.Save(userSettings, null);
            }
            catch { }
        }

        private WowPanel CreateCard(int x, int y, int w, int h, bool drawOrnaments, Color accentColor)
        {
            return new WowPanel
            {
                UseCardFrame = true,
                DrawCornerOrnaments = drawOrnaments,
                DrawAccentBar = false,
                AccentColor = accentColor,
                TopColor = WowPalette.CardTop,
                BottomColor = WowPalette.CardBot,
                DpiScale = dpiScale,
                Location = new Point(x, y),
                Size = new Size(w, h)
            };
        }

        private WowButton CreateButton(string text, int x, int y, int w, int h, WowButtonStyle style)
        {
            return new WowButton
            {
                Text = text,
                ButtonStyle = style,
                Location = new Point(x, y),
                Size = new Size(w, h)
            };
        }

        private async void OnFormShown(object sender, EventArgs e)
        {
            await Task.Run(delegate { }); // yield once so window paints immediately
            if (this.IsDisposed) return;

            LoadSettingsAndApply();

            if (!string.IsNullOrEmpty(justUpdatedTag))
            {
                lblVersion.ForeColor = ColGood;
                lblVersion.Text = string.Format("v{0}  •  Обновлено до {1}!", AppUpdater.CurrentVersion, justUpdatedTag);
            }

            if (activeView != AppView.Home)
            {
                InitializeActiveViewAsync();
            }

            RefreshHomeWritBannerStatusAsync();

            await CheckForAppUpdatesAsync(true);
        }

        private async Task CheckForAppUpdatesAsync(bool silent)
        {
            if (!silent)
            {
                btnUpdate.Enabled = false;
                lblVersion.ForeColor = ColMuted;
                lblVersion.Text = string.Format("v{0}  •  проверка GitHub...", AppUpdater.CurrentVersion);
            }

            AppUpdateInfo info = await AppUpdater.CheckLatestReleaseAsync();
            if (this.IsDisposed) return;

            latestAppUpdate = info;
            if (!silent) btnUpdate.Enabled = true;

            if (!info.CheckSucceeded)
            {
                lblVersion.ForeColor = ColMuted;
                lblVersion.Text = string.Format("v{0}  •  офлайн / нет релиза", AppUpdater.CurrentVersion);
                if (!silent)
                {
                    MessageBox.Show(this, "Не удалось проверить обновления на GitHub:\n" + info.ErrorMessage,
                        "Проверка обновлений", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return;
            }

            if (info.IsUpdateAvailable)
            {
                lblVersion.ForeColor = ColGood;
                lblVersion.Text = string.Format("v{0}  •  Доступно обновление {1}!", AppUpdater.CurrentVersion, info.TagName);
                btnUpdate.ButtonStyle = WowButtonStyle.Emerald;
                btnUpdate.Text = string.Format("Обновить до {0}", info.TagName);

                if (silent && !autoUpdateAttempted && !isAppUpdating && !isIconBusy && !fontsApplying)
                {
                    bool alreadyUpdatedHere = !string.IsNullOrEmpty(justUpdatedTag) &&
                        AppUpdater.ParseTagVersion(justUpdatedTag) >= AppUpdater.ParseTagVersion(info.TagName);
                    if (!alreadyUpdatedHere)
                    {
                        autoUpdateAttempted = true;
                        await RunAppUpdateAsync(info, true);
                    }
                }
            }
            else
            {
                lblVersion.ForeColor = ColMuted;
                lblVersion.Text = string.Format("v{0}  •  актуальная версия ({1})", AppUpdater.CurrentVersion, info.TagName);
                btnUpdate.ButtonStyle = WowButtonStyle.DarkIron;
                btnUpdate.Text = "Проверить обновления";
                if (!silent)
                {
                    MessageBox.Show(this, string.Format("У вас уже установлена последняя версия ({0}).", info.TagName),
                        "Обновления не требуются", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private async void BtnUpdate_Click(object sender, EventArgs e)
        {
            if (isAppUpdating || isIconBusy) return;

            if (latestAppUpdate == null || !latestAppUpdate.CheckSucceeded || !latestAppUpdate.IsUpdateAvailable)
            {
                await CheckForAppUpdatesAsync(false);
                if (latestAppUpdate == null || !latestAppUpdate.IsUpdateAvailable) return;
            }

            await RunAppUpdateAsync(latestAppUpdate, false);
        }

        private async Task RunAppUpdateAsync(AppUpdateInfo info, bool automatic)
        {
            if (info == null || !info.IsUpdateAvailable || isAppUpdating || isIconBusy || fontsApplying) return;

            isAppUpdating = true;
            btnUpdate.Enabled = false;
            btnUpdate.Text = "Обновление...";
            lblVersion.ForeColor = ColGold;
            lblVersion.Text = string.Format("{0} {1}...",
                automatic ? "Автообновление до" : "Обновление до", info.TagName);

            if (updateCts != null) updateCts.Dispose();
            updateCts = new CancellationTokenSource();

            try
            {
                await AppUpdater.DownloadAndApplyUpdateAsync(info, Application.ExecutablePath, updateCts.Token,
                    delegate(int pct, string msg)
                    {
                        if (this.IsDisposed) return;
                        this.BeginInvoke((Action)delegate
                        {
                            if (this.IsDisposed) return;
                            lblVersion.ForeColor = ColGold;
                            lblVersion.Text = msg;
                        });
                    });

                isAppUpdating = false;
                SaveCurrentSettings();
                StopClicker();
                DisposePreviewFont();
                WowIconCache.ClearAndDispose();
                if (trayIcon != null) { trayIcon.Visible = false; trayIcon.Dispose(); trayIcon = null; }
                Application.Exit();
                Environment.Exit(0);
            }
            catch (Exception ex)
            {
                isAppUpdating = false;
                if (!this.IsDisposed)
                {
                    btnUpdate.Enabled = true;
                    btnUpdate.ButtonStyle = WowButtonStyle.Emerald;
                    btnUpdate.Text = string.Format("Обновить до {0}", info.TagName);
                    lblVersion.ForeColor = ColErr;
                    lblVersion.Text = "Ошибка автообновления: " + ex.Message;
                    if (!automatic)
                    {
                        MessageBox.Show(this, "Не удалось установить обновление:\n" + ex.Message, "Ошибка обновления", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (isIconBusy || isAppUpdating)
            {
                DialogResult res = MessageBox.Show(this,
                    "Идёт скачивание или обновление. Прервать операцию и выйти?",
                    "Подтверждение выхода", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (res != DialogResult.Yes) { e.Cancel = true; return; }
                if (iconCts != null) iconCts.Cancel();
                if (updateCts != null) updateCts.Cancel();
            }

            SaveCurrentSettings();
            StopClicker();
            DisposePreviewFont();
            WowIconCache.ClearAndDispose();
            if (clickStatusTimer != null) clickStatusTimer.Stop();
            if (clickCaptureTimer != null) clickCaptureTimer.Stop();
            if (clickHotkeyTimer != null) clickHotkeyTimer.Stop();
            if (clickStopEvent != null) { try { clickStopEvent.Dispose(); } catch { } }
            if (trayIcon != null) { trayIcon.Visible = false; trayIcon.Dispose(); }
        }
    }
}
