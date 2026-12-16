using System;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;

namespace PlantCareAutomation.UI
{
    public class AddCareLogForm : XtraForm
    {
        public string SelectedActionType { get; private set; } = string.Empty;
        public string ActionDescription { get; private set; } = string.Empty;

        private ComboBoxEdit _cmbActionType = null!;
        private MemoEdit _txtDescription = null!;

        public AddCareLogForm(string plantName)
        {
            Text = $"Özel Bakım Kaydı Ekle - {plantName}";
            Size = new Size(420, 290);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;

            var lblType = new LabelControl
            {
                Text = "Bakım İşlem Türü:",
                Location = new Point(20, 24),
                Appearance = { Font = new Font("Segoe UI", 9f, FontStyle.Bold) }
            };

            _cmbActionType = new ComboBoxEdit
            {
                Location = new Point(150, 21),
                Size = new Size(235, 24)
            };
            _cmbActionType.Properties.Items.AddRange(new object[]
            {
                "Sulama",
                "Gübreleme",
                "Budama",
                "Saksı & Toprak Değişimi",
                "Zararlı İlaçlaması",
                "Yaprak Nemlendirme / Temizlik"
            });
            _cmbActionType.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            _cmbActionType.SelectedIndex = 2; // Varsayılan: Budama

            var lblDesc = new LabelControl
            {
                Text = "İşlem Açıklaması:",
                Location = new Point(20, 65),
                Appearance = { Font = new Font("Segoe UI", 9f, FontStyle.Bold) }
            };

            _txtDescription = new MemoEdit
            {
                Location = new Point(150, 62),
                Size = new Size(235, 115)
            };
            _txtDescription.Properties.NullValuePrompt = "Yapılan işlemin detayını yazın (Örn: Sararan 2 alt yaprak budandı, tarçın sürüldü)...";

            var btnSave = new SimpleButton
            {
                Text = "Kaydı İşle",
                Location = new Point(185, 198),
                Size = new Size(100, 32),
                Appearance = { BackColor = Color.FromArgb(46, 125, 50), ForeColor = Color.White, Font = new Font("Segoe UI", 9f, FontStyle.Bold) }
            };
            btnSave.Click += (s, e) =>
            {
                SelectedActionType = _cmbActionType.Text;
                ActionDescription = string.IsNullOrWhiteSpace(_txtDescription.Text)
                    ? $"{SelectedActionType} işlemi uygulandı."
                    : _txtDescription.Text.Trim();
                DialogResult = DialogResult.OK;
                Close();
            };

            var btnCancel = new SimpleButton
            {
                Text = "İptal",
                Location = new Point(295, 198),
                Size = new Size(90, 32)
            };
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[] { lblType, _cmbActionType, lblDesc, _txtDescription, btnSave, btnCancel });
        }
    }
}
