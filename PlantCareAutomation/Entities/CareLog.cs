using System;

namespace PlantCareAutomation.Entities
{
    public class CareLog : BaseEntity
    {
        public int PlantId { get; set; }
        public Plant Plant { get; set; } = null!;

        public string ActionType { get; set; } = "Sulama";
        public DateTime ActionDate { get; set; } = DateTime.Now;
        public string? Description { get; set; }
    }
}