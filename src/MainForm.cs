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
        private static readonly Color ColBg = Color.FromArgb(20, 22, 29);
        private static readonly Color ColHeaderBg = Color.FromArgb(15, 17, 23);
        private static readonly Color ColCard = Color.FromArgb(30, 34, 44);
        private static readonly Color ColCardMarked = Color.FromArgb(52, 26, 33);
        private static readonly Color ColBorder = Color.FromArgb(50, 56, 74);
        private static readonly Color ColBorderMarked = Color.FromArgb(196, 68, 78);
        private static readonly Color ColInput = Color.FromArgb(15, 17, 23);
        private static readonly Color ColGold = Color.FromArgb(240, 198, 90);
        private static readonly Color ColText = Color.FromArgb(232, 236, 244);
        private static readonly Color ColMuted = Color.FromArgb(154, 163, 181);
        private static readonly Color ColTeal = Color.FromArgb(28, 124, 138);
        private static readonly Color ColGreen = Color.FromArgb(36, 126, 76);
        private static readonly Color ColDanger = Color.FromArgb(130, 42, 52);
        private static readonly Color ColNeutralBtn = Color.FromArgb(44, 50, 66);
        private static readonly Color ColGood = Color.FromArgb(95, 211, 141);
        private static readonly Color ColWarn = Color.FromArgb(240, 198, 90);
        private static readonly Color ColErr = Color.FromArgb(235, 107, 107);

        private static readonly Color BadgeExact = Color.FromArgb(198, 92, 46);
        private static readonly Color BadgeConflict = Color.FromArgb(196, 56, 68);
        private static readonly Color BadgeFunc = Color.FromArgb(46, 134, 193);
        private static readonly Color BadgeLocale = Color.FromArgb(128, 98, 178);

        private float dpiScale = 1.0f;
        private int activeTabIndex = 0; // 0 = Addon Cleaner, 1 = HD Icons

        // Header & Tabs
        private Label lblVersion;
        private Button btnGithub;
        private Button btnUpdate;
        private Button btnTabCleaner;
        private Button btnTabIcons;
        private Panel pnlBody;
        private Panel pnlTabCleaner;
        private Panel pnlTabIcons;

        // Tab 1: Addon Cleaner
        private ComboBox cmbClients;
        private Button btnAoBrowse;
        private Button btnAoScan;
        private Label lblAoSummary;
        private ListBox lstGroups;
        private Label lblGroupTitle;
        private TextBox txtReason;
        private Button btnClearGroup;
        private Button btnKeepRuOnly;
        private Panel pnlCards;
        private CheckBox chkBackup;
        private Button btnApply;
        private Button btnRestore;
        private Label lblAoBottom;

        private string currentAddOnsDir;
        private List<AddonInfo> allAddons = new List<AddonInfo>();
        private List<ConflictGroup> allGroups = new List<ConflictGroup>();
        private ConflictGroup selectedGroup;

        // Tab 2: HD Icons
        private TextBox txtIconPath;
        private Button btnIconBrowse;
        private Button btnIconOpen;
        private Label lblIconPathInfo;
        private Label lblIconRelease;
        private RadioButton rbBlackFrame;
        private RadioButton rbOriginal;
        private CheckBox chkHighTex;
        private ProgressBar iconProgressBar;
        private Label lblIconStatus;
        private Button btnIconInstall;
        private Button btnIconCancel;
        private Button btnIconUninstall;

        private string currentWowDir;
        private ReleaseInfo currentIconRelease;
        private CancellationTokenSource iconCts;
        private bool isIconBusy;

        // App auto-update state
        private AppUpdateInfo latestAppUpdate;
        private bool isAppUpdating;
        private CancellationTokenSource updateCts;
        private readonly string justUpdatedTag;

        private int S(int px)
        {
            return (int)Math.Ceiling(px * dpiScale);
        }

        public MainForm(string initialPath, string initialAddOnsDir, int initialTab, string justUpdatedTag)
        {
            this.activeTabIndex = (initialTab == 1) ? 1 : 0;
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

            LoadDetectedAddOnsClients(initialAddOnsDir);

            string startWowPath = !string.IsNullOrWhiteSpace(initialPath)
                ? initialPath
                : IconsCore.DetectWowForeverDir();
            if (!string.IsNullOrEmpty(startWowPath))
            {
                txtIconPath.Text = startWowPath;
            }
            ValidateIconWowDir(txtIconPath.Text);

            SwitchTab(this.activeTabIndex);

            this.Shown += OnFormShown;
            this.FormClosing += OnFormClosing;
        }

        private void BuildUi()
        {
            using (Graphics g = this.CreateGraphics())
            {
                dpiScale = Math.Max(1.0f, g.DpiX / 96.0f);
            }

            this.SuspendLayout();
            this.AutoScaleMode = AutoScaleMode.None;
            this.Text = "WoW Forever Toolkit — Аддоны и HD-иконки";
            this.BackColor = ColBg;
            this.ForeColor = ColText;
            this.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;

            int pad = S(18);
            int totalW = S(1060);
            int innerW = totalW - pad * 2;
            int headerH = S(56);
            int tabStripH = S(40);
            int bodyH = S(576);

            // Top Header Strip
            var pnlHeader = new Panel
            {
                BackColor = ColHeaderBg,
                Location = new Point(0, 0),
                Size = new Size(totalW, headerH)
            };
            pnlHeader.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var pen = new Pen(ColBorder, 1))
                {
                    e.Graphics.DrawLine(pen, 0, pnlHeader.Height - 1, pnlHeader.Width, pnlHeader.Height - 1);
                }
            };

            var lblAppTitle = new Label
            {
                Text = "WoW Forever Toolkit",
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = ColGold,
                Location = new Point(pad, S(12)),
                Size = new Size(S(245), S(32))
            };
            pnlHeader.Controls.Add(lblAppTitle);

            lblVersion = new Label
            {
                Text = string.Format("v{0}  •  проверка GitHub...", AppUpdater.CurrentVersion),
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = ColMuted,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(pad + S(250), S(14)),
                Size = new Size(S(410), S(28))
            };
            pnlHeader.Controls.Add(lblVersion);

            btnGithub = CreateButton("GitHub", totalW - pad - S(340), S(11), S(96), S(34), ColNeutralBtn);
            btnGithub.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo(AppUpdater.RepoUrl) { UseShellExecute = true }); }
                catch { }
            };
            pnlHeader.Controls.Add(btnGithub);

            btnUpdate = CreateButton("Проверить обновления", totalW - pad - S(234), S(11), S(234), S(34), ColNeutralBtn);
            btnUpdate.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            btnUpdate.Click += BtnUpdate_Click;
            pnlHeader.Controls.Add(btnUpdate);

            this.Controls.Add(pnlHeader);

            // Custom Dark Tab Strip
            var pnlTabs = new Panel
            {
                BackColor = Color.FromArgb(24, 27, 36),
                Location = new Point(0, headerH),
                Size = new Size(totalW, tabStripH)
            };
            pnlTabs.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var pen = new Pen(ColBorder, 1))
                {
                    e.Graphics.DrawLine(pen, 0, pnlTabs.Height - 1, pnlTabs.Width, pnlTabs.Height - 1);
                }
            };

            btnTabCleaner = CreateTabButton("Очистка аддонов (дубли и конфликты)", pad, S(4), S(340), tabStripH - S(4), 0);
            btnTabIcons = CreateTabButton("HD-иконки (256x256)", pad + S(350), S(4), S(230), tabStripH - S(4), 1);
            pnlTabs.Controls.Add(btnTabCleaner);
            pnlTabs.Controls.Add(btnTabIcons);
            this.Controls.Add(pnlTabs);

            // Body container
            pnlBody = new Panel
            {
                BackColor = ColBg,
                Location = new Point(0, headerH + tabStripH),
                Size = new Size(totalW, bodyH)
            };
            this.Controls.Add(pnlBody);

            pnlTabCleaner = new Panel { BackColor = ColBg, Dock = DockStyle.Fill };
            pnlTabIcons = new Panel { BackColor = ColBg, Dock = DockStyle.Fill, Visible = false };
            pnlBody.Controls.Add(pnlTabCleaner);
            pnlBody.Controls.Add(pnlTabIcons);

            BuildCleanerTab(pad, innerW, bodyH);
            BuildIconsTab(pad, innerW, bodyH);

            this.ClientSize = new Size(totalW, headerH + tabStripH + bodyH);
            this.ResumeLayout(false);
        }

        private Button CreateTabButton(string text, int x, int y, int w, int h, int tabIndex)
        {
            var b = new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                ForeColor = ColText,
                BackColor = ColCard,
                Location = new Point(x, y),
                Size = new Size(w, h),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            b.Paint += delegate(object s, PaintEventArgs e)
            {
                bool active = (activeTabIndex == tabIndex);
                Color bg = active ? ColBg : Color.FromArgb(28, 32, 42);
                Color fg = active ? ColGold : ColMuted;
                var rect = new Rectangle(0, 0, b.Width, b.Height);
                using (var fill = new SolidBrush(bg))
                {
                    e.Graphics.FillRectangle(fill, rect);
                }
                using (var pen = new Pen(ColBorder, 1))
                {
                    e.Graphics.DrawLine(pen, 0, 0, b.Width - 1, 0);
                    e.Graphics.DrawLine(pen, 0, 0, 0, b.Height - 1);
                    e.Graphics.DrawLine(pen, b.Width - 1, 0, b.Width - 1, b.Height - 1);
                }
                if (active)
                {
                    using (var bar = new SolidBrush(ColGold))
                    {
                        e.Graphics.FillRectangle(bar, 1, b.Height - S(3), b.Width - 2, S(3));
                    }
                }
                TextRenderer.DrawText(e.Graphics, b.Text, b.Font, rect, fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            };
            b.Click += delegate { SwitchTab(tabIndex); };
            return b;
        }

        private void SwitchTab(int tabIndex)
        {
            activeTabIndex = (tabIndex == 1) ? 1 : 0;
            pnlTabCleaner.Visible = (activeTabIndex == 0);
            pnlTabIcons.Visible = (activeTabIndex == 1);
            btnTabCleaner.Invalidate();
            btnTabIcons.Invalidate();
        }

        private void BuildCleanerTab(int pad, int innerW, int bodyH)
        {
            int y = S(12);

            var lblClient = new Label
            {
                Text = "Папка AddOns:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ColText,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(pad, y + S(2)),
                Size = new Size(S(115), S(28))
            };
            pnlTabCleaner.Controls.Add(lblClient);

            cmbClients = new ComboBox
            {
                BackColor = ColInput,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(pad + S(120), y + S(1)),
                Size = new Size(innerW - S(365), S(30))
            };
            cmbClients.SelectedIndexChanged += delegate
            {
                string picked = AnalyzerEngine.NormalizeAddOnsDir(cmbClients.Text);
                if (!string.IsNullOrEmpty(picked) && Directory.Exists(picked) &&
                    !string.Equals(picked, currentAddOnsDir, StringComparison.OrdinalIgnoreCase))
                {
                    currentAddOnsDir = picked;
                    ScanCurrentDirectory();
                }
            };
            pnlTabCleaner.Controls.Add(cmbClients);

            btnAoBrowse = CreateButton("Обзор...", pad + innerW - S(234), y, S(108), S(32), ColNeutralBtn);
            btnAoBrowse.Click += BtnAoBrowse_Click;
            pnlTabCleaner.Controls.Add(btnAoBrowse);

            btnAoScan = CreateButton("Сканировать", pad + innerW - S(118), y, S(118), S(32), ColTeal);
            btnAoScan.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnAoScan.Click += delegate { ScanCurrentDirectory(); };
            pnlTabCleaner.Controls.Add(btnAoScan);
            y += S(38);

            lblAoSummary = new Label
            {
                Text = "Выберите папку AddOns для анализа...",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(pad, y),
                Size = new Size(innerW, S(24))
            };
            pnlTabCleaner.Controls.Add(lblAoSummary);
            y += S(26);

            int splitH = S(422);
            int leftW = S(350);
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
            pnlTabCleaner.Controls.Add(lstGroups);

            Panel pnlReason = CreateCard(rightX, y, rightW, S(138));
            lblGroupTitle = new Label
            {
                Text = "Выберите группу слева",
                Font = new Font("Segoe UI", 11.2f, FontStyle.Bold),
                ForeColor = ColGold,
                Location = new Point(S(14), S(10)),
                Size = new Size(rightW - S(28), S(26))
            };
            pnlReason.Controls.Add(lblGroupTitle);

            txtReason = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = ColCard,
                ForeColor = ColText,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                Location = new Point(S(14), S(38)),
                Size = new Size(rightW - S(28), S(54)),
                TabStop = false
            };
            pnlReason.Controls.Add(txtReason);

            btnClearGroup = CreateButton("Снять отметки в группе", S(14), S(98), S(200), S(30), ColNeutralBtn);
            btnClearGroup.Click += BtnClearGroup_Click;
            pnlReason.Controls.Add(btnClearGroup);

            btnKeepRuOnly = CreateButton("Оставить только ruRU (убрать EN)", S(224), S(98), S(255), S(30), ColTeal);
            btnKeepRuOnly.Visible = false;
            btnKeepRuOnly.Click += BtnKeepRuOnly_Click;
            pnlReason.Controls.Add(btnKeepRuOnly);

            pnlTabCleaner.Controls.Add(pnlReason);

            pnlCards = new Panel
            {
                BackColor = ColBg,
                AutoScroll = true,
                Location = new Point(rightX, y + S(146)),
                Size = new Size(rightW, splitH - S(146))
            };
            pnlTabCleaner.Controls.Add(pnlCards);

            y += splitH + S(10);

            chkBackup = new CheckBox
            {
                Text = "Переносить в папку _AddOnsBackup вместо безвозвратного удаления",
                Checked = true,
                ForeColor = ColText,
                BackColor = ColBg,
                Location = new Point(pad, y + S(6)),
                Size = new Size(S(490), S(26))
            };
            pnlTabCleaner.Controls.Add(chkBackup);

            btnRestore = CreateButton("Восстановить из бэкапа...", pad + innerW - S(490), y, S(215), S(36), ColNeutralBtn);
            btnRestore.Click += BtnRestore_Click;
            pnlTabCleaner.Controls.Add(btnRestore);

            btnApply = CreateButton("Удалить выбранные (0 шт.)", pad + innerW - S(265), y, S(265), S(36), ColDanger);
            btnApply.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnApply.Enabled = false;
            btnApply.Click += BtnApply_Click;
            pnlTabCleaner.Controls.Add(btnApply);
            y += S(40);

            lblAoBottom = new Label
            {
                Text = "Отмечайте ненужные аддоны или жмите «Оставить только этот». Подмодули переносятся автоматически вместе с основным аддоном.",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(pad, y),
                Size = new Size(innerW, S(22))
            };
            pnlTabCleaner.Controls.Add(lblAoBottom);
        }

        private void BuildIconsTab(int pad, int innerW, int bodyH)
        {
            int cardW = S(780);
            int leftX = (innerW + pad * 2 - cardW) / 2;
            int y = S(18);

            var lblIconHeader = new Label
            {
                Text = "Forever Icons — замена стандартных иконок 64x64 на HD 256x256",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = ColGold,
                Location = new Point(leftX, y),
                Size = new Size(cardW - S(185), S(28))
            };
            pnlTabIcons.Controls.Add(lblIconHeader);

            lblIconRelease = new Label
            {
                Text = string.Format("Пакет: {0}", currentIconRelease.TagName),
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = ColMuted,
                TextAlign = ContentAlignment.MiddleRight,
                Location = new Point(leftX + cardW - S(180), y + S(3)),
                Size = new Size(S(180), S(24))
            };
            pnlTabIcons.Controls.Add(lblIconRelease);
            y += S(32);

            var lblIconSub = new Label
            {
                Text = "Официальный релиз hastecraft/forever-icons (GitHub). Аддоны (AddOns) и настройки (WTF) при распаковке не затрагиваются.",
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(leftX, y),
                Size = new Size(cardW, S(24))
            };
            pnlTabIcons.Controls.Add(lblIconSub);
            y += S(32);

            // Client path card
            Panel pnlPath = CreateCard(leftX, y, cardW, S(120));
            var lblPathCaption = new Label
            {
                Text = "Папка клиента World of Warcraft (_forever_):",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ColText,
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
            txtIconPath.TextChanged += delegate { ValidateIconWowDir(txtIconPath.Text); };
            pnlPath.Controls.Add(txtIconPath);

            btnIconBrowse = CreateButton("Обзор...", cardW - S(222), S(39), S(100), S(30), ColNeutralBtn);
            btnIconBrowse.Click += BtnIconBrowse_Click;
            pnlPath.Controls.Add(btnIconBrowse);

            btnIconOpen = CreateButton("Открыть", cardW - S(114), S(39), S(100), S(30), ColNeutralBtn);
            btnIconOpen.Click += BtnIconOpen_Click;
            pnlPath.Controls.Add(btnIconOpen);

            lblIconPathInfo = new Label
            {
                Text = "Укажите папку _forever_ рядом с Wow.exe",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(S(14), S(78)),
                Size = new Size(cardW - S(28), S(32))
            };
            pnlPath.Controls.Add(lblIconPathInfo);
            pnlTabIcons.Controls.Add(pnlPath);
            y += S(132);

            // Variant card
            Panel pnlVar = CreateCard(leftX, y, cardW, S(154));
            var lblVarCaption = new Label
            {
                Text = "Вариант оформления иконок:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ColText,
                Location = new Point(S(14), S(10)),
                Size = new Size(cardW - S(28), S(24))
            };
            pnlVar.Controls.Add(lblVarCaption);

            rbBlackFrame = new RadioButton
            {
                Text = "Чёрная рамка (Black-frame) — ~902 МБ скачать / ~1.3 ГБ на диске",
                Checked = true,
                ForeColor = ColText,
                BackColor = ColCard,
                Location = new Point(S(16), S(40)),
                Size = new Size(cardW - S(32), S(26))
            };
            pnlVar.Controls.Add(rbBlackFrame);

            var lblBlackHint = new Label
            {
                Text = "Рекомендуется для стандартных панелей команд и стандартного интерфейса.",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(S(38), S(68)),
                Size = new Size(cardW - S(52), S(22))
            };
            pnlVar.Controls.Add(lblBlackHint);

            rbOriginal = new RadioButton
            {
                Text = "Оригинальная рамка Blizzard — ~1.05 ГБ скачать / ~2.0 ГБ на диске",
                Checked = false,
                ForeColor = ColText,
                BackColor = ColCard,
                Location = new Point(S(16), S(96)),
                Size = new Size(cardW - S(32), S(26))
            };
            pnlVar.Controls.Add(rbOriginal);

            var lblOrigHint = new Label
            {
                Text = "Выбирайте этот вариант, если используете ElvUI или Masque (свои рамки).",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(S(38), S(124)),
                Size = new Size(cardW - S(52), S(22))
            };
            pnlVar.Controls.Add(lblOrigHint);
            pnlTabIcons.Controls.Add(pnlVar);
            y += S(166);

            chkHighTex = new CheckBox
            {
                Text = "Включить высокое качество текстур в Config.wtf (чтобы иконки не мылились)",
                Checked = true,
                ForeColor = ColText,
                BackColor = ColBg,
                Location = new Point(leftX + S(2), y),
                Size = new Size(cardW - S(4), S(28))
            };
            pnlTabIcons.Controls.Add(chkHighTex);
            y += S(36);

            iconProgressBar = new ProgressBar
            {
                Minimum = 0,
                Maximum = 1000,
                Value = 0,
                Style = ProgressBarStyle.Continuous,
                Location = new Point(leftX, y),
                Size = new Size(cardW, S(24))
            };
            pnlTabIcons.Controls.Add(iconProgressBar);
            y += S(30);

            lblIconStatus = new Label
            {
                Text = "Готово к установке. Нажмите «Установить / Обновить», чтобы скачать пакет иконок.",
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = ColMuted,
                Location = new Point(leftX, y),
                Size = new Size(cardW, S(36))
            };
            pnlTabIcons.Controls.Add(lblIconStatus);
            y += S(42);

            btnIconInstall = CreateButton("Установить / Обновить", leftX, y, S(245), S(40), ColTeal);
            btnIconInstall.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            btnIconInstall.Click += BtnIconInstall_Click;
            pnlTabIcons.Controls.Add(btnIconInstall);

            btnIconCancel = CreateButton("Отмена", leftX + S(258), y, S(130), S(40), ColNeutralBtn);
            btnIconCancel.Enabled = false;
            btnIconCancel.Click += BtnIconCancel_Click;
            pnlTabIcons.Controls.Add(btnIconCancel);

            btnIconUninstall = CreateButton("Удалить иконки", leftX + cardW - S(190), y, S(190), S(40), ColDanger);
            btnIconUninstall.Click += BtnIconUninstall_Click;
            pnlTabIcons.Controls.Add(btnIconUninstall);
        }

        private Panel CreateCard(int x, int y, int w, int h)
        {
            var p = new Panel
            {
                BackColor = ColCard,
                Location = new Point(x, y),
                Size = new Size(w, h)
            };
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var pen = new Pen(ColBorder, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                }
            };
            return p;
        }

        private Button CreateButton(string text, int x, int y, int w, int h, Color bg)
        {
            var b = new Button
            {
                Text = text,
                BackColor = bg,
                ForeColor = ColText,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(x, y),
                Size = new Size(w, h),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = ColBorder;
            b.FlatAppearance.BorderSize = 1;
            b.Paint += delegate(object s, PaintEventArgs e)
            {
                if (!b.Enabled)
                {
                    var rect = new Rectangle(0, 0, b.Width, b.Height);
                    using (var fill = new SolidBrush(Color.FromArgb(35, 39, 50)))
                    using (var pen = new Pen(ColBorder, 1))
                    {
                        e.Graphics.FillRectangle(fill, rect);
                        e.Graphics.DrawRectangle(pen, 0, 0, b.Width - 1, b.Height - 1);
                    }
                    TextRenderer.DrawText(
                        e.Graphics, b.Text, b.Font, rect,
                        Color.FromArgb(128, 136, 154),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                }
            };
            return b;
        }

        private async void OnFormShown(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(justUpdatedTag))
            {
                lblVersion.ForeColor = ColGood;
                lblVersion.Text = string.Format("v{0}  •  Обновлено до {1}!", AppUpdater.CurrentVersion, justUpdatedTag);
            }

            if (!string.IsNullOrEmpty(currentAddOnsDir) && Directory.Exists(currentAddOnsDir))
            {
                ScanCurrentDirectory();
            }

            try
            {
                ReleaseInfo rel = await IconsCore.ResolveReleaseAssetsAsync();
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
                btnUpdate.BackColor = ColGreen;
                btnUpdate.Text = string.Format("Обновить до {0}", info.TagName);
            }
            else
            {
                lblVersion.ForeColor = ColMuted;
                lblVersion.Text = string.Format("v{0}  •  установлена актуальная версия ({1})", AppUpdater.CurrentVersion, info.TagName);
                btnUpdate.BackColor = ColNeutralBtn;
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
                "Обновление WoW Forever Toolkit", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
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

        // ==================== TAB 1: ADDON CLEANER ====================
        private void LoadDetectedAddOnsClients(string initialAddOnsDir)
        {
            cmbClients.Items.Clear();
            List<string> detected = AnalyzerEngine.DetectWowAddOnsDirs();

            string normInit = !string.IsNullOrEmpty(initialAddOnsDir)
                ? AnalyzerEngine.NormalizeAddOnsDir(initialAddOnsDir)
                : null;

            if (!string.IsNullOrEmpty(normInit) && Directory.Exists(normInit) &&
                !detected.Any(d => string.Equals(d, normInit, StringComparison.OrdinalIgnoreCase)))
            {
                detected.Insert(0, normInit);
            }

            for (int i = 0; i < detected.Count; i++)
            {
                cmbClients.Items.Add(detected[i]);
            }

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

        private void BtnAoBrowse_Click(object sender, EventArgs e)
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
                    currentAddOnsDir = resolved;
                    if (!cmbClients.Items.Contains(resolved)) cmbClients.Items.Insert(0, resolved);
                    cmbClients.Text = resolved;
                    ScanCurrentDirectory();
                }
            }
        }

        private void ScanCurrentDirectory()
        {
            string dir = AnalyzerEngine.NormalizeAddOnsDir(cmbClients.Text);
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                MessageBox.Show(this, "Укажите существующую папку AddOns.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            currentAddOnsDir = dir;

            Cursor oldCursor = this.Cursor;
            this.Cursor = Cursors.WaitCursor;
            try
            {
                allAddons = AnalyzerEngine.ScanAddOns(currentAddOnsDir);
                allGroups = AnalyzerEngine.AnalyzeConflicts(allAddons);
            }
            finally
            {
                this.Cursor = oldCursor;
            }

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

            RefreshAddonTotals();
        }

        private void LstGroups_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= lstGroups.Items.Count) return;
            var g = lstGroups.Items[e.Index] as ConflictGroup;
            if (g == null) return;

            bool isSelected = (e.State & DrawItemState.Selected) != 0;
            Color bg = isSelected ? Color.FromArgb(46, 54, 72) : (e.Index % 2 == 0 ? ColCard : Color.FromArgb(26, 30, 39));
            using (var br = new SolidBrush(bg)) e.Graphics.FillRectangle(br, e.Bounds);
            using (var sep = new Pen(ColBorder, 1)) e.Graphics.DrawLine(sep, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);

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
                TextRenderer.DrawText(e.Graphics, g.Title, tFont, titleRect, ColText,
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
            var card = new Panel
            {
                BackColor = addon.MarkedForRemoval ? ColCardMarked : ColCard,
                Location = new Point(0, topY),
                Size = new Size(width, cardH)
            };

            card.Paint += delegate(object s, PaintEventArgs e)
            {
                Color bCol = addon.MarkedForRemoval ? ColBorderMarked : ColBorder;
                int bw = addon.MarkedForRemoval ? 2 : 1;
                using (var pen = new Pen(bCol, bw)) e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };

            var chkDelete = new CheckBox
            {
                Text = "Удалить",
                Checked = addon.MarkedForRemoval,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                ForeColor = addon.MarkedForRemoval ? Color.FromArgb(255, 130, 140) : ColText,
                BackColor = card.BackColor,
                Location = new Point(S(14), S(10)),
                Size = new Size(S(105), S(24))
            };
            chkDelete.CheckedChanged += delegate
            {
                addon.MarkedForRemoval = chkDelete.Checked;
                card.BackColor = addon.MarkedForRemoval ? ColCardMarked : ColCard;
                chkDelete.BackColor = card.BackColor;
                chkDelete.ForeColor = addon.MarkedForRemoval ? Color.FromArgb(255, 130, 140) : ColText;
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
                Location = new Point(S(122), S(10)),
                Size = new Size(width - S(305), S(24))
            };
            card.Controls.Add(lblName);

            var btnKeepOnly = CreateButton("Оставить только этот", width - S(176), S(8), S(162), S(28), ColTeal);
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
                Location = new Point(S(14), S(40)),
                Size = new Size(width - S(28), S(20))
            };
            card.Controls.Add(lblMeta);

            var lblNotes = new Label
            {
                Text = !string.IsNullOrEmpty(addon.Notes) ? addon.Notes : "(В .toc нет описания)",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = ColText,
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
            btnApply.Enabled = markedTop.Count > 0;
        }

        private void BtnApply_Click(object sender, EventArgs e)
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
                int count;
                string backupDir = BackupManager.BackupAndRemove(currentAddOnsDir, markedTop, useBackup, out count);
                string doneMsg = useBackup
                    ? string.Format("Готово! Перенесено папок: {0}.\nРезервная копия:\n{1}", count, backupDir)
                    : string.Format("Готово! Удалено папок: {0}.", count);

                lblAoBottom.Text = useBackup
                    ? string.Format("Перенесено в бэкап: {0} папок. Можно вернуть кнопкой «Восстановить из бэкапа...».", count)
                    : string.Format("Удалено {0} папок.", count);

                MessageBox.Show(this, doneMsg, "Очистка завершена", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ScanCurrentDirectory();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка при очистке аддонов:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnRestore_Click(object sender, EventArgs e)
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
                if (dlg.ShowDialog(this) == DialogResult.OK) ScanCurrentDirectory();
            }
        }

        // ==================== TAB 2: HD ICONS ====================
        private void ValidateIconWowDir(string raw)
        {
            string norm = IconsCore.NormalizeWowDir(raw);
            if (!string.IsNullOrEmpty(norm) && IconsCore.IsValidWowForeverDir(norm))
            {
                currentWowDir = norm;
                int icons = IconsCore.CountInstalledIcons(norm);
                lblIconPathInfo.ForeColor = ColGood;
                lblIconPathInfo.Text = icons > 0
                    ? string.Format("Клиент найден. Уже установлено иконок в Interface\\Icons: {0}", icons)
                    : "Клиент найден. HD-иконки ещё не установлены (готово к установке).";
                btnIconOpen.Enabled = true;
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
                    ValidateIconWowDir(txtIconPath.Text);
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
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = Application.ExecutablePath,
                            Arguments = string.Format("--tab=icons --path=\"{0}\"", targetDir),
                            Verb = "runas",
                            UseShellExecute = true
                        });
                        Application.Exit();
                    }
                    catch { }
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
                ValidateIconWowDir(targetDir);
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
                ValidateIconWowDir(targetDir);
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
        }
    }
}
