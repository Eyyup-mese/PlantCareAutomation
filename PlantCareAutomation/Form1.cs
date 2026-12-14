using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using PlantCareAutomation.Business;
using PlantCareAutomation.Business.Strategies;
using PlantCareAutomation.Entities;

namespace PlantCareAutomation
{
    public partial class Form1 : XtraForm
    {
        private readonly PlantManager _plantManager = new PlantManager();

        // Ana Arayüz Bileşenleri
        private GridControl _gridPlants = null!;
        private GridView _gridViewPlants = null!;
        private GridControl _gridLogs = null!;
        private GridView _gridViewLogs = null!;
        private ChartControl _chartDistribution = null!;
        private ComboBoxEdit _cmbSeasonStrategy = null!;
        private LabelControl _lblSummaryStats = null!;
        private MemoEdit _txtSymptom = null!;
        private MemoEdit _txtAiResult = null!;
        private TextEdit _txtApiKey = null!;
        private SimpleButton _btnAskAi = null!;

        public Form1()
        {
            InitializeComponent();
            SetupModernDashboardUI();
        }

        private void Form1_Load(object? sender, EventArgs e)
        {
            _plantManager.SeedInitialDataIfEmpty();
            RefreshPlantGrid();
        }

        private void SetupModernDashboardUI()
        {
            Text = "Akıllı Bitki Bakım ve Takip Otomasyonu (OOP + DevExpress + Gemini AI)";
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1200, 740);
            StartPosition = FormStartPosition.CenterScreen;

            Controls.Clear();

            // 1. ÜST ARAÇ ÇUBUĞU (Otomatik hizalı FlowLayoutPanel ile çakışmasız düzen)
            var topPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 56,
                Padding = new Padding(12, 11, 12, 8),
                WrapContents = false,
                AutoScroll = true
            };

