using PlantCareAutomation.Entities;

namespace PlantCareAutomation.Business.Strategies
{
    // 1. Standart (Bahar/Sonbahar) Stratejisi: Bitkinin kendi polimorfik hesabını doğrudan kullanır
    public class StandardWateringStrategy : IWateringStrategy
    {
        public string StrategyName => "Standart Mevsim (Bahar / Sonbahar)";

        public DateTime CalculateNextDate(Plant plant)
        {
            return plant.CalculateNextWateringDate();
        }
    }

    // 2. Yaz Stratejisi: Artan sıcaklık nedeniyle sulama aralığını %25 kısaltır (en az 1 gün)
    public class SummerWateringStrategy : IWateringStrategy
    {
        public string StrategyName => "Yaz Modu (Sık Sulama)";

        public DateTime CalculateNextDate(Plant plant)
        {
            DateTime baseNext = plant.CalculateNextWateringDate();
            double totalDays = (baseNext - plant.LastWateredDate).TotalDays;
            int adjustedDays = Math.Max(1, (int)Math.Round(totalDays * 0.75));
            return plant.LastWateredDate.AddDays(adjustedDays);
        }
    }

    // 3. Kış Stratejisi: Bitki metabolizması yavaşladığı için sulama aralığını %40 uzatır
    public class WinterWateringStrategy : IWateringStrategy
    {
        public string StrategyName => "Kış Modu (Seyrek Sulama)";

        public DateTime CalculateNextDate(Plant plant)
        {
            DateTime baseNext = plant.CalculateNextWateringDate();
            double totalDays = (baseNext - plant.LastWateredDate).TotalDays;
            int adjustedDays = Math.Max(1, (int)Math.Round(totalDays * 1.40));
            return plant.LastWateredDate.AddDays(adjustedDays);
        }
    }
}
