using System;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using PlantCareAutomation.Entities;

namespace PlantCareAutomation.UI
{
    public class AddPlantForm : XtraForm
    {
        public Plant? CreatedPlant { get; private set; }

        private ComboBoxEdit _cmbCategory = null!;
        private TextEdit _txtName = null!;
        private TextEdit _txtSpecies = null!;
        private TextEdit _txtLocation = null!;
        private SpinEdit _numInterval = null!;
        private ComboBoxEdit _cmbHealth = null!;
        private MemoEdit _txtNotes = null!;

        // Kategoriye özel dinamik alanlar
        private GroupControl _grpSpecific = null!;
        private CheckEdit _chkMisting = null!;
        private SpinEdit _numHumidity = null!;
        private ComboBoxEdit _cmbSunExposure = null!;
        private CheckEdit _chkFrostResistant = null!;
        private CheckEdit _chkDrainage = null!;

        public AddPlantForm()
        {
            BuildFormUI();
        }

        private void BuildFormUI()
        {
            Text = "Yeni Bitki Kaydı Ekle";
            Size = new Size(460, 520);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;

            int y = 20;

            AddLabel("Bitki Kategorisi (OOP Alt Sınıfı):", 20, y);
            _cmbCategory = new ComboBoxEdit { Location = new Point(210, y - 3), Size = new Size(210, 24) };
            _cmbCategory.Properties.Items.AddRange(new object[] { "İç Mekan (IndoorPlant)", "Dış Mekan (OutdoorPlant)", "Sukulent (Succulent)" });
            _cmbCategory.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            _cmbCategory.SelectedIndex = 0;
            _cmbCategory.SelectedIndexChanged += (s, e) => UpdateSpecificFieldsVisibility();
            Controls.Add(_cmbCategory);

            y += 38;
            AddLabel("Bitki Adı:", 20, y);
            _txtName = new TextEdit { Location = new Point(210, y - 3), Size = new Size(210, 24) };
            Controls.Add(_txtName);

            y += 38;
            AddLabel("Botanik Türü:", 20, y);
            _txtSpecies = new TextEdit { Location = new Point(210, y - 3), Size = new Size(210, 24) };
            Controls.Add(_txtSpecies);

            y += 38;
            AddLabel("Konum / Oda / Sera:", 20, y);
            _txtLocation = new TextEdit { Location = new Point(210, y - 3), Size = new Size(210, 24) };
            Controls.Add(_txtLocation);

            y += 38;
            AddLabel("Temel Sulama Aralığı (Gün):", 20, y);
            _numInterval = new SpinEdit { Location = new Point(210, y - 3), Size = new Size(210, 24), Value = 5 };
            _numInterval.Properties.MinValue = 1;
            _numInterval.Properties.MaxValue = 60;
            _numInterval.Properties.IsFloatValue = false;
            Controls.Add(_numInterval);

            y += 38;
            AddLabel("Sağlık Durumu:", 20, y);
            _cmbHealth = new ComboBoxEdit { Location = new Point(210, y - 3), Size = new Size(210, 24) };
            _cmbHealth.Properties.Items.AddRange(new object[] { "Sağlıklı", "Dikkat Gerektiriyor", "Tedavi Altında" });
            _cmbHealth.SelectedIndex = 0;
            Controls.Add(_cmbHealth);

            // Kategoriye Özel Alanlar Kutusu
            y += 42;
            _grpSpecific = new GroupControl
            {
                Text = "Kategoriye Özel Biyolojik Özellikler",
                Location = new Point(20, y),
                Size = new Size(400, 95)
            };

            // Indoor kontrolleri
            _chkMisting = new CheckEdit { Text = "Yaprak Püskürtme Gerektirir", Location = new Point(15, 28), Size = new Size(200, 22) };
            _numHumidity = new SpinEdit { Location = new Point(290, 28), Size = new Size(90, 22), Value = 55 };
            _numHumidity.Properties.MinValue = 10;
            _numHumidity.Properties.MaxValue = 100;
            _numHumidity.Properties.IsFloatValue = false;
            var lblHum = new LabelControl { Text = "İdeal Nem (%):", Location = new Point(210, 31) };

            // Outdoor kontrolleri
            _cmbSunExposure = new ComboBoxEdit { Location = new Point(15, 28), Size = new Size(165, 22) };
            _cmbSunExposure.Properties.Items.AddRange(new object[] { "Tam Güneş", "Yarı Gölge", "Gölge" });
            _cmbSunExposure.SelectedIndex = 0;
            _chkFrostResistant = new CheckEdit { Text = "Dona Dayanıklı", Location = new Point(200, 28), Size = new Size(160, 22) };

            // Succulent kontrolleri
            _chkDrainage = new CheckEdit { Text = "Saksıda Drenaj Deliği Var", Location = new Point(15, 28), Size = new Size(250, 22), Checked = true };

            _grpSpecific.Controls.AddRange(new Control[] { _chkMisting, lblHum, _numHumidity, _cmbSunExposure, _chkFrostResistant, _chkDrainage });
            Controls.Add(_grpSpecific);

            y += 108;
            AddLabel("Bakım Notları:", 20, y);
            _txtNotes = new MemoEdit { Location = new Point(210, y - 3), Size = new Size(210, 52) };
            Controls.Add(_txtNotes);

            // Kaydet / İptal Butonları
            var btnSave = new SimpleButton
            {
                Text = "Kaydet",
                Location = new Point(210, 430),
                Size = new Size(100, 32),
                Appearance = { BackColor = Color.FromArgb(46, 125, 50), ForeColor = Color.White, Font = new Font("Segoe UI", 9f, FontStyle.Bold) }
            };
            btnSave.Click += BtnSave_Click;

            var btnCancel = new SimpleButton
            {
                Text = "İptal",
                Location = new Point(320, 430),
                Size = new Size(100, 32)
            };
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.Add(btnSave);
            Controls.Add(btnCancel);

            UpdateSpecificFieldsVisibility();
        }

