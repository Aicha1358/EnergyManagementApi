using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Reports;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [HasPermission(PermissionKeys.ReportsView)]
    public class ReportController : ControllerBase
    {
        private readonly IReportService _reportService;

        public ReportController(IReportService reportService)
        {
            _reportService = reportService;
        }

        /// <summary>Report data (for an on-screen preview). Optional query: simulationId, from, asOf.</summary>
        [HttpGet("{houseId:int}")]
        public async Task<ActionResult<ReportDto>> GetReport(int houseId, [FromQuery] ReportQuery query, CancellationToken cancellationToken)
            => Ok(await _reportService.GetAsync(houseId, query, cancellationToken));

        /// <summary>The report as a PDF file to download or print.</summary>
        [HttpGet("{houseId:int}/Pdf")]
        public async Task<IActionResult> GetPdf(int houseId, [FromQuery] ReportQuery query, CancellationToken cancellationToken)
        {
            var (content, fileName) = await _reportService.GetPdfAsync(houseId, query, cancellationToken);
            return File(content, "application/pdf", fileName);
        }
    }
}
