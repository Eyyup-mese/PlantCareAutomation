using Microsoft.EntityFrameworkCore;
using PlantCareAutomation.Business.Strategies;
using PlantCareAutomation.DataAccess;
using PlantCareAutomation.Entities;

namespace PlantCareAutomation.Business
{
    public class PlantManager
    {
        private IWateringStrategy _wateringStrategy;

        public PlantManager()
        {
            // Varsayılan strateji olarak mevcut mevsime uygun stratejiyi seç
            _wateringStrategy = GetDefaultStrategyForCurrentMonth();
        }

        public string CurrentStrategyName => _wateringStrategy.StrategyName;

        // Çalışma anında (Runtime) strateji değiştirme (Strategy Pattern gücü)
        public void SetWateringStrategy(IWateringStrategy strategy)
        {
            _wateringStrategy = strategy;
        }

        private static IWateringStrategy GetDefaultStrategyForCurrentMonth()
        {
            int month = DateTime.Now.Month;
            if (month is 6 or 7 or 8) return new SummerWateringStrategy();
            if (month is 12 or 1 or 2) return new WinterWateringStrategy();
            return new StandardWateringStrategy();
        }

        // Aktif stratejiye göre bitkinin sonraki sulama tarihini hesaplar
        public DateTime GetNextWateringDate(Plant plant)
        {
            return _wateringStrategy.CalculateNextDate(plant);
        }

        // Tüm bitkileri bakım geçmişleriyle birlikte getirir
        public List<Plant> GetAllPlants()
        {
            using var context = new PlantCareDbContext();
            return context.Plants
                .Include(p => p.CareLogs)
                .OrderBy(p => p.Name)
                .ToList();
        }

        // Id'ye göre tek bir bitkiyi getirir (Düzenleme formu için)
        public Plant? GetPlantById(int plantId)
        {
            using var context = new PlantCareDbContext();
            return context.Plants
                .Include(p => p.CareLogs)
                .FirstOrDefault(p => p.Id == plantId);
        }

        // Yeni bitki ekler
        public void AddPlant(Plant plant)
        {
            using var context = new PlantCareDbContext();
            context.Plants.Add(plant);
            context.SaveChanges();
        }

        // Mevcut bitkiyi günceller
        public void UpdatePlant(Plant plant)
        {
            using var context = new PlantCareDbContext();
            context.Plants.Update(plant);
            context.SaveChanges();
        }

        // İş Kuralı Motoru: Aktif sulama stratejisine göre gecikme gününü hesaplar
        // ve bitkinin sağlık durumunu otomatik günceller
        public int EvaluateAndSyncHealthStatuses()
        {
            using var context = new PlantCareDbContext();
            var plants = context.Plants.ToList();
            int updatedCount = 0;

            foreach (var plant in plants)
            {
                DateTime nextWater = _wateringStrategy.CalculateNextDate(plant);
                int daysOverdue = (DateTime.Now.Date - nextWater.Date).Days;

                string targetStatus = plant.HealthStatus;

                // Kullanıcı manuel "Tedavi Altında" işaretlemediyse gecikmeye göre otomatik durum ata
                if (plant.HealthStatus != "Tedavi Altında")
                {
                    if (daysOverdue >= 4)
                        targetStatus = "Kritik";
                    else if (daysOverdue >= 1)
                        targetStatus = "Dikkat Gerektiriyor";
                    else
                        targetStatus = "Sağlıklı";
                }

                if (plant.HealthStatus != targetStatus)
                {
                    plant.HealthStatus = targetStatus;
                    updatedCount++;
                }
            }

            if (updatedCount > 0)
            {
                context.SaveChanges();
            }

            return updatedCount;
        }

        // Bitkiyi siler
        public void DeletePlant(int plantId)
        {
            using var context = new PlantCareDbContext();
            var plant = context.Plants.Find(plantId);
            if (plant != null)
            {
                context.Plants.Remove(plant);
                context.SaveChanges();
            }
        }

