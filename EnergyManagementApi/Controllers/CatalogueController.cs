using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Catalogue;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CatalogueController : ControllerBase
    {
        private readonly ICatalogueService _catalogueService;

        public CatalogueController(ICatalogueService catalogueService)
        {
            _catalogueService = catalogueService;
        }

        [HttpGet("GetCategories")]
        public async Task<ActionResult<IReadOnlyList<DeviceCategoryDto>>> GetCategories(CancellationToken cancellationToken)
            => Ok(await _catalogueService.GetCategoriesAsync(cancellationToken));

        [HttpGet("GetTemplates")]
        public async Task<ActionResult<IReadOnlyList<DeviceTemplateDto>>> GetTemplates([FromQuery] int? categoryId, CancellationToken cancellationToken)
            => Ok(await _catalogueService.GetTemplatesAsync(categoryId, cancellationToken));

        [HttpGet("GetTemplateById/{id:int}")]
        public async Task<ActionResult<DeviceTemplateDto>> GetTemplateById(int id, CancellationToken cancellationToken)
            => Ok(await _catalogueService.GetTemplateByIdAsync(id, cancellationToken));

        [HttpPost("Template")]
        [HasPermission(PermissionKeys.CatalogueManage)]
        public async Task<ActionResult<DeviceTemplateDto>> InsertTemplate(SaveDeviceTemplateRequest request, CancellationToken cancellationToken)
            => Ok(await _catalogueService.CreateTemplateAsync(request, cancellationToken));

        [HttpPut("Template/{id:int}")]
        [HasPermission(PermissionKeys.CatalogueManage)]
        public async Task<ActionResult<DeviceTemplateDto>> UpdateTemplate(int id, SaveDeviceTemplateRequest request, CancellationToken cancellationToken)
            => Ok(await _catalogueService.UpdateTemplateAsync(id, request, cancellationToken));

        [HttpDelete("Template/{id:int}")]
        [HasPermission(PermissionKeys.CatalogueManage)]
        public async Task<IActionResult> DeleteTemplate(int id, CancellationToken cancellationToken)
        {
            await _catalogueService.DeleteTemplateAsync(id, cancellationToken);
            return NoContent();
        }
    }
}
