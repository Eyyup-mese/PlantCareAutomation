using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using PlantCareAutomation.Business;

namespace PlantCareAutomation.UI
{
    public class AnalyticsForm : XtraForm
    {
        private readonly PlantManager _plantManager;

        public AnalyticsForm(PlantManager plantManager)
        {
            _plantManager = plantManager;
            BuildAnalyticsUI();
        }

        private void BuildAnalyticsUI()
        {
            Text = "Bitki Bakım Analitiği ve İstatistik Raporu (DevExpress Charts)";
            Size = new Size(1020, 660);
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(860, 560);

            var plants = _plantManager.GetAllPlants();
            var logs = _plantManager.GetAllCareLogs();

            // Üst Özet Kartları
            var topSummary = new PanelControl
            {
                Dock = DockStyle.Top,
                Height = 52,
                Padding = new Padding(12, 10, 12, 8)
            };

            var lblStats = new LabelControl
            {
                Dock = DockStyle.Fill,
                Appearance = { Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = Color.FromArgb(30, 60, 90) },
                Text = $"Toplam Bitki: {plants.Count}   |   Toplam Bakım Kaydı: {logs.Count}   |   " +
                       $"Sağlıklı: {plants.Count(p => p.HealthStatus == "Sağlıklı")}   |   " +
                       $"Dikkat / Kritik: {plants.Count(p => p.HealthStatus is "Dikkat Gerektiriyor" or "Kritik")}"
            };
            topSummary.Controls.Add(lblStats);

            // Ana Izgara Düzeni: Üstte 2 Grafik, Altta Özet Tablosu
            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 2,
                Padding = new Padding(10)
            };
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 58f));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 42f));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));

            // 1. Grafik: Bakım Türlerine Göre İşlem Sayısı (Bar Chart)
            var chartActions = new ChartControl { Dock = DockStyle.Fill };
            chartActions.Titles.Add(new ChartTitle
            {
                Text = "Uygulanan Bakım İşlemleri Dağılımı",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold)
            });

            var actionSeries = new Series("İşlem Sayısı", ViewType.Bar);
            var actionGroups = logs.GroupBy(l => l.ActionType)
                .OrderByDescending(g => g.Count())
                .Select(g => new SeriesPoint(g.Key, g.Count()))
                .ToArray();

            actionSeries.Points.AddRange(actionGroups);
            actionSeries.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True;
            chartActions.Series.Add(actionSeries);
            chartActions.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;

            // 2. Grafik: Sağlık Durumu Dağılımı (Doughnut Chart)
            var chartHealth = new ChartControl { Dock = DockStyle.Fill };
            chartHealth.Titles.Add(new ChartTitle
            {
                Text = "Envanter Sağlık Durumu Oranları",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold)
            });

            var healthSeries = new Series("Sağlık", ViewType.Doughnut);
            var healthGroups = plants.GroupBy(p => p.HealthStatus)
                .Select(g => new SeriesPoint(g.Key, g.Count()))
                .ToArray();

            healthSeries.Points.AddRange(healthGroups);
            healthSeries.Label.TextPattern = "{A}: {V} ({VP:P0})";
            chartHealth.Series.Add(healthSeries);
            chartHealth.Legend.Visibility = DevExpress.Utils.DefaultBoolean.True;

            // 3. Alt Tablo: Bitki Bazlı Bakım Yoğunluğu
            var grpTopPlants = new GroupControl
            {
                Text = "📋 Bitki Bazlı Bakım Yoğunluğu Özeti",
                Dock = DockStyle.Fill
            };
            mainLayout.SetColumnSpan(grpTopPlants, 2);

            var gridRanking = new GridControl { Dock = DockStyle.Fill };
            var gridView = new GridView(gridRanking);
            gridRanking.MainView = gridView;
            gridView.OptionsBehavior.Editable = false;
            gridView.OptionsView.ShowGroupPanel = false;

            var rankingData = plants.Select(p => new
            {
                BitkiAdi = p.Name,
                Tur = p.Species,
                Konum = p.Location,
                SaglikDurumu = p.HealthStatus,
                ToplamBakimSayisi = logs.Count(l => l.PlantId == p.Id),
                SonSulama = p.LastWateredDate.ToString("dd.MM.yyyy")
            })
            .OrderByDescending(x => x.ToplamBakimSayisi)
            .ThenBy(x => x.BitkiAdi)
            .ToList();

            gridRanking.DataSource = rankingData;
            gridView.PopulateColumns();
            gridView.BestFitColumns();
            grpTopPlants.Controls.Add(gridRanking);

            mainLayout.Controls.Add(chartActions, 0, 0);
            mainLayout.Controls.Add(chartHealth, 1, 0);
            mainLayout.Controls.Add(grpTopPlants, 0, 1);

            // Alt Kapat / PDF Buton Şeridi
            var bottomBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 46,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(10, 7, 12, 7)
            };

            var btnClose = new SimpleButton { Text = "Kapat", Size = new Size(90, 30), Margin = new Padding(6, 0, 0, 0) };
            btnClose.Click += (s, e) => Close();

            var btnPrintSummary = new SimpleButton
            {
                Text = "🖨 Özet Tabloyu Yazdır / PDF",
                Size = new Size(185, 30),
                Appearance = { BackColor = Color.FromArgb(25, 118, 210), ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) }
            };
            btnPrintSummary.Click += (s, e) => gridRanking.ShowRibbonPrintPreview();

            bottomBar.Controls.AddRange(new Control[] { btnClose, btnPrintSummary });

            Controls.Add(mainLayout);
            Controls.Add(topSummary);
            Controls.Add(bottomBar);
        }
    }
}