        // Tek tıkla veya açıklamalı bakım işlemi uygular ve geçmişe kaydeder
        public void RecordCareAction(int plantId, string actionType, string? description = null)
        {
            using var context = new PlantCareDbContext();
            var plant = context.Plants.Find(plantId);
            if (plant == null) return;

            if (actionType == "Sulama")
            {
                plant.LastWateredDate = DateTime.Now;
            }

            var log = new CareLog
            {
                PlantId = plantId,
                ActionType = actionType,
                ActionDate = DateTime.Now,
                Description = string.IsNullOrWhiteSpace(description)
                    ? $"{actionType} işlemi uygulandı."
                    : description
            };

            context.CareLogs.Add(log);
            context.SaveChanges();
        }

        // Belirli bir bitkinin bakım geçmişini getirir
        public List<CareLog> GetCareLogsByPlant(int plantId)
        {
            using var context = new PlantCareDbContext();
            return context.CareLogs
                .Where(c => c.PlantId == plantId)
                .OrderByDescending(c => c.ActionDate)
                .ToList();
        }

        // Analitik grafikleri için tüm bitkilerin bakım kayıtlarını getirir
        public List<CareLog> GetAllCareLogs()
        {
            using var context = new PlantCareDbContext();
            return context.CareLogs
                .Include(c => c.Plant)
                .OrderByDescending(c => c.ActionDate)
                .ToList();
        }

        // Uygulama ilk açıldığında veritabanı boşsa 4 örnek bitki ve bakım kaydı ekler
        public void SeedInitialDataIfEmpty()
        {
            using var context = new PlantCareDbContext();
            context.Database.Migrate();

            if (context.Plants.Any()) return;

            var samplePlants = new List<Plant>
            {
                new IndoorPlant
                {
                    Name = "Salon Monstera",
                    Species = "Monstera Deliciosa",
                    Location = "Salon Pencere Önü",
                    LastWateredDate = DateTime.Now.AddDays(-6),
                    BaseWateringIntervalDays = 5,
                    RequiresMisting = true,
                    IdealHumidityPercent = 65,
                    HealthStatus = "Sağlıklı",
                    Notes = "Dolaylı gün ışığını seviyor, haftada iki kez yapraklara su püskürtülmeli."
                },
                new OutdoorPlant
                {
                    Name = "Teras Lavantası",
                    Species = "Lavandula Angustifolia",
                    Location = "Güney Balkon",
                    LastWateredDate = DateTime.Now.AddDays(-2),
                    BaseWateringIntervalDays = 4,
                    SunExposure = "Tam Güneş",
                    IsFrostResistant = true,
                    HealthStatus = "Sağlıklı",
                    Notes = "Toprağı tamamen kurumadan sulanmamalı, bol güneş ister."
                },
                new Succulent
                {
                    Name = "Çalışma Masası Echeveria",
                    Species = "Echeveria Elegans",
                    Location = "Çalışma Odası",
                    LastWateredDate = DateTime.Now.AddDays(-12),
                    BaseWateringIntervalDays = 10,
                    HasDrainageHole = false,
                    HealthStatus = "Dikkat Gerektiriyor",
                    Notes = "Drenaj deliği olmadığı için aşırı sulamadan kaçınılmalı."
                },
                new IndoorPlant
                {
                    Name = "Paşa Kılıcı",
                    Species = "Sansevieria Trifasciata",
                    Location = "Koridor",
                    LastWateredDate = DateTime.Now.AddDays(-1),
                    BaseWateringIntervalDays = 14,
                    RequiresMisting = false,
                    IdealHumidityPercent = 45,
                    HealthStatus = "Sağlıklı",
                    Notes = "Düşük ışığa ve susuzluğa oldukça dayanıklı."
                }
            };

            context.Plants.AddRange(samplePlants);
            context.SaveChanges();

            context.CareLogs.Add(new CareLog
            {
                PlantId = samplePlants[0].Id,
                ActionType = "Gübreleme",
                ActionDate = DateTime.Now.AddDays(-10),
                Description = "Sıvı yeşil yapraklı bitki besini verildi."
            });
            context.SaveChanges();
        }

