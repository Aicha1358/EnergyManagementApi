namespace EnergyManagementApi.Common.Exceptions
{
    public class ValidationFailedException : AppException
    {
        public ValidationFailedException(IDictionary<string, string[]> errors)
            : base("One or more validation errors occurred.")
        {
            Errors = errors;
        }

        public IDictionary<string, string[]> Errors { get; }

        public override int StatusCode => 400;
    }
}