            var lblSeason = new LabelControl
            {
                Text = "Mevsim Stratejisi:",
                AutoSizeMode = LabelAutoSizeMode.Default,
                Margin = new Padding(0, 7, 8, 0),
                Appearance = { Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) }
            };

            _cmbSeasonStrategy = new ComboBoxEdit
            {
                Size = new Size(240, 28),
                Margin = new Padding(0, 2, 16, 0)
            };
            _cmbSeasonStrategy.Properties.Items.AddRange(new object[]
            {
                "Standart Mevsim (Bahar / Sonbahar)",
                "Yaz Modu (Sık Sulama)",
                "Kış Modu (Seyrek Sulama)"
            });
            _cmbSeasonStrategy.SelectedItem = _plantManager.CurrentStrategyName;
            _cmbSeasonStrategy.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            _cmbSeasonStrategy.SelectedIndexChanged += CmbSeasonStrategy_SelectedIndexChanged;

            var btnAddPlant = new SimpleButton
            {
                Text = "+ Yeni Bitki Ekle",
                Size = new Size(135, 32),
                Margin = new Padding(0, 0, 8, 0),
                Appearance = { BackColor = Color.FromArgb(46, 125, 50), ForeColor = Color.White, Font = new Font("Segoe UI", 9f, FontStyle.Bold) }
            };
            btnAddPlant.Click += BtnAddPlant_Click;

            var btnEditPlant = new SimpleButton
            {
                Text = "✏ Düzenle",
                Size = new Size(105, 32),
                Margin = new Padding(0, 0, 8, 0)
            };
            btnEditPlant.Click += (s, e) => OpenEditPlantDialog();

            var btnWaterNow = new SimpleButton
            {
                Text = "💧 Sulama Yap",
                Size = new Size(125, 32),
                Margin = new Padding(0, 0, 8, 0)
            };
            btnWaterNow.Click += (s, e) => ExecuteCareAction("Sulama");

            var btnFertilize = new SimpleButton
            {
                Text = "🌱 Gübrele",
                Size = new Size(110, 32),
                Margin = new Padding(0, 0, 8, 0)
            };
            btnFertilize.Click += (s, e) => ExecuteCareAction("Gübreleme");

            var btnDeletePlant = new SimpleButton
            {
                Text = "🗑 Sil",
                Size = new Size(85, 32),
                Margin = new Padding(0, 0, 8, 0)
            };
            btnDeletePlant.Click += BtnDeletePlant_Click;

            var btnExportExcel = new SimpleButton
            {
                Text = "📊 Excel Aktar",
                Size = new Size(120, 32),
                Margin = new Padding(0, 0, 8, 0)
            };
            btnExportExcel.Click += BtnExportExcel_Click;

            topPanel.Controls.AddRange(new Control[]
            {
                lblSeason, _cmbSeasonStrategy, btnAddPlant, btnEditPlant, btnWaterNow, btnFertilize, btnDeletePlant, btnExportExcel
            });

            // 2. ALT DURUM BARI (Canlı İstatistik Özeti)
            var bottomPanel = new PanelControl
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                Padding = new Padding(12, 6, 12, 6)
            };
            _lblSummaryStats = new LabelControl
            {
                Dock = DockStyle.Fill,
                Appearance = { Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) }
            };
            bottomPanel.Controls.Add(_lblSummaryStats);

            // 3. ANA BÖLÜNMÜŞ GÖVDE (Sol: Bitki Listesi | Sağ: AI Doktoru + Grafik + Bakım Geçmişi)
            var splitMain = new SplitContainerControl
            {
                Dock = DockStyle.Fill,
                FixedPanel = SplitFixedPanel.Panel2,
                SplitterPosition = 470
            };

            // SOL PANEL: DevExpress GridControl (Bitki Envanteri)
            _gridPlants = new GridControl { Dock = DockStyle.Fill };
            _gridViewPlants = new GridView(_gridPlants);
            _gridPlants.MainView = _gridViewPlants;
            _gridViewPlants.OptionsBehavior.Editable = false;
            _gridViewPlants.OptionsView.ShowGroupPanel = false;
            _gridViewPlants.OptionsView.EnableAppearanceEvenRow = true;
            _gridViewPlants.RowStyle += GridViewPlants_RowStyle;
            _gridViewPlants.FocusedRowChanged += (s, e) => LoadSelectedPlantLogs();
            _gridViewPlants.DoubleClick += (s, e) => OpenEditPlantDialog();
            splitMain.Panel1.Controls.Add(_gridPlants);

            // SAĞ PANEL: Üstte AI Doktoru, Ortada Grafik, Altta Bakım Geçmişi
            var rightLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1,
                Padding = new Padding(6)
            };
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 44f)); // Gemini AI Paneli
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 30f)); // DevExpress ChartControl
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 26f)); // CareLogs Tablosu

            // Sağ-Üst: Gemini AI Bitki Doktoru Kutusu
            var grpAi = new GroupControl
            {
                Text = "🤖 Gemini AI Bitki Doktoru ve Bakım Asistanı",
                Dock = DockStyle.Fill,
                Padding = new Padding(8)
            };

            var aiTopRow = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 32,
                ColumnCount = 2,
                RowCount = 1
            };
            aiTopRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68f));
            aiTopRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));

            _txtApiKey = new TextEdit { Dock = DockStyle.Fill };
            _txtApiKey.Properties.NullValuePrompt = "Gemini API Key (Opsiyonel)";
            _txtApiKey.Properties.PasswordChar = '*';

            _btnAskAi = new SimpleButton
            {
                Text = "AI Teşhis & Öneri Al",
                Dock = DockStyle.Fill,
                Margin = new Padding(6, 0, 0, 0),
                Appearance = { BackColor = Color.FromArgb(25, 118, 210), ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) }
            };
            _btnAskAi.Click += BtnAskAi_Click;

            aiTopRow.Controls.Add(_txtApiKey, 0, 0);
            aiTopRow.Controls.Add(_btnAskAi, 1, 0);

            _txtSymptom = new MemoEdit
            {
                Dock = DockStyle.Top,
                Height = 52
            };
            _txtSymptom.Properties.NullValuePrompt = "Gözlemlenen belirtiyi yazın (Örn: Alt yapraklarda sararma ve uçlarda kuruma var)...";

            _txtAiResult = new MemoEdit
            {
                Dock = DockStyle.Fill
            };
            _txtAiResult.Properties.ReadOnly = true;
            _txtAiResult.Properties.NullValuePrompt = "AI teşhis ve bakım reçetesi burada görüntülenecek...";

            grpAi.Controls.Add(_txtAiResult);
            grpAi.Controls.Add(_txtSymptom);
            grpAi.Controls.Add(aiTopRow);

            // Sağ-Orta: DevExpress ChartControl (Kategori Dağılımı)
            _chartDistribution = new ChartControl { Dock = DockStyle.Fill };
            _chartDistribution.Titles.Add(new ChartTitle { Text = "Bitki Kategori Dağılımı", Font = new Font("Segoe UI", 10f, FontStyle.Bold) });

            // Sağ-Alt: Seçili Bitkinin Bakım Geçmişi (CareLogs)
            var grpLogs = new GroupControl
            {
                Text = "📋 Seçili Bitkinin Bakım Geçmişi (CareLogs)",
                Dock = DockStyle.Fill
            };
            _gridLogs = new GridControl { Dock = DockStyle.Fill };
            _gridViewLogs = new GridView(_gridLogs);
            _gridLogs.MainView = _gridViewLogs;
            _gridViewLogs.OptionsBehavior.Editable = false;
            _gridViewLogs.OptionsView.ShowGroupPanel = false;
            grpLogs.Controls.Add(_gridLogs);

            rightLayout.Controls.Add(grpAi, 0, 0);
            rightLayout.Controls.Add(_chartDistribution, 0, 1);
            rightLayout.Controls.Add(grpLogs, 0, 2);

            splitMain.Panel2.Controls.Add(rightLayout);

            Controls.Add(splitMain);
            Controls.Add(topPanel);
            Controls.Add(bottomPanel);

            Load += Form1_Load;
        }

        private void RefreshPlantGrid()
        {
            _plantManager.EvaluateAndSyncHealthStatuses();

            var plants = _plantManager.GetAllPlants();

            var displayList = plants.Select(p =>
            {
                DateTime nextWater = _plantManager.GetNextWateringDate(p);
                int daysLeft = (nextWater.Date - DateTime.Now.Date).Days;
                string statusText = daysLeft < 0
                    ? $"GECİKTİ ({Math.Abs(daysLeft)} gün)"
                    : daysLeft == 0 ? "BUGÜN SULANMALI" : $"{daysLeft} gün kaldı";

                return new PlantDisplayDto
                {
                    Id = p.Id,
                    Ad = p.Name,
                    Tur = p.Species,
                    Kategori = p switch
                    {
                        IndoorPlant => "İç Mekan",
                        OutdoorPlant => "Dış Mekan",
                        Succulent => "Sukulent",
                        _ => "Diğer"
                    },
                    Konum = p.Location,
                    BiyolojikProfil = p.GetCareSummary(),
                    SonSulama = p.LastWateredDate.ToString("dd.MM.yyyy"),
                    SonrakiSulama = nextWater.ToString("dd.MM.yyyy"),
                    SulamaDurumu = statusText,
                    Saglik = p.HealthStatus,
                    KalanGun = daysLeft
                };
            }).ToList();

            _gridPlants.DataSource = displayList;
            _gridViewPlants.PopulateColumns();

            if (_gridViewPlants.Columns["Id"] != null) _gridViewPlants.Columns["Id"].Visible = false;
            if (_gridViewPlants.Columns["KalanGun"] != null) _gridViewPlants.Columns["KalanGun"].Visible = false;
            _gridViewPlants.BestFitColumns();

            int overdueCount = displayList.Count(x => x.KalanGun < 0);
            int todayCount = displayList.Count(x => x.KalanGun == 0);
            _lblSummaryStats.Text =
                $"Toplam Bitki: {displayList.Count}   |   " +
                $"Sulaması Geciken: {overdueCount}   |   " +
                $"Bugün Sulanacak: {todayCount}   |   " +
                $"Aktif Algoritma: {_plantManager.CurrentStrategyName}";

            UpdateCategoryChart(displayList);
            LoadSelectedPlantLogs();
        }

        private void UpdateCategoryChart(List<PlantDisplayDto> items)
        {
            _chartDistribution.Series.Clear();
            var series = new Series("Kategoriler", ViewType.Pie);

            var grouped = items.GroupBy(x => x.Kategori)
                .Select(g => new SeriesPoint(g.Key, g.Count()))
                .ToArray();

            series.Points.AddRange(grouped);
            series.Label.TextPattern = "{A}: {V} ({VP:P0})";
            _chartDistribution.Series.Add(series);
            _chartDistribution.Legend.Visibility = DevExpress.Utils.DefaultBoolean.True;
        }

        private void GridViewPlants_RowStyle(object sender, RowStyleEventArgs e)
        {
            if (e.RowHandle < 0) return;
            if (_gridViewPlants.GetRow(e.RowHandle) is PlantDisplayDto row)
            {
                if (row.KalanGun < 0)
                {
                    e.Appearance.BackColor = Color.FromArgb(255, 235, 238);
                    e.Appearance.ForeColor = Color.DarkRed;
                }
                else if (row.KalanGun == 0)
                {
                    e.Appearance.BackColor = Color.FromArgb(255, 248, 225);
                }
            }
        }

        private PlantDisplayDto? GetSelectedPlantDto()
        {
            return _gridViewPlants.GetFocusedRow() as PlantDisplayDto;
        }

        private void LoadSelectedPlantLogs()
        {
            var selected = GetSelectedPlantDto();
            if (selected == null)
            {
                _gridLogs.DataSource = null;
                return;
            }

            var logs = _plantManager.GetCareLogsByPlant(selected.Id)
                .Select(l => new
                {
                    Islem = l.ActionType,
                    Tarih = l.ActionDate.ToString("dd.MM.yyyy HH:mm"),
                    Aciklama = l.Description
                }).ToList();

            _gridLogs.DataSource = logs;
            _gridViewLogs.PopulateColumns();
            _gridViewLogs.BestFitColumns();
        }

        private void CmbSeasonStrategy_SelectedIndexChanged(object? sender, EventArgs e)
        {
            string selected = _cmbSeasonStrategy.SelectedItem?.ToString() ?? "";
            if (selected.StartsWith("Yaz"))
                _plantManager.SetWateringStrategy(new SummerWateringStrategy());
            else if (selected.StartsWith("Kış"))
                _plantManager.SetWateringStrategy(new WinterWateringStrategy());
            else
                _plantManager.SetWateringStrategy(new StandardWateringStrategy());

            RefreshPlantGrid();
        }

        private void ExecuteCareAction(string actionType)
        {
            var selected = GetSelectedPlantDto();
            if (selected == null)
            {
                XtraMessageBox.Show("Lütfen önce tablodan bir bitki seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _plantManager.RecordCareAction(selected.Id, actionType);
            RefreshPlantGrid();
            XtraMessageBox.Show($"{selected.Ad} için '{actionType}' kaydı başarıyla işlendi.", "Bakım Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnDeletePlant_Click(object? sender, EventArgs e)
        {
            var selected = GetSelectedPlantDto();
            if (selected == null) return;

            var confirm = XtraMessageBox.Show($"'{selected.Ad}' adlı bitkiyi ve tüm bakım geçmişini silmek istediğinize emin misiniz?",
                "Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirm == DialogResult.Yes)
            {
                _plantManager.DeletePlant(selected.Id);
                RefreshPlantGrid();
            }
        }

        private void BtnAddPlant_Click(object? sender, EventArgs e)
        {
            using var addForm = new UI.AddPlantForm();
            if (addForm.ShowDialog(this) == DialogResult.OK && addForm.CreatedPlant != null)
            {
                _plantManager.AddPlant(addForm.CreatedPlant);
                RefreshPlantGrid();
            }
        }

        private void OpenEditPlantDialog()
        {
            var selected = GetSelectedPlantDto();
            if (selected == null)
            {
                XtraMessageBox.Show("Lütfen düzenlemek istediğiniz bitkiyi tablodan seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var plant = _plantManager.GetPlantById(selected.Id);
            if (plant == null) return;

            using var editForm = new UI.EditPlantForm(plant);
            if (editForm.ShowDialog(this) == DialogResult.OK)
            {
                _plantManager.UpdatePlant(editForm.TargetPlant);
                RefreshPlantGrid();
            }
        }

        private void BtnExportExcel_Click(object? sender, EventArgs e)
        {
            using var sfd = new SaveFileDialog
            {
                Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
                FileName = $"Bitki_Bakim_Raporu_{DateTime.Now:yyyyMMdd}.xlsx"
            };

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                _gridPlants.ExportToXlsx(sfd.FileName);
                XtraMessageBox.Show("Envanter raporu Excel olarak başarıyla kaydedildi.", "Dışa Aktarım", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private async void BtnAskAi_Click(object? sender, EventArgs e)
        {
            var selected = GetSelectedPlantDto();
            if (selected == null)
            {
                XtraMessageBox.Show("Lütfen analiz edilecek bitkiyi tablodan seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var plant = _plantManager.GetAllPlants().FirstOrDefault(p => p.Id == selected.Id);
            if (plant == null) return;

            _btnAskAi.Enabled = false;
            _txtAiResult.Text = "Gemini AI bitki verilerini analiz ediyor, lütfen bekleyin...";

            try
            {
                var geminiService = new GeminiService(_txtApiKey.Text);
                string advice = await geminiService.DiagnoseAndAdviseAsync(plant, _txtSymptom.Text);
                _txtAiResult.Text = advice;
            }
            finally
            {
                _btnAskAi.Enabled = true;
            }
        }

        private class PlantDisplayDto
        {
            public int Id { get; set; }
            public string Ad { get; set; } = string.Empty;
            public string Tur { get; set; } = string.Empty;
            public string Kategori { get; set; } = string.Empty;
            public string Konum { get; set; } = string.Empty;
            public string BiyolojikProfil { get; set; } = string.Empty;
            public string SonSulama { get; set; } = string.Empty;
            public string SonrakiSulama { get; set; } = string.Empty;
            public string SulamaDurumu { get; set; } = string.Empty;
            public string Saglik { get; set; } = string.Empty;
            public int KalanGun { get; set; }
        }
    }
}