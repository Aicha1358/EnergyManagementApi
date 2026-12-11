using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.Business.Analysis
{
    public record PowerSignatureMatch(DeviceTemplate Template, decimal Score);

    /// <summary>
    /// Guesses an unknown appliance from the power it draws: catalogue models whose power range contains the
    /// measured power are candidates, scored 1 - |measured - typical| / typical (1 = exactly the typical power).
    /// </summary>
    public static class PowerSignatureMatcher
    {
        public static IReadOnlyList<PowerSignatureMatch> Match(decimal measuredPowerW, IEnumerable<DeviceTemplate> templates)
            => templates
                .Where(t => t.RatedPowerW > 0 && measuredPowerW >= t.MinPowerW && measuredPowerW <= t.MaxPowerW)
                .Select(t => new PowerSignatureMatch(t, Math.Round(1 - Math.Abs(measuredPowerW - t.RatedPowerW) / t.RatedPowerW, 3)))
                .OrderByDescending(m => m.Score)
                .ThenBy(m => m.Template.TemplateId)
                .ToList();
    }
}
