namespace EnergyManagementApi.Common.Model
{
    public class WhatIfScenario
    {
        public int ScenarioId { get; set; }
        public int HouseId { get; set; }
        public int BaseSimulationId { get; set; }
        public int UserId { get; set; }
        public string ScenarioName { get; set; } = string.Empty;
        public decimal BaselineKwh { get; set; }
        public decimal BaselineCostTl { get; set; }
        public decimal ResultKwh { get; set; }
        public decimal ResultCostTl { get; set; }
        public bool IsSaved { get; set; }
        public DateTime CreatedAt { get; set; }

        public House? House { get; set; }
        public Simulation? BaseSimulation { get; set; }
        public User? User { get; set; }
        public ICollection<WhatIfAction> WhatIfActions { get; set; } = new List<WhatIfAction>();
    }
}
