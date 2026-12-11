using EnergyManagementApi.Common.Dto.Catalogue;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface ICatalogueService
    {
        Task<IReadOnlyList<DeviceCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<DeviceTemplateDto>> GetTemplatesAsync(int? categoryId, CancellationToken cancellationToken = default);
        Task<DeviceTemplateDto> GetTemplateByIdAsync(int templateId, CancellationToken cancellationToken = default);
        Task<DeviceTemplateDto> CreateTemplateAsync(SaveDeviceTemplateRequest request, CancellationToken cancellationToken = default);
        Task<DeviceTemplateDto> UpdateTemplateAsync(int templateId, SaveDeviceTemplateRequest request, CancellationToken cancellationToken = default);
        Task DeleteTemplateAsync(int templateId, CancellationToken cancellationToken = default);
    }
}
