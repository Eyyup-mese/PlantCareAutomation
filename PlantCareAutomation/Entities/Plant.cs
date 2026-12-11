using System;
using System.Collections.Generic;

namespace PlantCareAutomation.Entities
{
    public abstract class Plant : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string Species { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public DateTime LastWateredDate { get; set; } = DateTime.Now;
        public int BaseWateringIntervalDays { get; set; }
        public string HealthStatus { get; set; } = "Sağlıklı";
        public string? Notes { get; set; }

        public ICollection<CareLog> CareLogs { get; set; } = new List<CareLog>();

        public abstract DateTime CalculateNextWateringDate();
        public abstract string GetCareSummary();
    }

    public class IndoorPlant : Plant
    {
        public bool RequiresMisting { get; set; }
        public int IdealHumidityPercent { get; set; } = 55;

        public override DateTime CalculateNextWateringDate()
        {
            int adjustment = RequiresMisting ? -1 : 0;
            return LastWateredDate.AddDays(Math.Max(1, BaseWateringIntervalDays + adjustment));
        }

        public override string GetCareSummary() =>
            $"İç Mekan | İdeal Nem: %{IdealHumidityPercent} | Püskürtme: {(RequiresMisting ? "Evet" : "Hayır")}";
    }

    public class OutdoorPlant : Plant
    {
        public string SunExposure { get; set; } = "Tam Güneş";
        public bool IsFrostResistant { get; set; }

        public override DateTime CalculateNextWateringDate()
        {
            int adjustment = SunExposure == "Tam Güneş" ? -1 : 0;
            return LastWateredDate.AddDays(Math.Max(1, BaseWateringIntervalDays + adjustment));
        }

        public override string GetCareSummary() =>
            $"Dış Mekan | Işık: {SunExposure} | Don Dayanımı: {(IsFrostResistant ? "Var" : "Yok")}";
    }

    public class Succulent : Plant
    {
        public bool HasDrainageHole { get; set; } = true;

        public override DateTime CalculateNextWateringDate()
        {
            int extraDays = HasDrainageHole ? 0 : 4;
            return LastWateredDate.AddDays(BaseWateringIntervalDays + extraDays);
        }

        public override string GetCareSummary() =>
            $"Sukulent | Drenaj: {(HasDrainageHole ? "Var" : "Yok (Seyrek Sulama)")}";
    }
}