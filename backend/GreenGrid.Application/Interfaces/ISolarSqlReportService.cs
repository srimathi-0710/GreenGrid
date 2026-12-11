using GreenGrid.Application.DTOs;

namespace GreenGrid.Application.Interfaces;

public interface ISolarSqlReportService
{
    Task<IReadOnlyList<SolarApplicationFullReportDto>> GetFullApplicationReportViaAdoNetAsync(
        string? statusFilter = null,
        decimal? minCapacityKw = null,
        CancellationToken cancellationToken = default);

    Task<decimal> CalculateGreenRebateViaSqlFunctionAsync(
        decimal capacityKw,
        int roofDirection,
        decimal grossCost,
        CancellationToken cancellationToken = default);
}
