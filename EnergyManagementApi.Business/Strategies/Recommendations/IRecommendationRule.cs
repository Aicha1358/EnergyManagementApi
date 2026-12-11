using EnergyManagementApi.Business.Analysis;
using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Recommendations
{
    /// <summary>A recommendation found by a rule; savings are per month.</summary>
    public record RecommendationCandidate(
        RecommendationType Type, int? DeviceId, int? OutletId, string Message, decimal SavingKwh, decimal SavingTl);

    /// <summary>One kind of saving advice (Strategy pattern). A new kind is a new class registered in DI.</summary>
    public interface IRecommendationRule
    {
        RecommendationType Type { get; }
        IEnumerable<RecommendationCandidate> Evaluate(HouseUsageProfile context);
    }
}