        private void AddLabel(string text, int x, int y)
        {
            Controls.Add(new LabelControl { Text = text, Location = new Point(x, y) });
        }

        private void UpdateSpecificFieldsVisibility()
        {
            int idx = _cmbCategory.SelectedIndex;
            bool isIndoor = idx == 0;
            bool isOutdoor = idx == 1;
            bool isSucculent = idx == 2;

            _chkMisting.Visible = isIndoor;
            _numHumidity.Visible = isIndoor;
            _cmbSunExposure.Visible = isOutdoor;
            _chkFrostResistant.Visible = isOutdoor;
            _chkDrainage.Visible = isSucculent;
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtName.Text) || string.IsNullOrWhiteSpace(_txtSpecies.Text))
            {
                XtraMessageBox.Show("Bitki Adı ve Botanik Türü alanları boş bırakılamaz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Plant newPlant = _cmbCategory.SelectedIndex switch
            {
                0 => new IndoorPlant
                {
                    RequiresMisting = _chkMisting.Checked,
                    IdealHumidityPercent = Convert.ToInt32(_numHumidity.Value)
                },
                1 => new OutdoorPlant
                {
                    SunExposure = _cmbSunExposure.Text,
                    IsFrostResistant = _chkFrostResistant.Checked
                },
                _ => new Succulent
                {
                    HasDrainageHole = _chkDrainage.Checked
                }
            };

            newPlant.Name = _txtName.Text.Trim();
            newPlant.Species = _txtSpecies.Text.Trim();
            newPlant.Location = string.IsNullOrWhiteSpace(_txtLocation.Text) ? "Genel Alan" : _txtLocation.Text.Trim();
            newPlant.BaseWateringIntervalDays = Convert.ToInt32(_numInterval.Value);
            newPlant.LastWateredDate = DateTime.Now;
            newPlant.HealthStatus = _cmbHealth.Text;
            newPlant.Notes = _txtNotes.Text.Trim();

            CreatedPlant = newPlant;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
