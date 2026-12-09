using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace WowAddonCleanerSuite
{
    public class RestoreDialog : Form
    {
        private readonly string addOnsDir;
        private readonly List<BackupBatch> batches;
        private readonly float dpiScale;

        private ComboBox cmbBatch;
        private CheckedListBox clbFolders;

        private int S(int px)
        {
            return (int)Math.Ceiling(px * dpiScale);
        }

        public RestoreDialog(string addOnsDir, List<BackupBatch> batches, float dpiScale)
        {
            this.addOnsDir = addOnsDir;
            this.batches = batches;
            this.dpiScale = dpiScale;
            BuildUi();
        }

        private void BuildUi()
        {
            this.AutoScaleMode = AutoScaleMode.None;
            this.Text = "Восстановление аддонов из бэкапа";
            this.BackColor = Color.FromArgb(20, 22, 29);
            this.ForeColor = Color.FromArgb(232, 236, 244);
            this.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;

            int pad = S(16);
            int w = S(520);

            var lbl = new Label
            {
                Text = "Выберите резервную копию:",
                Location = new Point(pad, pad),
                Size = new Size(w, S(24))
            };
            this.Controls.Add(lbl);

            cmbBatch = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(30, 34, 44),
                ForeColor = this.ForeColor,
                Location = new Point(pad, pad + S(28)),
                Size = new Size(w, S(28))
            };
            for (int i = 0; i < batches.Count; i++)
            {
                BackupBatch b = batches[i];
                cmbBatch.Items.Add(string.Format("{0}  ({1} шт., {2:F1} МБ)",
                    b.BatchName, b.AddonFolders.Count, b.TotalBytes / (1024.0 * 1024.0)));
            }
            cmbBatch.SelectedIndexChanged += delegate { PopulateFolders(); };
            this.Controls.Add(cmbBatch);

            clbFolders = new CheckedListBox
            {
                BackColor = Color.FromArgb(30, 34, 44),
                ForeColor = this.ForeColor,
                BorderStyle = BorderStyle.FixedSingle,
                CheckOnClick = true,
                Location = new Point(pad, pad + S(66)),
                Size = new Size(w, S(240))
            };
            this.Controls.Add(clbFolders);

            var btnRestoreAll = new Button
            {
                Text = "Восстановить выбранные",
                BackColor = Color.FromArgb(28, 124, 138),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(pad, pad + S(318)),
                Size = new Size(S(240), S(36))
            };
            btnRestoreAll.Click += BtnRestoreAll_Click;
            this.Controls.Add(btnRestoreAll);

            var btnClose = new Button
            {
                Text = "Закрыть",
                BackColor = Color.FromArgb(44, 50, 66),
                ForeColor = this.ForeColor,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(pad + w - S(130), pad + S(318)),
                Size = new Size(S(130), S(36))
            };
            btnClose.Click += delegate { this.DialogResult = DialogResult.Cancel; this.Close(); };
            this.Controls.Add(btnClose);

            this.ClientSize = new Size(w + pad * 2, pad + S(370));
            if (batches.Count > 0) cmbBatch.SelectedIndex = 0;
        }

        private void PopulateFolders()
        {
            clbFolders.Items.Clear();
            int idx = cmbBatch.SelectedIndex;
            if (idx < 0 || idx >= batches.Count) return;
            BackupBatch b = batches[idx];
            for (int i = 0; i < b.AddonFolders.Count; i++)
            {
                clbFolders.Items.Add(b.AddonFolders[i], true);
            }
        }

        private void BtnRestoreAll_Click(object sender, EventArgs e)
        {
            int idx = cmbBatch.SelectedIndex;
            if (idx < 0 || idx >= batches.Count) return;
            BackupBatch b = batches[idx];

            var checkedFolders = new List<string>();
            for (int i = 0; i < clbFolders.CheckedItems.Count; i++)
            {
                checkedFolders.Add(clbFolders.CheckedItems[i].ToString());
            }
            if (checkedFolders.Count == 0)
            {
                MessageBox.Show(this, "Отметьте хотя бы один аддон.", "Ничего не выбрано", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                int restored = BackupManager.RestoreBatch(addOnsDir, b, checkedFolders);
                MessageBox.Show(this, string.Format("Восстановлено папок: {0}.", restored), "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось восстановить:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
