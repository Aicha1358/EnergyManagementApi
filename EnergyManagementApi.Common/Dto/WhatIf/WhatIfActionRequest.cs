using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.WhatIf
{
    /// <summary>
    /// One switch or slider of a What If scenario:
    /// ShiftToNight (DeviceId, optional NewStartHour), ReduceUsage (DeviceId, HoursReduced a day),
    /// ReplaceDevice (DeviceId, optional NewTemplateId; the new model is A+++), ChangeTariff (NewTariffId).
    /// </summary>
    public class WhatIfActionRequest
    {
        public WhatIfActionType ActionType { get; set; }
        public int? DeviceId { get; set; }
        public byte? NewStartHour { get; set; }
        public decimal? HoursReduced { get; set; }
        public int? NewTemplateId { get; set; }
        public int? NewTariffId { get; set; }
    }
}
