using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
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
        private readonly string initialPathArg;
        private readonly string initialAddOnsArg;
        private readonly string justUpdatedTag;

        private List<string> cachedClients;
        private string cachedWowDir;
        private bool suppressClientSelectionChanged;

        // Header
        private WowButton btnBack;
        private Label lblBrand;
        private Label lblVersion;
        private Label lblHeaderClickerPill;
        private WowButton btnGithub;
        private WowButton btnUpdate;

        // Views container
        private Panel pnlBody;
        private WowPanel pnlHome;
        private Panel pnlViewAddons;
        private Panel pnlViewFonts;
        private Panel pnlViewMacros;
        private Panel pnlViewIcons;
        private Panel pnlViewClicker;
        private Label lblHomeClickerState;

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

        // View 2: Font / Cyrillic Fixer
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
        private WowButton btnFontSelectAll;
        private WowButton btnFontSelectNone;
        private Label lblFontSelectedCount;
        private WowButton btnFontApply;
        private WowButton btnFontRollback;
        private Label lblFontBottom;
        private string currentFontAddOnsDir;
        private List<AddonFontReport> fontReports = new List<AddonFontReport>();
        private bool suppressFontCheckEvent;

        // View 2b: Macro Calculator
        private RadioButton rbMacroMouseover;
        private RadioButton rbMacroModifier;
        private RadioButton rbMacroCombo;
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
        private TextBox txtMacroOutput;
        private Label lblMacroLength;
        private Label lblMacroCopyStatus;
        private bool suppressMacroUpdate;

        // View 3: HD Icons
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

        // View 4: Background Enter Clicker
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

        // App auto-update state
        private AppUpdateInfo latestAppUpdate;
        private bool isAppUpdating;
        private CancellationTokenSource updateCts;

        private int S(int px)
        {
            return (int)Math.Ceiling(px * dpiScale);
        }

        public MainForm(string initialPath, string initialAddOnsDir, AppView initialView, string justUpdatedTag)
        {
            // Strictly ZERO disk/registry/process I/O in constructor for instant window open
            this.initialPathArg = initialPath;
            this.initialAddOnsArg = initialAddOnsDir;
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
                if (exeIcon != null) this.Icon = exeIcon;
            }
            catch { }

            NavigateTo(initialView, false);

            this.Shown += OnFormShown;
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
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;

            pad = S(18);
            totalW = S(1060);
            innerW = totalW - pad * 2;
            headerH = S(60);
            bodyH = S(616);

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

            btnBack = CreateButton("← В меню", pad, S(13), S(106), S(34), WowButtonStyle.DarkIron);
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
                Size = new Size(S(216), S(36)),
                Cursor = Cursors.Hand
            };
            lblBrand.Click += delegate { if (activeView != AppView.Home) NavigateTo(AppView.Home, true); };
            pnlHeader.Controls.Add(lblBrand);

            lblVersion = new Label
            {
                Text = string.Format("v{0}  •  проверка GitHub...", AppUpdater.CurrentVersion),
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(pad + S(222), S(15)),
                Size = new Size(S(380), S(30))
            };
            pnlHeader.Controls.Add(lblVersion);

            lblHeaderClickerPill = new Label
            {
                Text = "● Кликер активен",
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                ForeColor = ColGood,
                BackColor = Color.FromArgb(24, 58, 42),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(totalW - pad - S(480), S(15)),
                Size = new Size(S(156), S(30)),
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

            btnGithub = CreateButton("GitHub", totalW - pad - S(316), S(13), S(88), S(34), WowButtonStyle.DarkIron);
            btnGithub.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo(AppUpdater.RepoUrl) { UseShellExecute = true }); }
                catch { }
            };
            pnlHeader.Controls.Add(btnGithub);

            btnUpdate = CreateButton("Проверить обновления", totalW - pad - S(220), S(13), S(220), S(34), WowButtonStyle.DarkIron);
            btnUpdate.Font = new Font("Segoe UI", 9.1f, FontStyle.Bold);
            btnUpdate.Click += BtnUpdate_Click;
            pnlHeader.Controls.Add(btnUpdate);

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
            pnlViewIcons = new Panel { BackColor = ColBg, Dock = DockStyle.Fill, Visible = false };
            pnlViewClicker = new Panel { BackColor = ColBg, Dock = DockStyle.Fill, Visible = false };

            pnlBody.Controls.Add(pnlHome);
            pnlBody.Controls.Add(pnlViewAddons);
            pnlBody.Controls.Add(pnlViewFonts);
            pnlBody.Controls.Add(pnlViewMacros);
            pnlBody.Controls.Add(pnlViewIcons);
            pnlBody.Controls.Add(pnlViewClicker);

            BuildHomeView();
            BuildCleanerView();
            BuildFontsView();
            BuildMacrosView();
            BuildIconsView();
            BuildClickerView();

            this.ClientSize = new Size(totalW, headerH + bodyH);
            this.ResumeLayout(false);
        }

        private void UpdateHeaderLayout()
        {
            bool onHome = (activeView == AppView.Home);
            btnBack.Visible = !onHome;
            int brandX = onHome ? pad : (pad + S(116));
            int brandW = S(214);
            lblBrand.Location = new Point(brandX, S(12));
            lblBrand.Size = new Size(brandW, S(36));

            int verX = brandX + brandW + S(8);
            int rightLimit = lblHeaderClickerPill.Visible
                ? lblHeaderClickerPill.Left - S(10)
                : btnGithub.Left - S(10);
            lblVersion.Location = new Point(verX, S(15));
            lblVersion.Size = new Size(Math.Max(S(130), rightLimit - verX), S(30));

            if (onHome)
            {
                this.Text = "Близкие Тралла — Набор утилит для WoW Forever";
            }
            else if (activeView == AppView.Addons)
            {
                this.Text = "Близкие Тралла — Очистка аддонов";
            }
            else if (activeView == AppView.Fonts)
            {
                this.Text = "Близкие Тралла — Фикс кириллицы и шрифтов";
            }
            else if (activeView == AppView.Macros)
            {
                this.Text = "Близкие Тралла — Калькулятор макросов";
            }
            else if (activeView == AppView.Icons)
            {
                this.Text = "Близкие Тралла — HD-иконки (256x256)";
            }
            else if (activeView == AppView.Clicker)
            {
                this.Text = "Близкие Тралла — Фоновый Enter-кликер";
            }
        }

        private void NavigateTo(AppView view, bool triggerLazyInit)
        {
            activeView = view;
            pnlHome.Visible = (view == AppView.Home);
            pnlViewAddons.Visible = (view == AppView.Addons);
            pnlViewFonts.Visible = (view == AppView.Fonts);
            pnlViewMacros.Visible = (view == AppView.Macros);
            pnlViewIcons.Visible = (view == AppView.Icons);
            pnlViewClicker.Visible = (view == AppView.Clicker);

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
                EnsureFontsInitializedAsync();
            }
            else if (activeView == AppView.Icons)
            {
                EnsureIconsInitializedAsync();
            }
            else if (activeView == AppView.Clicker)
            {
                EnsureClickerInitializedAsync();
            }
        }

        // ==================== HOME HUB ====================
        private void BuildHomeView()
        {
            var lblHero = new Label
            {
                Text = "<Близкие Тралла>",
                Font = new Font("Georgia", 23f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(pad, S(16)),
                Size = new Size(innerW, S(44))
            };
            pnlHome.Controls.Add(lblHero);

            var lblSubHero = new Label
            {
                Text = "Гильдейский лаунчер утилит для World of Warcraft Forever — выберите раздел",
                Font = new Font("Segoe UI", 10f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(pad, S(62)),
                Size = new Size(innerW, S(24))
            };
            pnlHome.Controls.Add(lblSubHero);

            int gapX = S(20);
            int gapY = S(18);
            int topCardW = S(328); // 3 * 328 + 2 * 20 = 1024 = innerW
            int botCardW = S(502); // 2 * 502 + 20 = 1024 = innerW
            int cardH = S(222);
            int startX = pad;
            int row1Y = S(98);
            int row2Y = row1Y + cardH + gapY;

            // Row 1 (3 cards): Addon Cleaner, Cyrillic Fixer, Macro Calculator
            Panel c1 = CreateLauncherCard(
                startX, row1Y, topCardW, cardH,
                WowPalette.HordeCrimson, WowIconKind.AddonsShield,
                "АДДОНЫ", "Очистка аддонов",
                "Поиск дублей (-main), конфликтов по хукам и /командам, схожих функций и лишних локалей.",
                "• Бэкап и откат в 1 клик",
                "Открыть очистку →", WowButtonStyle.HordeCrimson,
                delegate { NavigateTo(AppView.Addons, true); },
                null);
            pnlHome.Controls.Add(c1);

            Panel c2 = CreateLauncherCard(
                startX + topCardW + gapX, row1Y, topCardW, cardH,
                WowPalette.ArcaneViolet, WowIconKind.CyrillicRune,
                "ШРИФТЫ • □□□", "Фикс кириллицы",
                "Находит шрифты без русских букв (cmap) и ссылки FRIZQT__/MORPHEUS во всех аддонах.",
                "• ARIALN и точечный откат",
                "Открыть фикс шрифтов →", WowButtonStyle.Arcane,
                delegate { NavigateTo(AppView.Fonts, true); },
                null);
            pnlHome.Controls.Add(c2);

            Panel c3 = CreateLauncherCard(
                startX + (topCardW + gapX) * 2, row1Y, topCardW, cardH,
                WowPalette.AmberGold, WowIconKind.MacroScroll,
                "МАКРОСЫ", "Калькулятор макросов",
                "Генератор под @mouseover, [mod:shift] (разные уровни) и комбо маусовер+мод для хилов.",
                "• Примеры + копирование",
                "Открыть калькулятор →", WowButtonStyle.AmberGold,
                delegate { NavigateTo(AppView.Macros, true); },
                null);
            pnlHome.Controls.Add(c3);

            // Row 2 (2 cards): HD Icons, Background Enter Clicker
            Panel c4 = CreateLauncherCard(
                startX, row2Y, botCardW, cardH,
                WowPalette.SapphireTeal, WowIconKind.HdCrystal,
                "ГРАФИКА 256×256", "HD-иконки Forever",
                "Скачивает и устанавливает чёткие иконки 256×256 вместо стандартных 64×64 из официального релиза forever-icons.",
                "• Чёрная или оригинальная рамка  • Автонастройка Config.wtf",
                "Открыть установщик иконок →", WowButtonStyle.Teal,
                delegate { NavigateTo(AppView.Icons, true); },
                null);
            pnlHome.Controls.Add(c4);

            Panel c5 = CreateLauncherCard(
                startX + botCardW + gapX, row2Y, botCardW, cardH,
                WowPalette.FelEmerald, WowIconKind.ClickerKey,
                "АВТОМАТИЗАЦИЯ", "Фоновый Enter-кликер",
                "Отправляет Enter прямо в окно WoW через PostMessageW — работает в фоне (Alt-Tab), не мешая браузеру и другим окнам.",
                "Остановлен  •  Горячая клавиша: F8",
                "Открыть кликер →", WowButtonStyle.Emerald,
                delegate { NavigateTo(AppView.Clicker, true); },
                delegate(Label metaLbl) { lblHomeClickerState = metaLbl; });
            pnlHome.Controls.Add(c5);

            var lblHomeFoot = new Label
            {
                Text = string.Format("Гильдия <Близкие Тралла>   •   v{0}   •   Мгновенный запуск   •   Резервное копирование перед любыми правками", AppUpdater.CurrentVersion),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = WowPalette.GoldMuted,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(pad, row2Y + cardH + S(16)),
                Size = new Size(innerW, S(24))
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

            bool compact = (w <= S(360));
            int slotPx = compact ? S(46) : S(54);
            int padCard = compact ? S(14) : S(18);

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
                Font = new Font("Georgia", compact ? 10.6f : 12.2f, FontStyle.Bold),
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
                Font = new Font("Segoe UI", compact ? 8.7f : 9f, FontStyle.Regular),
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
                Font = new Font("Segoe UI", compact ? 8.5f : 8.8f, FontStyle.Regular),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(padCard, S(134)),
                Size = new Size(w - padCard * 2, S(22)),
                Cursor = Cursors.Hand
            };
            card.Controls.Add(lblMeta);
            if (captureMetaLabel != null) captureMetaLabel(lblMeta);

            WowButton btn = CreateButton(buttonText, padCard, h - S(52), w - padCard * 2, S(36), buttonStyle);
            btn.Font = new Font("Segoe UI", compact ? 9.2f : 9.6f, FontStyle.Bold);
            btn.Click += delegate { onOpen(); };
            card.Controls.Add(btn);

            EventHandler enterH = delegate
            {
                if (!card.IsHovered)
                {
                    card.IsHovered = true;
                    card.Invalidate();
                }
            };
            EventHandler leaveH = delegate
            {
                Point pt = card.PointToClient(Cursor.Position);
                if (card.ClientRectangle.Contains(pt)) return;
                if (card.IsHovered)
                {
                    card.IsHovered = false;
                    card.Invalidate();
                }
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
                for (int i = 0; i < detected.Count; i++)
                {
                    cmbClients.Items.Add(detected[i]);
                }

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
                catch (Exception ex)
                {
                    scanErr = ex;
                }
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
            for (int i = 0; i < allGroups.Count; i++)
            {
                lstGroups.Items.Add(allGroups[i]);
            }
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
            if (selectedGroup == null)
            {
                pnlCards.ResumeLayout();
                return;
            }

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

            var lblName = new Label
            {
                Text = string.Format("{0}  ({1})", addon.FolderName, addon.Title),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(122), S(10)),
                Size = new Size(width - S(308), S(24))
            };
            card.Controls.Add(lblName);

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

            var lblMeta = new Label
            {
                Text = string.Format("{0}{1}  |  Lua: {2}{3}", verStr, sizeStr, addon.LuaFileCount, childStr),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(40)),
                Size = new Size(width - S(28), S(20))
            };
            card.Controls.Add(lblMeta);

            var lblNotes = new Label
            {
                Text = !string.IsNullOrEmpty(addon.Notes) ? addon.Notes : "(В .toc нет описания)",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(62)),
                Size = new Size(width - S(28), S(36))
            };
            card.Controls.Add(lblNotes);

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

            var lblTech = new Label
            {
                Text = techParts.Count > 0 ? string.Join("  |  ", techParts.ToArray()) : "Отдельные хуки/команды не найдены",
                Font = new Font("Segoe UI", 8.3f, FontStyle.Regular),
                ForeColor = (addon.MissingDeps.Count > 0 || addon.IsObsoleteStub) ? Color.FromArgb(245, 130, 138) : ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(102)),
                Size = new Size(width - S(28), S(36))
            };
            card.Controls.Add(lblTech);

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

            string actionVerb = useBackup
                ? "Перенести в резервную копию (_AddOnsBackup)"
                : "БЕЗВОЗВРАТНО УДАЛИТЬ";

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
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    await ScanCurrentDirectoryAsync();
                }
            }
        }

        // ==================== VIEW 2: FONT & CYRILLIC FIXER ====================
        private void BuildFontsView()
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
            pnlViewFonts.Controls.Add(lblClient);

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
            pnlViewFonts.Controls.Add(cmbFontClients);

            btnFontBrowse = CreateButton("Обзор...", pad + innerW - S(236), y, S(108), S(32), WowButtonStyle.DarkIron);
            btnFontBrowse.Click += BtnFontBrowse_Click;
            pnlViewFonts.Controls.Add(btnFontBrowse);

            btnFontScan = CreateButton("Сканировать", pad + innerW - S(120), y, S(120), S(32), WowButtonStyle.Teal);
            btnFontScan.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnFontScan.Click += async delegate { await ScanFontsDirectoryAsync(); };
            pnlViewFonts.Controls.Add(btnFontScan);
            y += S(38);

            lblFontSummary = new Label
            {
                Text = "Поиск аддонов с латинскими шрифтами (причина квадратиков □□□)...",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(pad, y),
                Size = new Size(innerW, S(24))
            };
            pnlViewFonts.Controls.Add(lblFontSummary);
            y += S(28);

            int leftW = S(614);
            int rightX = pad + leftW + S(16);
            int rightW = innerW - leftW - S(16);
            int splitH = S(478);

            btnFontSelectAll = CreateButton("Отметить все", pad, y, S(132), S(28), WowButtonStyle.DarkIron);
            btnFontSelectAll.Click += delegate { SetAllFontChecks(true); };
            pnlViewFonts.Controls.Add(btnFontSelectAll);

            btnFontSelectNone = CreateButton("Снять все", pad + S(140), y, S(116), S(28), WowButtonStyle.DarkIron);
            btnFontSelectNone.Click += delegate { SetAllFontChecks(false); };
            pnlViewFonts.Controls.Add(btnFontSelectNone);

            lblFontSelectedCount = new Label
            {
                Text = "Выбрано: 0",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = ColGold,
                TextAlign = ContentAlignment.MiddleRight,
                Location = new Point(pad + S(264), y),
                Size = new Size(leftW - S(264), S(28))
            };
            pnlViewFonts.Controls.Add(lblFontSelectedCount);

            clbFontAddons = new CheckedListBox
            {
                BackColor = ColCard,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                CheckOnClick = true,
                Location = new Point(pad, y + S(34)),
                Size = new Size(leftW, S(296))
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
            pnlViewFonts.Controls.Add(clbFontAddons);
            Win32.EnableDarkScrollBar(clbFontAddons.Handle);

            var lblDetCap = new Label
            {
                Text = "Детали выбранного аддона (найденные файлы и пути):",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                ForeColor = ColMuted,
                Location = new Point(pad, y + S(336)),
                Size = new Size(leftW, S(20))
            };
            pnlViewFonts.Controls.Add(lblDetCap);

            txtFontDetails = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = ColCard,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 8.8f, FontStyle.Regular),
                Location = new Point(pad, y + S(358)),
                Size = new Size(leftW, splitH - S(358))
            };
            pnlViewFonts.Controls.Add(txtFontDetails);

            WowPanel pnlFontOpts = CreateCard(rightX, y, rightW, splitH, true, WowPalette.ArcaneViolet);
            int rw = rightW - S(32);
            int ry = S(16);

            var lblOptHead = new Label
            {
                Text = "Параметры исправления",
                Font = new Font("Georgia", 11.2f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(26))
            };
            pnlFontOpts.Controls.Add(lblOptHead);
            ry += S(34);

            var lblTargetCap = new Label
            {
                Text = "Шрифт замены (кириллица):",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(22))
            };
            pnlFontOpts.Controls.Add(lblTargetCap);
            ry += S(26);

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
            ry += S(40);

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
            ry += S(28);

            chkFontReplaceTtf = new CheckBox
            {
                Text = "Подменять .ttf без кириллицы (динамич. пути)",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(26))
            };
            pnlFontOpts.Controls.Add(chkFontReplaceTtf);
            ry += S(34);

            var lblExplain = new Label
            {
                Text = "Почему появляются квадратики □□□:\n" +
                       "Аддон использует шрифт без русских букв (FRIZQT__.TTF, MORPHEUS.TTF или встроенный TTF) — клиент рисует пустые рамки.\n\n" +
                       "Защита от поломки спейсинга:\n" +
                       "Перед правкой все оригиналы сохраняются в Interface\\_FontFixBackup_*. Если в одном аддоне разъехался текст, его можно откатить точечно одной кнопкой!",
                Font = new Font("Segoe UI", 8.6f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(186))
            };
            pnlFontOpts.Controls.Add(lblExplain);

            btnFontApply = CreateButton("Пофиксить выбранные", S(16), splitH - S(102), rw, S(40), WowButtonStyle.Emerald);
            btnFontApply.Font = new Font("Segoe UI", 9.8f, FontStyle.Bold);
            btnFontApply.Enabled = false;
            btnFontApply.Click += BtnFontApply_Click;
            pnlFontOpts.Controls.Add(btnFontApply);

            btnFontRollback = CreateButton("Откатить фикс (выбрать аддоны)...", S(16), splitH - S(52), rw, S(36), WowButtonStyle.DarkIron);
            btnFontRollback.Click += BtnFontRollback_Click;
            pnlFontOpts.Controls.Add(btnFontRollback);

            pnlViewFonts.Controls.Add(pnlFontOpts);

            lblFontBottom = new Label
            {
                Text = "После фикса или отката в запущенной игре достаточно прописать /reload в чате.",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(pad, y + splitH + S(10)),
                Size = new Size(innerW, S(22))
            };
            pnlViewFonts.Controls.Add(lblFontBottom);
        }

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
                for (int i = 0; i < detected.Count; i++)
                {
                    cmbFontClients.Items.Add(detected[i]);
                }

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
            lblFontSummary.Text = "Анализ шрифтов (TTF cmap + ссылки в Lua/XML)...";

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
                catch (Exception ex)
                {
                    scanErr = ex;
                }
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
                lblFontSummary.Text = string.Format(
                    "Найдено аддонов с потенциальными □□□: {0}  (ссылок в коде: {1}, шрифтов без кириллицы: {2})",
                    fontReports.Count, totalCode, totalTtf);
            }
            else
            {
                lblFontSummary.ForeColor = ColGood;
                lblFontSummary.Text = "Все установленные аддоны уже используют шрифты с поддержкой кириллицы!";
                txtFontDetails.Text = "Латинские системные шрифты (FRIZQT__.TTF, MORPHEUS.TTF, SKURRI.TTF) и .ttf без кириллицы не найдены.";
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
            btnFontApply.Text = count > 0
                ? string.Format("Пофиксить выбранные ({0} шт.)", count)
                : "Пофиксить выбранные";
            btnFontApply.Enabled = count > 0 && !fontsScanning && !fontsApplying;
        }

        private void UpdateFontDetailsBox()
        {
            int idx = clbFontAddons.SelectedIndex;
            if (idx < 0 || idx >= fontReports.Count)
            {
                txtFontDetails.Text = string.Empty;
                return;
            }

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
            if (rep.AffectedCodeFiles.Count > 0)
            {
                lines.Add("Файлы кода с латинскими шрифтами (.lua/.xml):");
                for (int i = 0; i < rep.AffectedCodeFiles.Count; i++)
                {
                    CodeFontIssue ci = rep.AffectedCodeFiles[i];
                    lines.Add(string.Format("  {0}  [+{1} путей: {2}]",
                        ci.RelativePath, ci.BuiltinHits + ci.CustomTtfHits,
                        string.Join(", ", ci.MatchedFontNames.ToArray())));
                }
            }
            txtFontDetails.Text = string.Join(Environment.NewLine, lines.ToArray());
        }

        private async void BtnFontApply_Click(object sender, EventArgs e)
        {
            if (fontsScanning || fontsApplying) return;
            List<AddonFontReport> selected = fontReports.Where(r => r.SelectedForFix).ToList();
            if (selected.Count == 0) return;

            if (!chkFontPatchCode.Checked && !chkFontReplaceTtf.Checked)
            {
                MessageBox.Show(this, "Включите хотя бы один способ исправления (код .lua/.xml или замену .ttf).", "Ничего не выбрано", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var opts = new FontFixOptions
            {
                TargetMode = (cmbFontTarget.SelectedIndex == 1) ? FontTargetMode.WowArialNarrow : FontTargetMode.WowCyrillicDefault,
                PatchLuaXml = chkFontPatchCode.Checked,
                ReplaceTtfBinaries = chkFontReplaceTtf.Checked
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
                    MessageBox.Show(this,
                        "Не найдено файлов, которые требуется изменить по выбранным опциям.",
                        "Изменений не требуется", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    lblFontBottom.ForeColor = ColGood;
                    lblFontBottom.Text = string.Format(
                        "Готово! Исправлено аддонов: {0} (файлов кода: {1}, TTF: {2}). Бэкап сохранён.",
                        res.FixedAddonsCount, res.PatchedCodeFilesCount, res.ReplacedTtfFilesCount);

                    MessageBox.Show(this,
                        string.Format("Фикс успешно применён!\n\nИсправлено аддонов: {0}\nПропатчено .lua/.xml: {1}\nЗаменено .ttf файлов: {2}{3}\n\nРезервная копия:\n{4}\n\nЕсли игра открыта — напишите /reload в чате.\nЕсли где-то поплыл спейсинг, нажмите «Откатить фикс...» и верните нужный аддон.",
                            res.FixedAddonsCount, res.PatchedCodeFilesCount, res.ReplacedTtfFilesCount,
                            !string.IsNullOrEmpty(res.ReplacementFontSource) ? (" (шрифт Windows: " + res.ReplacementFontSource + ")") : "",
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

        // ==================== VIEW 2B: MACRO CALCULATOR ====================
        private void BuildMacrosView()
        {
            int topY = S(16);
            int cardH = S(580);
            int leftW = S(556);
            int rightX = pad + leftW + S(16);
            int rightW = innerW - leftW - S(16);

            // Left Card: Builder Form
            WowPanel pnlBuild = CreateCard(pad, topY, leftW, cardH, true, WowPalette.AmberGold);
            int lw = leftW - S(32);
            int ly = S(14);

            var lblBuildCap = new Label
            {
                Text = "Конструктор макроса",
                Font = new Font("Georgia", 12f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(lw, S(28))
            };
            pnlBuild.Controls.Add(lblBuildCap);
            ly += S(34);

            var lblModeCap = new Label
            {
                Text = "Режим срабатывания:",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(lw, S(20))
            };
            pnlBuild.Controls.Add(lblModeCap);
            ly += S(24);

            rbMacroMouseover = new RadioButton
            {
                Text = "Маусовер (@mouseover)",
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(S(162), S(26))
            };
            pnlBuild.Controls.Add(rbMacroMouseover);

            rbMacroModifier = new RadioButton
            {
                Text = "Через мод (Shift/Alt)",
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(182), ly),
                Size = new Size(S(166), S(26))
            };
            pnlBuild.Controls.Add(rbMacroModifier);

            rbMacroCombo = new RadioButton
            {
                Text = "Маусовер + Мод (хилам)",
                Checked = true,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(350), ly),
                Size = new Size(S(190), S(26))
            };
            pnlBuild.Controls.Add(rbMacroCombo);
            ly += S(34);

            // Target & Rank Language row
            var lblTgtCap = new Label
            {
                Text = "На кого действует (цель):",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(S(284), S(20))
            };
            pnlBuild.Controls.Add(lblTgtCap);

            var lblLocCap = new Label
            {
                Text = "Язык уровней (рангов):",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(314), ly),
                Size = new Size(S(226), S(20))
            };
            pnlBuild.Controls.Add(lblLocCap);
            ly += S(22);

            cmbMacroTarget = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(S(16), ly),
                Size = new Size(S(284), S(30))
            };
            cmbMacroTarget.Items.Add("Союзник — хил / бафф (help)");
            cmbMacroTarget.Items.Add("Враг — урон / контроль (harm)");
            cmbMacroTarget.Items.Add("Любая цель (exists)");
            cmbMacroTarget.SelectedIndex = 0;
            pnlBuild.Controls.Add(cmbMacroTarget);

            cmbMacroLocale = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(S(314), ly),
                Size = new Size(S(226), S(30))
            };
            cmbMacroLocale.Items.Add("ruRU: (Уровень N)");
            cmbMacroLocale.Items.Add("enUS: (Rank N)");
            cmbMacroLocale.SelectedIndex = 0;
            pnlBuild.Controls.Add(cmbMacroLocale);
            ly += S(40);

            // Section 1: Base Spell
            var lblBaseHead = new Label
            {
                Text = "1. Обычное нажатие (без модификатора):",
                Font = new Font("Segoe UI", 9.4f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(lw, S(22))
            };
            pnlBuild.Controls.Add(lblBaseHead);
            ly += S(24);

            var lblBaseName = new Label
            {
                Text = "Название способности:",
                Font = new Font("Segoe UI", 8.4f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(S(366), S(18))
            };
            pnlBuild.Controls.Add(lblBaseName);

            var lblBaseRank = new Label
            {
                Text = "Уровень (пусто = макс.):",
                Font = new Font("Segoe UI", 8.4f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(392), ly),
                Size = new Size(S(148), S(18))
            };
            pnlBuild.Controls.Add(lblBaseRank);
            ly += S(20);

            txtMacroBaseSpell = new TextBox
            {
                Text = "Вспышка света",
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(16), ly),
                Size = new Size(S(366), S(28))
            };
            pnlBuild.Controls.Add(txtMacroBaseSpell);

            txtMacroBaseRank = new TextBox
            {
                Text = string.Empty,
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(392), ly),
                Size = new Size(S(148), S(28))
            };
            pnlBuild.Controls.Add(txtMacroBaseRank);
            ly += S(38);

            // Section 2: Modifier 1
            var lblMod1Head = new Label
            {
                Text = "2. С модификатором 1 (другой спелл или уровень):",
                Font = new Font("Segoe UI", 9.4f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(lw, S(22))
            };
            pnlBuild.Controls.Add(lblMod1Head);
            ly += S(24);

            pnlBuild.Controls.Add(new Label
            {
                Text = "Мод:",
                Font = new Font("Segoe UI", 8.4f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(S(98), S(18))
            });
            pnlBuild.Controls.Add(new Label
            {
                Text = "Способность (пусто = та же, но другой ур.):",
                Font = new Font("Segoe UI", 8.4f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(122), ly),
                Size = new Size(S(262), S(18))
            });
            pnlBuild.Controls.Add(new Label
            {
                Text = "Уровень:",
                Font = new Font("Segoe UI", 8.4f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(392), ly),
                Size = new Size(S(148), S(18))
            });
            ly += S(20);

            cmbMacroMod1Key = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(S(16), ly),
                Size = new Size(S(98), S(28))
            };
            cmbMacroMod1Key.Items.AddRange(new object[] { "Shift", "Alt", "Ctrl" });
            cmbMacroMod1Key.SelectedIndex = 0;
            pnlBuild.Controls.Add(cmbMacroMod1Key);

            txtMacroMod1Spell = new TextBox
            {
                Text = "Свет небес",
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(122), ly),
                Size = new Size(S(260), S(28))
            };
            pnlBuild.Controls.Add(txtMacroMod1Spell);

            txtMacroMod1Rank = new TextBox
            {
                Text = "1",
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(392), ly),
                Size = new Size(S(148), S(28))
            };
            pnlBuild.Controls.Add(txtMacroMod1Rank);
            ly += S(38);

            // Section 3: Modifier 2 (optional)
            var lblMod2Head = new Label
            {
                Text = "3. С модификатором 2 (необязательно):",
                Font = new Font("Segoe UI", 9.4f, FontStyle.Bold),
                ForeColor = WowPalette.GoldMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(lw, S(22))
            };
            pnlBuild.Controls.Add(lblMod2Head);
            ly += S(24);

            pnlBuild.Controls.Add(new Label
            {
                Text = "Мод 2:",
                Font = new Font("Segoe UI", 8.4f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(S(98), S(18))
            });
            pnlBuild.Controls.Add(new Label
            {
                Text = "Способность:",
                Font = new Font("Segoe UI", 8.4f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(122), ly),
                Size = new Size(S(262), S(18))
            });
            pnlBuild.Controls.Add(new Label
            {
                Text = "Уровень:",
                Font = new Font("Segoe UI", 8.4f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(392), ly),
                Size = new Size(S(148), S(18))
            });
            ly += S(20);

            cmbMacroMod2Key = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(S(16), ly),
                Size = new Size(S(98), S(28))
            };
            cmbMacroMod2Key.Items.AddRange(new object[] { "Нет", "Alt", "Ctrl", "Shift" });
            cmbMacroMod2Key.SelectedIndex = 0;
            pnlBuild.Controls.Add(cmbMacroMod2Key);

            txtMacroMod2Spell = new TextBox
            {
                Text = string.Empty,
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(122), ly),
                Size = new Size(S(260), S(28))
            };
            pnlBuild.Controls.Add(txtMacroMod2Spell);

            txtMacroMod2Rank = new TextBox
            {
                Text = string.Empty,
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(392), ly),
                Size = new Size(S(148), S(28))
            };
            pnlBuild.Controls.Add(txtMacroMod2Rank);
            ly += S(40);

            // Checkboxes
            chkMacroTooltip = new CheckBox
            {
                Text = "#showtooltip — автоматически показывать иконку и тултип способности",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(lw, S(24))
            };
            pnlBuild.Controls.Add(chkMacroTooltip);
            ly += S(26);

            chkMacroSelf = new CheckBox
            {
                Text = "На себя [@player], если никого нет под курсором и в цели (для союзных)",
                Checked = true,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(lw, S(24))
            };
            pnlBuild.Controls.Add(chkMacroSelf);
            ly += S(26);

            chkMacroStopCast = new CheckBox
            {
                Text = "/stopcasting — прерывать текущее заклинание (удобно для срочного диспела)",
                Checked = false,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(lw, S(24))
            };
            pnlBuild.Controls.Add(chkMacroStopCast);
            ly += S(26);

            chkMacroStartAttack = new CheckBox
            {
                Text = "/startattack — включать автоатаку (при цели «Враг»)",
                Checked = false,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ly),
                Size = new Size(lw, S(24))
            };
            pnlBuild.Controls.Add(chkMacroStartAttack);

            pnlViewMacros.Controls.Add(pnlBuild);

            // Right Card: Output + Presets
            WowPanel pnlOut = CreateCard(rightX, topY, rightW, cardH, true, WowPalette.GoldBright);
            int rw = rightW - S(32);
            int ry = S(14);

            var lblOutCap = new Label
            {
                Text = "Готовый макрос и пресеты",
                Font = new Font("Georgia", 12f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(28))
            };
            pnlOut.Controls.Add(lblOutCap);
            ry += S(34);

            var lblPreCap = new Label
            {
                Text = "Быстрые примеры (подставить в 1 клик):",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(20))
            };
            pnlOut.Controls.Add(lblPreCap);
            ry += S(24);

            int pBtnW = (rw - S(10)) / 2;
            int pBtnH = S(32);

            WowButton btnPreHealRank = CreateButton("Хил: макс / Shift ур.1", S(16), ry, pBtnW, pBtnH, WowButtonStyle.DarkIron);
            btnPreHealRank.Click += delegate
            {
                ApplyMacroPreset(MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp,
                    "Свет небес", "", "Shift", "", "1", "Нет", "", "", true, true, false, false);
            };
            pnlOut.Controls.Add(btnPreHealRank);

            WowButton btnPreTwoHeals = CreateButton("Вспышка + Shift Свет + Alt", S(16) + pBtnW + S(10), ry, pBtnW, pBtnH, WowButtonStyle.DarkIron);
            btnPreTwoHeals.Click += delegate
            {
                ApplyMacroPreset(MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp,
                    "Вспышка света", "", "Shift", "Свет небес", "", "Alt", "Очищение", "", true, true, false, false);
            };
            pnlOut.Controls.Add(btnPreTwoHeals);
            ry += S(38);

            WowButton btnPreDispel = CreateButton("Диспел маусовер + stopcast", S(16), ry, pBtnW, pBtnH, WowButtonStyle.DarkIron);
            btnPreDispel.Click += delegate
            {
                ApplyMacroPreset(MacroMode.MouseoverOnly, MacroTargetType.FriendlyHelp,
                    "Очищение", "", "Shift", "", "", "Нет", "", "", true, true, true, false);
            };
            pnlOut.Controls.Add(btnPreDispel);

            WowButton btnPreHarm = CreateButton("Враг по маусоверу (урон)", S(16) + pBtnW + S(10), ry, pBtnW, pBtnH, WowButtonStyle.DarkIron);
            btnPreHarm.Click += delegate
            {
                ApplyMacroPreset(MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm,
                    "Правосудие света", "", "Shift", "Молот правосудия", "", "Нет", "", "", true, false, false, true);
            };
            pnlOut.Controls.Add(btnPreHarm);
            ry += S(44);

            txtMacroOutput = new TextBox
            {
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 10f, FontStyle.Regular),
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(212))
            };
            pnlOut.Controls.Add(txtMacroOutput);
            ry += S(220);

            lblMacroLength = new Label
            {
                Text = "Длина: 0 / 255 символов",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                ForeColor = ColGood,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(24))
            };
            pnlOut.Controls.Add(lblMacroLength);
            ry += S(30);

            WowButton btnMacroCopy = CreateButton("Копировать макрос", S(16), ry, S(268), S(40), WowButtonStyle.Emerald);
            btnMacroCopy.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            btnMacroCopy.Click += delegate
            {
                string txt = txtMacroOutput.Text;
                if (string.IsNullOrWhiteSpace(txt))
                {
                    lblMacroCopyStatus.ForeColor = ColWarn;
                    lblMacroCopyStatus.Text = "Сначала введите название способности.";
                    return;
                }
                try
                {
                    Clipboard.SetText(txt);
                    lblMacroCopyStatus.ForeColor = ColGood;
                    lblMacroCopyStatus.Text = "Скопировано в буфер! В игре откройте /m и нажмите Ctrl+V.";
                }
                catch (Exception ex)
                {
                    lblMacroCopyStatus.ForeColor = ColErr;
                    lblMacroCopyStatus.Text = "Не удалось скопировать: " + ex.Message;
                }
            };
            pnlOut.Controls.Add(btnMacroCopy);

            WowButton btnMacroClear = CreateButton("Очистить", S(294), ry, rw - S(278), S(40), WowButtonStyle.DarkIron);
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
                    lblMacroCopyStatus.Text = string.Empty;
                }
                finally
                {
                    suppressMacroUpdate = false;
                }
                RebuildMacroOutput();
            };
            pnlOut.Controls.Add(btnMacroClear);
            ry += S(46);

            lblMacroCopyStatus = new Label
            {
                Text = string.Empty,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                ForeColor = ColGood,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(22))
            };
            pnlOut.Controls.Add(lblMacroCopyStatus);
            ry += S(26);

            var lblMacroTip = new Label
            {
                Text = "Как поставить в WoW:\n1. Введите /m в чате → «Новый» → выберите иконку «?».\n2. Вставьте текст (Ctrl+V), сохраните и перетащите на панель.",
                Font = new Font("Segoe UI", 8.4f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, cardH - ry - S(10))
            };
            pnlOut.Controls.Add(lblMacroTip);

            pnlViewMacros.Controls.Add(pnlOut);

            // Wire live rebuild events
            EventHandler rebuildHandler = delegate
            {
                if (!suppressMacroUpdate) RebuildMacroOutput();
            };
            rbMacroMouseover.CheckedChanged += rebuildHandler;
            rbMacroModifier.CheckedChanged += rebuildHandler;
            rbMacroCombo.CheckedChanged += rebuildHandler;
            cmbMacroTarget.SelectedIndexChanged += rebuildHandler;
            cmbMacroLocale.SelectedIndexChanged += rebuildHandler;
            txtMacroBaseSpell.TextChanged += rebuildHandler;
            txtMacroBaseRank.TextChanged += rebuildHandler;
            cmbMacroMod1Key.SelectedIndexChanged += rebuildHandler;
            txtMacroMod1Spell.TextChanged += rebuildHandler;
            txtMacroMod1Rank.TextChanged += rebuildHandler;
            cmbMacroMod2Key.SelectedIndexChanged += rebuildHandler;
            txtMacroMod2Spell.TextChanged += rebuildHandler;
            txtMacroMod2Rank.TextChanged += rebuildHandler;
            chkMacroTooltip.CheckedChanged += rebuildHandler;
            chkMacroSelf.CheckedChanged += rebuildHandler;
            chkMacroStopCast.CheckedChanged += rebuildHandler;
            chkMacroStartAttack.CheckedChanged += rebuildHandler;

            RebuildMacroOutput();
        }

        private void ApplyMacroPreset(
            MacroMode mode, MacroTargetType target,
            string baseSpell, string baseRank,
            string mod1Key, string mod1Spell, string mod1Rank,
            string mod2Key, string mod2Spell, string mod2Rank,
            bool tooltip, bool selfFallback, bool stopCast, bool startAttack)
        {
            suppressMacroUpdate = true;
            try
            {
                rbMacroMouseover.Checked = (mode == MacroMode.MouseoverOnly);
                rbMacroModifier.Checked = (mode == MacroMode.ModifierOnly);
                rbMacroCombo.Checked = (mode == MacroMode.MouseoverAndModifier);

                cmbMacroTarget.SelectedIndex = (target == MacroTargetType.EnemyHarm) ? 1 : (target == MacroTargetType.AnyExists ? 2 : 0);
                txtMacroBaseSpell.Text = baseSpell;
                txtMacroBaseRank.Text = baseRank;

                SelectComboItem(cmbMacroMod1Key, mod1Key);
                txtMacroMod1Spell.Text = mod1Spell;
                txtMacroMod1Rank.Text = mod1Rank;

                SelectComboItem(cmbMacroMod2Key, mod2Key);
                txtMacroMod2Spell.Text = mod2Spell;
                txtMacroMod2Rank.Text = mod2Rank;

                chkMacroTooltip.Checked = tooltip;
                chkMacroSelf.Checked = selfFallback;
                chkMacroStopCast.Checked = stopCast;
                chkMacroStartAttack.Checked = startAttack;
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
            MacroMode mode = rbMacroMouseover.Checked
                ? MacroMode.MouseoverOnly
                : (rbMacroModifier.Checked ? MacroMode.ModifierOnly : MacroMode.MouseoverAndModifier);

            bool modsEnabled = (mode != MacroMode.MouseoverOnly);
            cmbMacroMod1Key.Enabled = modsEnabled;
            txtMacroMod1Spell.Enabled = modsEnabled;
            txtMacroMod1Rank.Enabled = modsEnabled;
            cmbMacroMod2Key.Enabled = modsEnabled;
            txtMacroMod2Spell.Enabled = modsEnabled && (cmbMacroMod2Key.SelectedIndex > 0);
            txtMacroMod2Rank.Enabled = modsEnabled && (cmbMacroMod2Key.SelectedIndex > 0);

            MacroTargetType tt = (cmbMacroTarget.SelectedIndex == 1)
                ? MacroTargetType.EnemyHarm
                : (cmbMacroTarget.SelectedIndex == 2 ? MacroTargetType.AnyExists : MacroTargetType.FriendlyHelp);

            chkMacroSelf.Enabled = (mode != MacroMode.ModifierOnly && tt == MacroTargetType.FriendlyHelp);
            chkMacroStartAttack.Enabled = (tt == MacroTargetType.EnemyHarm);

            string m2 = (cmbMacroMod2Key.SelectedIndex > 0) ? cmbMacroMod2Key.Text : string.Empty;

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
                IncludeShowTooltip = chkMacroTooltip.Checked,
                FallbackSelfPlayer = chkMacroSelf.Checked,
                IncludeStopCasting = chkMacroStopCast.Checked,
                IncludeStartAttack = chkMacroStartAttack.Checked
            };

            MacroBuildResult res = MacroBuilder.Build(spec);
            txtMacroOutput.Text = res.MacroText;
            lblMacroLength.ForeColor = res.ExceedsWowLimit ? ColErr : (res.CharCount > 0 ? ColGood : ColMuted);
            lblMacroLength.Text = res.CharCount > 0
                ? string.Format("Длина: {0} / 255 символов — {1}", res.CharCount, res.ExceedsWowLimit ? "ПРЕВЫШЕН ЛИМИТ WoW!" : "укладывается в лимит WoW")
                : res.StatusHint;
        }

        // ==================== VIEW 3: HD ICONS ====================
        private void BuildIconsView()
        {
            int cardW = S(780);
            int leftX = (totalW - cardW) / 2;
            int y = S(22);

            var lblIconHeader = new Label
            {
                Text = "Forever Icons — иконки HD 256×256",
                Font = new Font("Georgia", 13f, FontStyle.Bold),
                ForeColor = ColGold,
                Location = new Point(leftX, y),
                Size = new Size(cardW - S(190), S(28))
            };
            pnlViewIcons.Controls.Add(lblIconHeader);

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

            var lblIconSub = new Label
            {
                Text = "Официальный релиз hastecraft/forever-icons (GitHub). Аддоны (AddOns) и настройки (WTF) при распаковке не затрагиваются.",
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(leftX, y),
                Size = new Size(cardW, S(24))
            };
            pnlViewIcons.Controls.Add(lblIconSub);
            y += S(34);

            WowPanel pnlPath = CreateCard(leftX, y, cardW, S(122), true, WowPalette.SapphireTeal);
            var lblPathCaption = new Label
            {
                Text = "Папка клиента World of Warcraft (_forever_):",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(10)),
                Size = new Size(cardW - S(28), S(24))
            };
            pnlPath.Controls.Add(lblPathCaption);

            txtIconPath = new TextBox
            {
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(S(14), S(40)),
                Size = new Size(cardW - S(244), S(28))
            };
            txtIconPath.TextChanged += delegate
            {
                if (iconsInitialized) ValidateIconWowDirAsync(txtIconPath.Text);
            };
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
            var lblVarCaption = new Label
            {
                Text = "Вариант оформления иконок:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(10)),
                Size = new Size(cardW - S(28), S(24))
            };
            pnlVar.Controls.Add(lblVarCaption);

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

            var lblBlackHint = new Label
            {
                Text = "Рекомендуется для стандартных панелей команд и стандартного интерфейса.",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(38), S(68)),
                Size = new Size(cardW - S(52), S(22))
            };
            pnlVar.Controls.Add(lblBlackHint);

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

            var lblOrigHint = new Label
            {
                Text = "Выбирайте этот вариант, если используете ElvUI или Masque (свои рамки).",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(38), S(126)),
                Size = new Size(cardW - S(52), S(22))
            };
            pnlVar.Controls.Add(lblOrigHint);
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
                Minimum = 0,
                Maximum = 1000,
                Value = 0,
                Location = new Point(leftX, y),
                Size = new Size(cardW, S(24))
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

            string detected = !string.IsNullOrWhiteSpace(initialPathArg)
                ? initialPathArg
                : (!string.IsNullOrEmpty(cachedWowDir) ? cachedWowDir : await Task.Run(() => IconsCore.DetectWowForeverDir()));

            if (this.IsDisposed) return;

            cachedWowDir = detected;
            if (!string.IsNullOrEmpty(detected))
            {
                txtIconPath.Text = detected;
            }
            ValidateIconWowDirAsync(txtIconPath.Text);

            try
            {
                ReleaseInfo rel = await IconsCore.ResolveReleaseAssetsAsync();
                if (this.IsDisposed) return;
                currentIconRelease = rel;
                lblIconRelease.Text = rel.FromApi
                    ? string.Format("GitHub: {0}", rel.TagName)
                    : string.Format("Пакет: {0}", rel.TagName);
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
                if (!string.IsNullOrEmpty(currentWowDir) && Directory.Exists(currentWowDir))
                {
                    dlg.SelectedPath = currentWowDir;
                }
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
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
            {
                Process.Start(new ProcessStartInfo(dir) { UseShellExecute = true });
            }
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

            try
            {
                IconsCore.CheckWritePermission(targetDir);
            }
            catch (UnauthorizedAccessException)
            {
                DialogResult uac = MessageBox.Show(this,
                    "Нет прав на запись в выбранную папку (например, если игра в Program Files).\nПерезапустить программу от имени администратора?",
                    "Нужны права администратора", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (uac == DialogResult.Yes)
                {
                    if (Win32.RelaunchAsAdministrator(string.Format("--view=icons --path=\"{0}\"", targetDir)))
                    {
                        Application.Exit();
                    }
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
                doneMsg += BackupManager.IsWowRunning()
                    ? "\n\nПерезапустите World of Warcraft, чтобы иконки обновились."
                    : "\n\nМожно запускать игру!";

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
                MessageBox.Show(this,
                    string.Format("HD-иконки удалены (файлов удалено: {0}). Игра вернётся к стандартным иконкам.", removed),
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

        // ==================== VIEW 4: BACKGROUND ENTER CLICKER ====================
        private void BuildClickerView()
        {
            int cw = S(960);
            int leftX = (totalW - cw) / 2;
            int y = S(18);

            // Top card: Target window
            WowPanel pnlTarget = CreateCard(leftX, y, cw, S(122), true, WowPalette.FelEmerald);
            var lblWinCap = new Label
            {
                Text = "Целевое окно (куда отправлять нажатия Enter в фоне):",
                Font = new Font("Georgia", 10.6f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), S(10)),
                Size = new Size(cw - S(32), S(24))
            };
            pnlTarget.Controls.Add(lblWinCap);

            cmbClickWindows = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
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

            // Left card: Settings
            WowPanel pnlSet = CreateCard(leftX, y, colW, colH, true, WowPalette.GoldBright);
            int sw = colW - S(32);
            int sy = S(14);

            var lblSetCap = new Label
            {
                Text = "Настройки нажатий",
                Font = new Font("Georgia", 11.2f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), sy),
                Size = new Size(sw, S(26))
            };
            pnlSet.Controls.Add(lblSetCap);
            sy += S(38);

            nudClickInterval = AddNumericSettingRow(pnlSet, "Интервал (мс):", sy, 50, 60000, 500, 50, colW);
            sy += S(46);

            nudClickJitter = AddNumericSettingRow(pnlSet, "Случайный разброс ± (мс):", sy, 0, 10000, 50, 10, colW);
            sy += S(46);

            nudClickHold = AddNumericSettingRow(pnlSet, "Удержание клавиши (мс):", sy, 10, 500, 40, 5, colW);
            sy += S(48);

            var lblHk = new Label
            {
                Text = "Горячая клавиша Старт/Стоп:",
                Font = new Font("Segoe UI", 9.4f, FontStyle.Regular),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(S(16), sy),
                Size = new Size(S(240), S(28))
            };
            pnlSet.Controls.Add(lblHk);

            cmbClickHotkey = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(colW - S(160), sy),
                Size = new Size(S(144), S(30))
            };
            cmbClickHotkey.Items.AddRange(new object[] { "F8", "F9", "F10", "Pause", "Выкл" });
            cmbClickHotkey.SelectedIndex = 0;
            cmbClickHotkey.SelectedIndexChanged += delegate { UpdateClickerToggleButtonVisual(); };
            pnlSet.Controls.Add(cmbClickHotkey);
            sy += S(50);

            chkClickSendChar = new CheckBox
            {
                Text = "Также отправлять WM_CHAR (если окно игнорирует KEYDOWN)",
                Checked = false,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), sy),
                Size = new Size(sw, S(28))
            };
            pnlSet.Controls.Add(chkClickSendChar);
            sy += S(34);

            chkClickTopMost = new CheckBox
            {
                Text = "Закрепить окно программы поверх всех окон",
                Checked = false,
                ForeColor = ColText,
                BackColor = Color.Transparent,
                Location = new Point(S(16), sy),
                Size = new Size(sw, S(28))
            };
            chkClickTopMost.CheckedChanged += delegate { this.TopMost = chkClickTopMost.Checked; };
            pnlSet.Controls.Add(chkClickTopMost);

            pnlViewClicker.Controls.Add(pnlSet);

            // Right card: Controls & Stats
            WowPanel pnlCtrl = CreateCard(leftX + colW + S(20), y, colW, colH, true, WowPalette.FelEmerald);
            int rw = colW - S(32);
            int ry = S(14);

            var lblCtrlCap = new Label
            {
                Text = "Управление и статус",
                Font = new Font("Georgia", 11.2f, FontStyle.Bold),
                ForeColor = ColGold,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, S(26))
            };
            pnlCtrl.Controls.Add(lblCtrlCap);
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
                if (Win32.RelaunchAsAdministrator("--view=clicker"))
                {
                    StopClicker();
                    Application.Exit();
                }
            };
            pnlCtrl.Controls.Add(btnClickAdmin);
            ry += S(48);

            var lblTip = new Label
            {
                Text = "Важно: не сворачивайте WoW кнопкой «–» в панель задач! Просто переключитесь в браузер или другое окно через Alt-Tab — тогда Enter стабильно доходит в фоне.\n\nЕсли вы вернётесь в главное меню («← В меню»), работающий кликер продолжит работать.",
                Font = new Font("Segoe UI", 8.6f, FontStyle.Regular),
                ForeColor = ColMuted,
                BackColor = Color.Transparent,
                Location = new Point(S(16), ry),
                Size = new Size(rw, colH - ry - S(12))
            };
            pnlCtrl.Controls.Add(lblTip);

            pnlViewClicker.Controls.Add(pnlCtrl);

            var lblClickerFoot = new Label
            {
                Text = "Совет: если игра запущена от имени администратора, нажмите «От админа», чтобы Windows (UIPI) не блокировал PostMessageW.",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(leftX, y + colH + S(14)),
                Size = new Size(cw, S(24))
            };
            pnlViewClicker.Controls.Add(lblClickerFoot);

            clickStatusTimer = new System.Windows.Forms.Timer { Interval = 500 };
            clickStatusTimer.Tick += delegate { UpdateClickWindowLiveStatus(); };

            clickCaptureTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            clickCaptureTimer.Tick += ClickCaptureTimer_Tick;

            clickHotkeyTimer = new System.Windows.Forms.Timer { Interval = 80 };
            clickHotkeyTimer.Tick += ClickHotkeyTimer_Tick;
        }

        private NumericUpDown AddNumericSettingRow(Panel parent, string labelText, int y, int min, int max, int val, int inc, int panelW)
        {
            var lbl = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 9.4f, FontStyle.Regular),
                ForeColor = ColText,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(S(16), y),
                Size = new Size(S(240), S(28))
            };
            parent.Controls.Add(lbl);

            var nud = new NumericUpDown
            {
                Minimum = min,
                Maximum = max,
                Value = val,
                Increment = inc,
                BackColor = ColInput,
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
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
                if (prevHwnd != IntPtr.Zero && clickWindows[i].Hwnd == prevHwnd)
                {
                    selIdx = i;
                }
            }
            if (selIdx < 0 && clickWindows.Count > 0)
            {
                selIdx = 0;
            }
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

            if (!clickIsRunning && activeView != AppView.Clicker)
            {
                clickStatusTimer.Stop();
            }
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
                    if (clickWindows[i].Hwnd == fg)
                    {
                        cmbClickWindows.SelectedIndex = i;
                        break;
                    }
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
            if (vk == 0)
            {
                hotkeyWasDown = false;
                return;
            }

            bool isDown = (Win32.GetAsyncKeyState(vk) & 0x8000) != 0;
            if (isDown && !hotkeyWasDown)
            {
                hotkeyWasDown = true;
                if (clickIsRunning) StopClicker();
                else if (activeView == AppView.Clicker) StartClicker();
            }
            else if (!isDown)
            {
                hotkeyWasDown = false;
            }
        }

        private void BtnClickTest_Click(object sender, EventArgs e)
        {
            if (clickTargetHwnd == IntPtr.Zero || !Win32.IsWindow(clickTargetHwnd))
            {
                MessageBox.Show(this, "Сначала выберите существующее окно.", "Нет окна", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int holdMs = (int)nudClickHold.Value;
            bool sendChar = chkClickSendChar.Checked;
            SendResult res = Win32.SendEnter(clickTargetHwnd, holdMs, sendChar, null);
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
                            try
                            {
                                this.BeginInvoke((Action)delegate
                                {
                                    if (!this.IsDisposed) UpdateClickerStatsLabel();
                                });
                            }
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

            if (clickStopEvent != null)
            {
                try { clickStopEvent.Set(); } catch { }
            }
            if (clickWorkerThread != null && clickWorkerThread.IsAlive)
            {
                clickWorkerThread.Join(300);
            }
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
                    lblHomeClickerState.Text = string.Format("Остановлен  •  Горячая клавиша: {0}", hk);
                }
            }
        }

        // ==================== SHARED HELPERS & UPDATES ====================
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
            if (!string.IsNullOrEmpty(justUpdatedTag))
            {
                lblVersion.ForeColor = ColGood;
                lblVersion.Text = string.Format("v{0}  •  Обновлено до {1}!", AppUpdater.CurrentVersion, justUpdatedTag);
            }

            if (activeView != AppView.Home)
            {
                InitializeActiveViewAsync();
            }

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
                    MessageBox.Show(this,
                        "Не удалось проверить обновления на GitHub:\n" + info.ErrorMessage,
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
            }
            else
            {
                lblVersion.ForeColor = ColMuted;
                lblVersion.Text = string.Format("v{0}  •  актуальная версия ({1})", AppUpdater.CurrentVersion, info.TagName);
                btnUpdate.ButtonStyle = WowButtonStyle.DarkIron;
                btnUpdate.Text = "Проверить обновления";
                if (!silent)
                {
                    MessageBox.Show(this,
                        string.Format("У вас уже установлена последняя версия ({0}).", info.TagName),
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

            DialogResult confirm = MessageBox.Show(this,
                string.Format("Скачать и установить обновление {0} (~{1:F0} КБ)?\nПосле загрузки программа автоматически перезапустится.",
                    latestAppUpdate.TagName, latestAppUpdate.DownloadSize / 1024.0),
                "Обновление — Близкие Тралла", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            isAppUpdating = true;
            btnUpdate.Enabled = false;
            if (updateCts != null) updateCts.Dispose();
            updateCts = new CancellationTokenSource();

            try
            {
                await AppUpdater.DownloadAndApplyUpdateAsync(latestAppUpdate, Application.ExecutablePath, updateCts.Token,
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
                StopClicker();
                Application.Exit();
            }
            catch (Exception ex)
            {
                isAppUpdating = false;
                btnUpdate.Enabled = true;
                lblVersion.ForeColor = ColErr;
                lblVersion.Text = "Ошибка обновления: " + ex.Message;
                MessageBox.Show(this, "Не удалось установить обновление:\n" + ex.Message, "Ошибка обновления", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (isIconBusy || isAppUpdating)
            {
                DialogResult res = MessageBox.Show(this,
                    "Идёт скачивание или обновление. Прервать операцию и выйти?",
                    "Подтверждение выхода", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (res != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
                if (iconCts != null) iconCts.Cancel();
                if (updateCts != null) updateCts.Cancel();
            }

            StopClicker();
            if (clickStatusTimer != null) clickStatusTimer.Stop();
            if (clickCaptureTimer != null) clickCaptureTimer.Stop();
            if (clickHotkeyTimer != null) clickHotkeyTimer.Stop();
            if (clickStopEvent != null)
            {
                try { clickStopEvent.Dispose(); } catch { }
            }
        }
    }
}
