using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Mapping;
using EnergyManagementApi.Business.Validation;
using EnergyManagementApi.Common.Dto.Catalogue;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;
using FluentValidation;

namespace EnergyManagementApi.Business.Concrete
{
    public class CatalogueService : ICatalogueService
    {
        private readonly IGenericRepository<DeviceCategory> _categoryRepository;
        private readonly IGenericRepository<DeviceTemplate> _templateRepository;
        private readonly IGenericRepository<WhatIfAction> _whatIfActionRepository;
        private readonly IValidator<SaveDeviceTemplateRequest> _validator;

        public CatalogueService(
            IGenericRepository<DeviceCategory> categoryRepository,
            IGenericRepository<DeviceTemplate> templateRepository,
            IGenericRepository<WhatIfAction> whatIfActionRepository,
            IValidator<SaveDeviceTemplateRequest> validator)
        {
            _categoryRepository = categoryRepository;
            _templateRepository = templateRepository;
            _whatIfActionRepository = whatIfActionRepository;
            _validator = validator;
        }

        public async Task<IReadOnlyList<DeviceCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
            => (await _categoryRepository.GetAllAsync(cancellationToken)).OrderBy(c => c.CategoryName).Select(c => c.ToDto()).ToList();

        public async Task<IReadOnlyList<DeviceTemplateDto>> GetTemplatesAsync(int? categoryId, CancellationToken cancellationToken = default)
        {
            var templates = await _templateRepository.GetWhere(p => categoryId == null || p.CategoryId == categoryId, p => p.Category);
            return templates.OrderBy(t => t.TemplateName).Select(t => t.ToDto()).ToList();
        }

        public async Task<DeviceTemplateDto> GetTemplateByIdAsync(int templateId, CancellationToken cancellationToken = default)
            => (await FindTemplateAsync(templateId)).ToDto();

        public async Task<DeviceTemplateDto> CreateTemplateAsync(SaveDeviceTemplateRequest request, CancellationToken cancellationToken = default)
        {
            await _validator.EnsureValidAsync(request, cancellationToken);
            await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);

            var template = new DeviceTemplate();
            template.ApplyFrom(request);
            await _templateRepository.InsertAsync(template, cancellationToken);
            return await GetTemplateByIdAsync(template.TemplateId, cancellationToken);
        }

        public async Task<DeviceTemplateDto> UpdateTemplateAsync(int templateId, SaveDeviceTemplateRequest request, CancellationToken cancellationToken = default)
        {
            await _validator.EnsureValidAsync(request, cancellationToken);
            await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);

            // Existing appliances keep their copied values; only new appliances use the changed defaults.
            var template = await FindTemplateAsync(templateId);
            template.ApplyFrom(request);
            await _templateRepository.UpdateAsync(template, cancellationToken);
            return await GetTemplateByIdAsync(templateId, cancellationToken);
        }

        public async Task DeleteTemplateAsync(int templateId, CancellationToken cancellationToken = default)
        {
            var template = await FindTemplateAsync(templateId);
            if (await _whatIfActionRepository.AnyAsync(p => p.NewTemplateId == templateId, cancellationToken))
            {
                throw new ConflictException("The template is used by saved What If? scenarios and cannot be deleted.");
            }
            await _templateRepository.DeleteRangeAsync(new[] { template }, cancellationToken);
        }

        private async Task<DeviceTemplate> FindTemplateAsync(int templateId)
            => await _templateRepository.GetFirstOrDefaultAsync(p => p.TemplateId == templateId, p => p.Category)
               ?? throw new NotFoundException("Appliance template not found.");

        private async Task EnsureCategoryExistsAsync(int categoryId, CancellationToken cancellationToken)
        {
            if (!await _categoryRepository.AnyAsync(p => p.CategoryId == categoryId, cancellationToken))
            {
                throw new BusinessRuleException("The selected category does not exist.");
            }
        }
    }
}
