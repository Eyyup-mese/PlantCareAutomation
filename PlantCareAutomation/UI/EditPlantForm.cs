using System;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using PlantCareAutomation.Entities;

namespace PlantCareAutomation.UI
{
    public class EditPlantForm : XtraForm
    {
        public Plant TargetPlant { get; }

        private TextEdit _txtCategoryInfo = null!;
        private TextEdit _txtName = null!;
        private TextEdit _txtSpecies = null!;
        private TextEdit _txtLocation = null!;
        private SpinEdit _numInterval = null!;
        private DateEdit _dtLastWatered = null!;
        private ComboBoxEdit _cmbHealth = null!;
        private MemoEdit _txtNotes = null!;

        // Kategoriye özel alanlar
        private GroupControl _grpSpecific = null!;
        private CheckEdit _chkMisting = null!;
        private SpinEdit _numHumidity = null!;
        private ComboBoxEdit _cmbSunExposure = null!;
        private CheckEdit _chkFrostResistant = null!;
        private CheckEdit _chkDrainage = null!;

        public EditPlantForm(Plant plant)
        {
            TargetPlant = plant;
            BuildFormUI();
            PopulateExistingValues();
        }

        private void BuildFormUI()
        {
            Text = $"Bitki Düzenle - {TargetPlant.Name}";
            Size = new Size(460, 560);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;

            int y = 20;

            AddLabel("OOP Sınıf Türü (Salt Okunur):", 20, y);
            _txtCategoryInfo = new TextEdit { Location = new Point(210, y - 3), Size = new Size(210, 24) };
            _txtCategoryInfo.Properties.ReadOnly = true;
            Controls.Add(_txtCategoryInfo);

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
            _numInterval = new SpinEdit { Location = new Point(210, y - 3), Size = new Size(210, 24) };
            _numInterval.Properties.MinValue = 1;
            _numInterval.Properties.MaxValue = 60;
            _numInterval.Properties.IsFloatValue = false;
            Controls.Add(_numInterval);

            y += 38;
            AddLabel("Son Sulama Tarihi:", 20, y);
            _dtLastWatered = new DateEdit { Location = new Point(210, y - 3), Size = new Size(210, 24) };
            Controls.Add(_dtLastWatered);

            y += 38;
            AddLabel("Sağlık Durumu:", 20, y);
            _cmbHealth = new ComboBoxEdit { Location = new Point(210, y - 3), Size = new Size(210, 24) };
            _cmbHealth.Properties.Items.AddRange(new object[] { "Sağlıklı", "Dikkat Gerektiriyor", "Kritik", "Tedavi Altında" });
            Controls.Add(_cmbHealth);

            y += 42;
            _grpSpecific = new GroupControl
            {
                Text = "Kategoriye Özel Biyolojik Özellikler",
                Location = new Point(20, y),
                Size = new Size(400, 95)
            };

            // Indoor kontrolleri
            _chkMisting = new CheckEdit { Text = "Yaprak Püskürtme Gerektirir", Location = new Point(15, 28), Size = new Size(200, 22), Visible = false };
            _numHumidity = new SpinEdit { Location = new Point(290, 28), Size = new Size(90, 22), Visible = false };
            _numHumidity.Properties.MinValue = 10;
            _numHumidity.Properties.MaxValue = 100;
            _numHumidity.Properties.IsFloatValue = false;
            var lblHum = new LabelControl { Text = "İdeal Nem (%):", Location = new Point(210, 31), Visible = TargetPlant is IndoorPlant };

            // Outdoor kontrolleri
            _cmbSunExposure = new ComboBoxEdit { Location = new Point(15, 28), Size = new Size(165, 22), Visible = false };
            _cmbSunExposure.Properties.Items.AddRange(new object[] { "Tam Güneş", "Yarı Gölge", "Gölge" });
            _chkFrostResistant = new CheckEdit { Text = "Dona Dayanıklı", Location = new Point(200, 28), Size = new Size(160, 22), Visible = false };

            // Succulent kontrolleri
            _chkDrainage = new CheckEdit { Text = "Saksıda Drenaj Deliği Var", Location = new Point(15, 28), Size = new Size(250, 22), Visible = false };

            _grpSpecific.Controls.AddRange(new Control[] { _chkMisting, lblHum, _numHumidity, _cmbSunExposure, _chkFrostResistant, _chkDrainage });
            Controls.Add(_grpSpecific);

            y += 108;
            AddLabel("Bakım Notları:", 20, y);
            _txtNotes = new MemoEdit { Location = new Point(210, y - 3), Size = new Size(210, 56) };
            Controls.Add(_txtNotes);

            var btnSave = new SimpleButton
            {
                Text = "Değişiklikleri Kaydet",
                Location = new Point(175, 470),
                Size = new Size(145, 32),
                Appearance = { BackColor = Color.FromArgb(25, 118, 210), ForeColor = Color.White, Font = new Font("Segoe UI", 9f, FontStyle.Bold) }
            };
            btnSave.Click += BtnSave_Click;

            var btnCancel = new SimpleButton
            {
                Text = "İptal",
                Location = new Point(330, 470),
                Size = new Size(90, 32)
            };
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.Add(btnSave);
            Controls.Add(btnCancel);
        }