        // Filtreleme ve grafik testleri için zengin demo veri seti yükler
        public int LoadExtendedDemoData()
        {
            using var context = new PlantCareDbContext();
            var existingNames = context.Plants.Select(p => p.Name).ToHashSet();

            var extraPlants = new List<Plant>
            {
                new IndoorPlant
                {
                    Name = "Areka Palmiyesi",
                    Species = "Dypsis Lutescens",
                    Location = "Salon Köşesi",
                    LastWateredDate = DateTime.Now.AddDays(-5),
                    BaseWateringIntervalDays = 4,
                    RequiresMisting = true,
                    IdealHumidityPercent = 60,
                    HealthStatus = "Dikkat Gerektiriyor",
                    Notes = "Kuru havada yaprak uçları kahverengileşebilir."
                },
                new IndoorPlant
                {
                    Name = "Barış Çiçeği",
                    Species = "Spathiphyllum Wallisii",
                    Location = "Yatak Odası",
                    LastWateredDate = DateTime.Now.AddDays(-2),
                    BaseWateringIntervalDays = 5,
                    RequiresMisting = true,
                    IdealHumidityPercent = 70,
                    HealthStatus = "Sağlıklı",
                    Notes = "Susadığında yapraklarını hafifçe aşağı eğer."
                },
                new OutdoorPlant
                {
                    Name = "Balkon Biberiyesi",
                    Species = "Salvia Rosmarinus",
                    Location = "Güney Balkon",
                    LastWateredDate = DateTime.Now.AddDays(-6),
                    BaseWateringIntervalDays = 3,
                    SunExposure = "Tam Güneş",
                    IsFrostResistant = true,
                    HealthStatus = "Kritik",
                    Notes = "Hava sirkülasyonu yüksek güneşli alan sever."
                },
                new OutdoorPlant
                {
                    Name = "Ortanca Çalısı",
                    Species = "Hydrangea Macrophylla",
                    Location = "Kuzey Teras",
                    LastWateredDate = DateTime.Now.AddDays(-1),
                    BaseWateringIntervalDays = 3,
                    SunExposure = "Yarı Gölge",
                    IsFrostResistant = false,
                    HealthStatus = "Sağlıklı",
                    Notes = "Öğle güneşinden korunmalı, nemli toprak sever."
                },
                new Succulent
                {
                    Name = "Aloe Vera",
                    Species = "Aloe Barbadensis Miller",
                    Location = "Mutfak Penceresi",
                    LastWateredDate = DateTime.Now.AddDays(-8),
                    BaseWateringIntervalDays = 12,
                    HasDrainageHole = true,
                    HealthStatus = "Sağlıklı",
                    Notes = "Aydınlık pencere önü ve geçirgen kaktüs toprağı ister."
                },
                new Succulent
                {
                    Name = "Tavşan Kulağı Kaktüs",
                    Species = "Opuntia Microdasys",
                    Location = "Çalışma Odası",
                    LastWateredDate = DateTime.Now.AddDays(-15),
                    BaseWateringIntervalDays = 14,
                    HasDrainageHole = true,
                    HealthStatus = "Sağlıklı",
                    Notes = "Kışın neredeyse hiç sulama istemez."
                }
            };

            var toAdd = extraPlants.Where(p => !existingNames.Contains(p.Name)).ToList();
            if (toAdd.Count == 0) return 0;

            context.Plants.AddRange(toAdd);
            context.SaveChanges();

            foreach (var plant in toAdd)
            {
                context.CareLogs.Add(new CareLog
                {
                    PlantId = plant.Id,
                    ActionType = "Sulama",
                    ActionDate = plant.LastWateredDate,
                    Description = "Rutin sulama tamamlandı."
                });
            }
            context.SaveChanges();

            return toAdd.Count;
        }
    }
}