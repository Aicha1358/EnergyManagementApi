namespace EnergyManagementApi.Business.Helpers
{
    public static class EmailHelper
    {
        /// <summary>Emails are stored trimmed and lower-case so lookups and the unique index are case-insensitive.</summary>
        public static string Normalize(string email) => email.Trim().ToLowerInvariant();
    }
}
