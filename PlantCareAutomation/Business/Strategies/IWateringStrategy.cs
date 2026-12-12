using PlantCareAutomation.Entities;

namespace PlantCareAutomation.Business.Strategies
{
    public interface IWateringStrategy
    {
        string StrategyName { get; }
        DateTime CalculateNextDate(Plant plant);
    }
}