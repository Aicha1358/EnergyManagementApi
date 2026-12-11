namespace EnergyManagementApi.Common.Dto.Consumption
{
    /// <summary>
    /// Which data a consumption view is built from. Without a simulation id the house's latest completed
    /// simulation is used; without a date the view shows the simulation's last day (or today, if earlier).
    /// </summary>
    public class ConsumptionQuery
    {
        public int? SimulationId { get; set; }
        public DateOnly? AsOf { get; set; }
    }
}
