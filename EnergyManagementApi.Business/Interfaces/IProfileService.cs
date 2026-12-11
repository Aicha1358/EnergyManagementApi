using EnergyManagementApi.Common.Dto.Profile;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IProfileService
    {
        Task<ProfileDto> GetAsync(CancellationToken cancellationToken = default);
        Task<ProfileDto> UpdateAsync(UpdateProfileRequest request, CancellationToken cancellationToken = default);
        Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default);
    }
}
