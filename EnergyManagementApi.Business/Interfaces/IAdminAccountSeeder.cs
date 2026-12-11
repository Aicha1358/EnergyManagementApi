namespace EnergyManagementApi.Business.Interfaces
{
    public interface IAdminAccountSeeder
    {
        Task SeedAsync(CancellationToken cancellationToken = default);
    }
}
