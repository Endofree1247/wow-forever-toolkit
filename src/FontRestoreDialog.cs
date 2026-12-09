using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace WowAddonCleanerSuite
{
    public class FontRestoreDialog : Form
    {
        private readonly string addOnsDir;
        private readonly List<FontBackupBatch> batches;
        private readonly float dpiScale;

        private ComboBox cmbBatch;
        private Label lblBatchInfo;
        private CheckedListBox clbFolders;
        private List<string> currentFolders = new List<string>();

        private int S(int px)
        {
            return (int)Math.Ceiling(px * dpiScale);
        }

        public FontRestoreDialog(string addOnsDir, List<FontBackupBatch> batches, float dpiScale)
        {
            this.addOnsDir = addOnsDir;
            this.batches = batches;
            this.dpiScale = dpiScale;
            BuildUi();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Win32.EnableDarkTitleBar(this.Handle);
        }

        private void BuildUi()
        {
            this.AutoScaleMode = AutoScaleMode.None;
            this.Text = "Откат фикса шрифтов — Близкие Тралла";
            this.BackColor = WowPalette.BgDeep;
            this.ForeColor = WowPalette.TextIvory;
            this.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;

            int pad = S(18);
            int w = S(570);

            var lblTitle = new Label
            {
                Text = "Выберите точку отката (если где-то поплыл спейсинг — оставьте галочку только на нужном аддоне):",
                Font = new Font("Georgia", 10f, FontStyle.Bold),
                ForeColor = WowPalette.GoldBright,
                Location = new Point(pad, pad),
                Size = new Size(w, S(42))
            };
            this.Controls.Add(lblTitle);

            cmbBatch = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = WowPalette.InputBg,
                ForeColor = WowPalette.TextIvory,
                Location = new Point(pad, pad + S(46)),
                Size = new Size(w, S(30))
            };
            for (int i = 0; i < batches.Count; i++)
            {
                FontBackupBatch b = batches[i];
                cmbBatch.Items.Add(string.Format("{0:dd.MM.yyyy HH:mm:ss}  —  {1} адд. ({2} файл.)",
                    b.CreatedAt, b.AddonFolders.Count, b.TotalFiles));
            }
            cmbBatch.SelectedIndexChanged += delegate { PopulateFolders(); };
            this.Controls.Add(cmbBatch);

            lblBatchInfo = new Label
            {
                Text = string.Empty,
                ForeColor = WowPalette.TextMuted,
                Font = new Font("Segoe UI", 8.6f, FontStyle.Regular),
                Location = new Point(pad, pad + S(82)),
                Size = new Size(w, S(22))
            };
            this.Controls.Add(lblBatchInfo);

            clbFolders = new CheckedListBox
            {
                BackColor = WowPalette.CardBot,
                ForeColor = WowPalette.TextIvory,
                BorderStyle = BorderStyle.FixedSingle,
                CheckOnClick = true,
                Location = new Point(pad, pad + S(108)),
                Size = new Size(w, S(240))
            };
            this.Controls.Add(clbFolders);
            Win32.EnableDarkScrollBar(clbFolders.Handle);

            int btnY = pad + S(360);
            var btnAll = CreateButton("Выбрать все", pad, btnY, S(128), S(32), WowButtonStyle.DarkIron);
            btnAll.Click += delegate { SetAllChecked(true); };
            this.Controls.Add(btnAll);

            var btnNone = CreateButton("Снять все", pad + S(136), btnY, S(120), S(32), WowButtonStyle.DarkIron);
            btnNone.Click += delegate { SetAllChecked(false); };
            this.Controls.Add(btnNone);

            var btnRestore = CreateButton("Восстановить выбранные", pad + w - S(308), btnY, S(198), S(34), WowButtonStyle.Teal);
            btnRestore.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            btnRestore.Click += BtnRestore_Click;
            this.Controls.Add(btnRestore);

            var btnClose = CreateButton("Отмена", pad + w - S(100), btnY, S(100), S(34), WowButtonStyle.DarkIron);
            btnClose.Click += delegate { this.DialogResult = DialogResult.Cancel; this.Close(); };
            this.Controls.Add(btnClose);

            this.ClientSize = new Size(w + pad * 2, btnY + S(52));
            if (batches.Count > 0) cmbBatch.SelectedIndex = 0;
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

        private void PopulateFolders()
        {
            clbFolders.Items.Clear();
            currentFolders.Clear();
            int idx = cmbBatch.SelectedIndex;
            if (idx < 0 || idx >= batches.Count) return;

            FontBackupBatch b = batches[idx];
            lblBatchInfo.Text = string.IsNullOrEmpty(b.TargetDescription)
                ? b.BatchName
                : string.Format("{0}  •  Режим: {1}", b.BatchName, b.TargetDescription);

            for (int i = 0; i < b.AddonFolders.Count; i++)
            {
                string folder = b.AddonFolders[i];
                int cnt = b.AddonFileCounts.ContainsKey(folder) ? b.AddonFileCounts[folder] : 0;
                currentFolders.Add(folder);
                clbFolders.Items.Add(string.Format("{0}  ({1} файл.)", folder, cnt), true);
            }
        }

        private void SetAllChecked(bool check)
        {
            for (int i = 0; i < clbFolders.Items.Count; i++)
            {
                clbFolders.SetItemChecked(i, check);
            }
        }

        private void BtnRestore_Click(object sender, EventArgs e)
        {
            int idx = cmbBatch.SelectedIndex;
            if (idx < 0 || idx >= batches.Count) return;
            FontBackupBatch b = batches[idx];

            var selected = new List<string>();
            for (int i = 0; i < currentFolders.Count; i++)
            {
                if (clbFolders.GetItemChecked(i))
                {
                    selected.Add(currentFolders[i]);
                }
            }

            if (selected.Count == 0)
            {
                MessageBox.Show(this, "Отметьте хотя бы один аддон для отката.", "Ничего не выбрано", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                int restored = FontFixEngine.RestoreBackup(addOnsDir, b, selected);
                MessageBox.Show(this,
                    string.Format("Восстановлено оригинальных файлов: {0} (аддонов: {1}).\nЕсли игра запущена, введите /reload в чате.", restored, selected.Count),
                    "Откат выполнен", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка при откате шрифтов:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
