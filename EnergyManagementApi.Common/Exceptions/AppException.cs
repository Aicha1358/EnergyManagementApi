namespace EnergyManagementApi.Common.Exceptions
{
    /// <summary>
    /// Base type for expected business errors. The API maps <see cref="StatusCode"/> to the HTTP response.
    /// </summary>
    public abstract class AppException : Exception
    {
        protected AppException(string message) : base(message)
        {
        }

        public abstract int StatusCode { get; }
    }
}
