using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.WhatIf
{
    public class WhatIfActionResultDto
    {
        public WhatIfActionType ActionType { get; set; }
        public int? DeviceId { get; set; }
        public string? DeviceName { get; set; }
        public byte? NewStartHour { get; set; }
        public decimal? HoursReduced { get; set; }
        public int? NewTemplateId { get; set; }
        public string? NewTemplateName { get; set; }
        public int? NewTariffId { get; set; }
        public string? NewTariffName { get; set; }

        /// <summary>Monthly saving of this action (negative when it costs more).</summary>
        public decimal SavingKwh { get; set; }
        public decimal SavingTl { get; set; }
    }
}
