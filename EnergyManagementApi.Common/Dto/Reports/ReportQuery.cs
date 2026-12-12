using EnergyManagementApi.Common.Dto.Consumption;

namespace EnergyManagementApi.Common.Dto.Reports
{
    /// <summary>The report covers From..AsOf; From defaults to the 1st of AsOf's month (or the simulation start).</summary>
    public class ReportQuery : ConsumptionQuery
    {
        public DateOnly? From { get; set; }
    }
}
