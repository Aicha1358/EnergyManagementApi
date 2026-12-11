namespace EnergyManagementApi.Common.Dto.WhatIf
{
    public class CalculateWhatIfRequest
    {
        /// <summary>Applied in this order; each action's saving is measured after the ones before it.</summary>
        public List<WhatIfActionRequest> Actions { get; set; } = new();
    }

    public class SaveWhatIfRequest : CalculateWhatIfRequest
    {
        public string ScenarioName { get; set; } = string.Empty;
    }
}
