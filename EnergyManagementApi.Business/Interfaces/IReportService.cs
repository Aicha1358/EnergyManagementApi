using EnergyManagementApi.Common.Dto.Reports;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IReportService
    {
        Task<ReportDto> GetAsync(int houseId, ReportQuery query, CancellationToken cancellationToken = default);

        /// <summary>The same report as a printable A4 PDF.</summary>
        Task<(byte[] Content, string FileName)> GetPdfAsync(int houseId, ReportQuery query, CancellationToken cancellationToken = default);
    }

    /// <summary>Turns a report into a PDF document (kept apart so the layout library can be swapped).</summary>
    public interface IReportPdfRenderer
    {
        byte[] Render(ReportDto report);
    }
}
