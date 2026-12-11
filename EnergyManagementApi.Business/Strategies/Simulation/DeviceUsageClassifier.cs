using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.Business.Strategies.Simulation
{
    /// <summary>Maps an appliance to a usage profile from its catalogue category and template.</summary>
    public static class DeviceUsageClassifier
    {
        public static UsageProfile Classify(Device device)
        {
            var category = device.Category?.CategoryName ?? string.Empty;
            var template = (device.Template?.TemplateName ?? device.DeviceName).ToLowerInvariant();

            // Appliances that are on around the clock (router, alarm...) whatever their category; fridges are handled below.
            if (device.AvgDailyHours >= 20m && category != "Refrigeration")
            {
                return UsageProfile.Continuous;
            }

            return category switch
            {
                "Refrigeration" => UsageProfile.Refrigeration,
                "Laundry" => UsageProfile.Laundry,
                "Kitchen" when template.Contains("dishwasher") => UsageProfile.Dishwashing,
                "Kitchen" => UsageProfile.Cooking,
                "Climate" when template.Contains("air conditioner") => UsageProfile.Cooling,
                "Climate" when template.Contains("water heater") => UsageProfile.WaterHeating,
                "Climate" => UsageProfile.Heating,
                "Lighting" => UsageProfile.Lighting,
                "Entertainment" => UsageProfile.Entertainment,
                "Computing" => UsageProfile.Computing,
                "Personal care" => UsageProfile.PersonalCare,
                "Cleaning" => UsageProfile.Cleaning,
                _ => UsageProfile.Generic
            };
        }
    }
}
