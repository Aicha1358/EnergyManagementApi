namespace EnergyManagementApi.Business.Strategies.Simulation
{
    /// <summary>How an appliance is used over a day; decides its hourly pattern and climate sensitivity.</summary>
    public enum UsageProfile
    {
        Continuous,
        Refrigeration,
        Cooking,
        Laundry,
        Dishwashing,
        Heating,
        Cooling,
        WaterHeating,
        Lighting,
        Entertainment,
        Computing,
        PersonalCare,
        Cleaning,
        Generic
    }
}
