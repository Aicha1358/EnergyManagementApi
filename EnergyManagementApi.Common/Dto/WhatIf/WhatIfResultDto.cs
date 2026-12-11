namespace EnergyManagementApi.Common.Dto.WhatIf
{
    /// <summary>Monthly use and bill before and after a scenario's actions.</summary>
    public class WhatIfResultDto
    {
        /// <summary>Set for saved scenarios.</summary>
        public int? ScenarioId { get; set; }
        public string? ScenarioName { get; set; }
        public DateTime? CreatedAt { get; set; }

        public int HouseId { get; set; }
        public int BaseSimulationId { get; set; }

        public decimal BaselineKwh { get; set; }
        public decimal BaselineCostTl { get; set; }
        public decimal ResultKwh { get; set; }
        public decimal ResultCostTl { get; set; }
        public decimal SavingKwh { get; set; }
        public decimal SavingTl { get; set; }
        public decimal SavingPercentTl { get; set; }

        /// <summary>Average daily kWh in each hour 0-23, before and after (only for a fresh calculation).</summary>
        public IReadOnlyList<decimal>? BaselineKwhByHour { get; set; }
        public IReadOnlyList<decimal>? ResultKwhByHour { get; set; }

        public IReadOnlyList<WhatIfActionResultDto> Actions { get; set; } = Array.Empty<WhatIfActionResultDto>();
    }
}
