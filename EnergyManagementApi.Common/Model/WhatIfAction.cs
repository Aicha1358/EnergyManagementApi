using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Model
{
    public class WhatIfAction
    {
        public int ActionId { get; set; }
        public int ScenarioId { get; set; }
        public WhatIfActionType ActionType { get; set; }
        public int? DeviceId { get; set; }
        public byte? NewStartHour { get; set; }
        public decimal? HoursReduced { get; set; }
        public int? NewTemplateId { get; set; }
        public int? NewTariffId { get; set; }
        public decimal SavingKwh { get; set; }
        public decimal SavingTl { get; set; }

        public WhatIfScenario? Scenario { get; set; }
        public Device? Device { get; set; }
        public DeviceTemplate? NewTemplate { get; set; }
        public Tariff? NewTariff { get; set; }
    }
}
