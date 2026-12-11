namespace EnergyManagementApi.Common.Exceptions
{
    public class AuthenticationFailedException : AppException
    {
        public AuthenticationFailedException(string message) : base(message)
        {
        }

        public override int StatusCode => 401;
    }
}
