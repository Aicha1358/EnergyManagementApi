namespace EnergyManagementApi.Common.Exceptions
{
    public class BusinessRuleException : AppException
    {
        public BusinessRuleException(string message) : base(message)
        {
        }

        public override int StatusCode => 400;
    }
}
