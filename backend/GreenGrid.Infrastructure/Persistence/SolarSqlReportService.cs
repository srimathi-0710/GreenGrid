using System.Data;
using GreenGrid.Application.DTOs;
using GreenGrid.Application.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace GreenGrid.Infrastructure.Persistence;

/// <summary>
/// Demonstrates direct ADO.NET stored procedure and SQL Server scalar function invocation.
/// </summary>
public class SolarSqlReportService : ISolarSqlReportService
{
    private readonly string _connectionString;

    public SolarSqlReportService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is not configured.");
    }

    public async Task<IReadOnlyList<SolarApplicationFullReportDto>> GetFullApplicationReportViaAdoNetAsync(
        string? statusFilter = null,
        decimal? minCapacityKw = null,
        CancellationToken cancellationToken = default)
    {
        var results = new List<SolarApplicationFullReportDto>();

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand("dbo.sp_GetSolarApplicationFullReport", connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        command.Parameters.Add(new SqlParameter("@StatusFilter", SqlDbType.NVarChar, 50)
        {
            Value = string.IsNullOrWhiteSpace(statusFilter) ? DBNull.Value : statusFilter.Trim()
        });
        command.Parameters.Add(new SqlParameter("@MinCapacityKw", SqlDbType.Decimal)
        {
            Precision = 6,
            Scale = 2,
            Value = minCapacityKw.HasValue ? minCapacityKw.Value : DBNull.Value
        });

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new SolarApplicationFullReportDto
            {
                SolarRequestId = reader.GetInt32(reader.GetOrdinal("SolarRequestId")),
                ApplicationNumber = reader.GetString(reader.GetOrdinal("ApplicationNumber")),
                CustomerName = reader.GetString(reader.GetOrdinal("CustomerName")),
                CustomerEmail = reader.GetString(reader.GetOrdinal("CustomerEmail")),
                City = reader.GetString(reader.GetOrdinal("City")),
                CapacityKw = reader.GetDecimal(reader.GetOrdinal("CapacityKw")),
                RoofDirection = reader.GetString(reader.GetOrdinal("RoofDirection")),
                ApplicationStatus = reader.GetString(reader.GetOrdinal("ApplicationStatus")),
                EngineerName = reader.IsDBNull(reader.GetOrdinal("EngineerName")) ? null : reader.GetString(reader.GetOrdinal("EngineerName")),
                EngineerCode = reader.IsDBNull(reader.GetOrdinal("EngineerCode")) ? null : reader.GetString(reader.GetOrdinal("EngineerCode")),
                InspectionDate = reader.IsDBNull(reader.GetOrdinal("InspectionDate")) ? null : reader.GetDateTime(reader.GetOrdinal("InspectionDate")),
                InspectionStatus = reader.IsDBNull(reader.GetOrdinal("InspectionStatus")) ? null : reader.GetString(reader.GetOrdinal("InspectionStatus")),
                RecommendedPanelType = reader.IsDBNull(reader.GetOrdinal("RecommendedPanelType")) ? null : reader.GetString(reader.GetOrdinal("RecommendedPanelType")),
                QuoteNumber = reader.IsDBNull(reader.GetOrdinal("QuoteNumber")) ? null : reader.GetString(reader.GetOrdinal("QuoteNumber")),
                GrossTotal = reader.IsDBNull(reader.GetOrdinal("GrossTotal")) ? null : reader.GetDecimal(reader.GetOrdinal("GrossTotal")),
                GreenRebateAmount = reader.IsDBNull(reader.GetOrdinal("GreenRebateAmount")) ? null : reader.GetDecimal(reader.GetOrdinal("GreenRebateAmount")),
                FinalPayableAmount = reader.IsDBNull(reader.GetOrdinal("FinalPayableAmount")) ? null : reader.GetDecimal(reader.GetOrdinal("FinalPayableAmount")),
                SqlComputedGreenRebate = reader.IsDBNull(reader.GetOrdinal("SqlComputedGreenRebate")) ? null : reader.GetDecimal(reader.GetOrdinal("SqlComputedGreenRebate"))
            });
        }

        return results;
    }

    public async Task<decimal> CalculateGreenRebateViaSqlFunctionAsync(
        decimal capacityKw,
        int roofDirection,
        decimal grossCost,
        CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(
            "SELECT dbo.fn_CalculateGreenRebate(@CapacityKw, @RoofDirection, @GrossCost)",
            connection);

        command.Parameters.Add(new SqlParameter("@CapacityKw", SqlDbType.Decimal) { Precision = 6, Scale = 2, Value = capacityKw });
        command.Parameters.Add(new SqlParameter("@RoofDirection", SqlDbType.Int) { Value = roofDirection });
        command.Parameters.Add(new SqlParameter("@GrossCost", SqlDbType.Decimal) { Precision = 14, Scale = 2, Value = grossCost });

        var scalar = await command.ExecuteScalarAsync(cancellationToken);
        return scalar is null or DBNull ? 0m : Convert.ToDecimal(scalar);
    }
}
