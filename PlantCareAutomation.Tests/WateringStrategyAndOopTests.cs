using System;
using PlantCareAutomation.Business.Strategies;
using PlantCareAutomation.Entities;
using Xunit;

namespace PlantCareAutomation.Tests
{
    public class WateringStrategyAndOopTests
    {
        [Fact]
        public void StandardStrategy_CalculatesExactBaseInterval()
        {
            // Arrange
            var strategy = new StandardWateringStrategy();
            var lastWatered = new DateTime(2026, 12, 1);
            var plant = new IndoorPlant
            {
                Name = "Test Monstera",
                BaseWateringIntervalDays = 5,
                LastWateredDate = lastWatered
            };

            // Act
            var nextDate = strategy.CalculateNextDate(plant);

            // Assert
            Assert.Equal(lastWatered.AddDays(5), nextDate);
        }

        [Fact]
        public void SummerStrategy_WateringIsMoreFrequentThanStandard()
        {
            // Arrange
            var standard = new StandardWateringStrategy();
            var summer = new SummerWateringStrategy();
            var lastWatered = new DateTime(2026, 7, 1);
            var plant = new OutdoorPlant
            {
                Name = "Test Lavanta",
                BaseWateringIntervalDays = 6,
                LastWateredDate = lastWatered
            };

            // Act
            var standardNext = standard.CalculateNextDate(plant);
            var summerNext = summer.CalculateNextDate(plant);

            // Assert (Yazýn sulama aralýðý standarttan kýsa veya eþit olmalý)
            Assert.True(summerNext <= standardNext);
        }

        [Fact]
        public void WinterStrategy_WateringIsLessFrequentThanStandard()
        {
            // Arrange
            var standard = new StandardWateringStrategy();
            var winter = new WinterWateringStrategy();
            var lastWatered = new DateTime(2026, 12, 1);
            var plant = new Succulent
            {
                Name = "Test Aloe",
                BaseWateringIntervalDays = 10,
                LastWateredDate = lastWatered
            };

            // Act
            var standardNext = standard.CalculateNextDate(plant);
            var winterNext = winter.CalculateNextDate(plant);

            // Assert (Kýþýn sulama aralýðý standarttan uzun veya eþit olmalý)
            Assert.True(winterNext >= standardNext);
        }

        [Fact]
        public void Polymorphism_GetCareSummary_ReturnsDifferentOutputsPerSubclass()
        {
            // Arrange
            Plant indoor = new IndoorPlant { IdealHumidityPercent = 60, RequiresMisting = true };
            Plant outdoor = new OutdoorPlant { SunExposure = "Tam Güneþ", IsFrostResistant = true };
            Plant succulent = new Succulent { HasDrainageHole = false };

            // Act
            string indoorSummary = indoor.GetCareSummary();
            string outdoorSummary = outdoor.GetCareSummary();
            string succulentSummary = succulent.GetCareSummary();

            // Assert
            Assert.Contains("Ýç Mekan", indoorSummary);
            Assert.Contains("Dýþ Mekan", outdoorSummary);
            Assert.Contains("Sukulent", succulentSummary);
            Assert.NotEqual(indoorSummary, outdoorSummary);
            Assert.NotEqual(outdoorSummary, succulentSummary);
        }

        [Fact]
        public void WinterStrategy_NeverReturnsDateBeforeLastWatered()
        {
            // Arrange
            var strategy = new WinterWateringStrategy();
            var lastWatered = new DateTime(2026, 12, 10);
            var plant = new IndoorPlant
            {
                Name = "Minimum Aralýk Testi",
                BaseWateringIntervalDays = 1,
                LastWateredDate = lastWatered
            };

            // Act
            var nextDate = strategy.CalculateNextDate(plant);

            // Assert
            Assert.True(nextDate > lastWatered);
        }
    }
}