        private void PopulateExistingValues()
        {
            _txtName.Text = TargetPlant.Name;
            _txtSpecies.Text = TargetPlant.Species;
            _txtLocation.Text = TargetPlant.Location;
            _numInterval.Value = TargetPlant.BaseWateringIntervalDays;
            _dtLastWatered.DateTime = TargetPlant.LastWateredDate;
            _cmbHealth.Text = TargetPlant.HealthStatus;
            _txtNotes.Text = TargetPlant.Notes ?? string.Empty;

            if (TargetPlant is IndoorPlant indoor)
            {
                _txtCategoryInfo.Text = "İç Mekan (IndoorPlant)";
                _chkMisting.Visible = true;
                _numHumidity.Visible = true;
                _chkMisting.Checked = indoor.RequiresMisting;
                _numHumidity.Value = indoor.IdealHumidityPercent;
            }
            else if (TargetPlant is OutdoorPlant outdoor)
            {
                _txtCategoryInfo.Text = "Dış Mekan (OutdoorPlant)";
                _cmbSunExposure.Visible = true;
                _chkFrostResistant.Visible = true;
                _cmbSunExposure.Text = outdoor.SunExposure;
                _chkFrostResistant.Checked = outdoor.IsFrostResistant;
            }
            else if (TargetPlant is Succulent succulent)
            {
                _txtCategoryInfo.Text = "Sukulent (Succulent)";
                _chkDrainage.Visible = true;
                _chkDrainage.Checked = succulent.HasDrainageHole;
            }
        }

        private void AddLabel(string text, int x, int y)
        {
            Controls.Add(new LabelControl { Text = text, Location = new Point(x, y) });
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtName.Text) || string.IsNullOrWhiteSpace(_txtSpecies.Text))
            {
                XtraMessageBox.Show("Bitki Adı ve Botanik Türü alanları boş bırakılamaz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            TargetPlant.Name = _txtName.Text.Trim();
            TargetPlant.Species = _txtSpecies.Text.Trim();
            TargetPlant.Location = string.IsNullOrWhiteSpace(_txtLocation.Text) ? "Genel Alan" : _txtLocation.Text.Trim();
            TargetPlant.BaseWateringIntervalDays = Convert.ToInt32(_numInterval.Value);
            TargetPlant.LastWateredDate = _dtLastWatered.DateTime;
            TargetPlant.HealthStatus = _cmbHealth.Text;
            TargetPlant.Notes = _txtNotes.Text.Trim();

            if (TargetPlant is IndoorPlant indoor)
            {
                indoor.RequiresMisting = _chkMisting.Checked;
                indoor.IdealHumidityPercent = Convert.ToInt32(_numHumidity.Value);
            }
            else if (TargetPlant is OutdoorPlant outdoor)
            {
                outdoor.SunExposure = _cmbSunExposure.Text;
                outdoor.IsFrostResistant = _chkFrostResistant.Checked;
            }
            else if (TargetPlant is Succulent succulent)
            {
                succulent.HasDrainageHole = _chkDrainage.Checked;
            }

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
