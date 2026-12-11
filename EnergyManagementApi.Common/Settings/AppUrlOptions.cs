namespace EnergyManagementApi.Common.Settings
{
    public class AppUrlOptions
    {
        /// <summary>Base URL of the frontend, used to build links in emails (e.g. password reset).</summary>
        public string FrontendBaseUrl { get; set; } = "http://localhost:5173";
    }
}
