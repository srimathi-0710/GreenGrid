namespace GreenGrid.Infrastructure.Persistence;

public static class SqlObjectsScript
{
    public const string CreateGreenRebateFunctionSql = @"
CREATE OR ALTER FUNCTION dbo.fn_CalculateGreenRebate
(
    @CapacityKw DECIMAL(6,2),
    @RoofDirection INT,
    @GrossCost DECIMAL(14,2)
)
RETURNS DECIMAL(14,2)
AS
BEGIN
    DECLARE @Rebate DECIMAL(14,2) = 0;

    -- RoofDirection = 2 corresponds to RoofDirection.South
    IF (@CapacityKw >= 5.00 AND @RoofDirection = 2 AND @GrossCost > 0)
    BEGIN
        SET @Rebate = ROUND(@GrossCost * 0.18, 2);
    END

    RETURN @Rebate;
END;";

    public const string CreateFullReportStoredProcedureSql = @"
CREATE OR ALTER PROCEDURE dbo.sp_GetSolarApplicationFullReport
    @StatusFilter NVARCHAR(50) = NULL,
    @MinCapacityKw DECIMAL(6,2) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        sr.Id AS SolarRequestId,
        sr.ApplicationNumber,
        cuUser.FullName AS CustomerName,
        cuUser.Email AS CustomerEmail,
        sr.City,
        sr.CapacityKw,
        CASE sr.RoofDirection
            WHEN 1 THEN 'North'
            WHEN 2 THEN 'South'
            WHEN 3 THEN 'East'
            WHEN 4 THEN 'West'
            WHEN 5 THEN 'SouthEast'
            WHEN 6 THEN 'SouthWest'
            WHEN 7 THEN 'Flat'
            ELSE 'Unknown'
        END AS RoofDirection,
        CASE sr.Status
            WHEN 0 THEN 'Draft'
            WHEN 1 THEN 'Submitted'
            WHEN 2 THEN 'UnderReview'
            WHEN 3 THEN 'EngineerAllocated'
            WHEN 4 THEN 'InspectionScheduled'
            WHEN 5 THEN 'InspectionCompleted'
            WHEN 6 THEN 'Approved'
            WHEN 7 THEN 'QuotationGenerated'
            WHEN 8 THEN 'QuotationAccepted'
            WHEN 9 THEN 'PaymentPending'
            WHEN 10 THEN 'Paid'
            WHEN 11 THEN 'InstallationScheduled'
            WHEN 12 THEN 'InstallationInProgress'
            WHEN 13 THEN 'Completed'
            WHEN 14 THEN 'Rejected'
            WHEN 15 THEN 'Cancelled'
            ELSE 'Unknown'
        END AS ApplicationStatus,
        engUser.FullName AS EngineerName,
        eng.EmployeeCode AS EngineerCode,
        insp.ScheduledDate AS InspectionDate,
        CASE insp.Status
            WHEN 1 THEN 'Scheduled'
            WHEN 2 THEN 'InProgress'
            WHEN 3 THEN 'Completed'
            WHEN 4 THEN 'Cancelled'
            WHEN 5 THEN 'Rescheduled'
            ELSE NULL
        END AS InspectionStatus,
        insp.RecommendedPanelType,
        q.QuoteNumber,
        q.GrossTotal,
        q.GreenRebateAmount,
        q.FinalPayableAmount,
        dbo.fn_CalculateGreenRebate(sr.CapacityKw, sr.RoofDirection, ISNULL(q.GrossTotal, 0)) AS SqlComputedGreenRebate
    FROM dbo.SolarRequests sr
    INNER JOIN dbo.Customers c ON sr.CustomerId = c.Id
    INNER JOIN dbo.Users cuUser ON c.UserId = cuUser.Id
    LEFT JOIN dbo.Engineers eng ON sr.AssignedEngineerId = eng.Id
    LEFT JOIN dbo.Users engUser ON eng.UserId = engUser.Id
    OUTER APPLY (
        SELECT TOP 1 i.ScheduledDate, i.Status, i.RecommendedPanelType
        FROM dbo.Inspections i
        WHERE i.SolarRequestId = sr.Id
        ORDER BY i.CreatedAt DESC
    ) insp
    OUTER APPLY (
        SELECT TOP 1 sq.QuoteNumber, sq.GrossTotal, sq.GreenRebateAmount, sq.FinalPayableAmount
        FROM dbo.SolarQuotes sq
        WHERE sq.SolarRequestId = sr.Id
        ORDER BY sq.CreatedAt DESC
    ) q
    WHERE (@MinCapacityKw IS NULL OR sr.CapacityKw >= @MinCapacityKw)
      AND (
            @StatusFilter IS NULL
            OR CASE sr.Status
                WHEN 0 THEN 'Draft'
                WHEN 1 THEN 'Submitted'
                WHEN 2 THEN 'UnderReview'
                WHEN 3 THEN 'EngineerAllocated'
                WHEN 4 THEN 'InspectionScheduled'
                WHEN 5 THEN 'InspectionCompleted'
                WHEN 6 THEN 'Approved'
                WHEN 7 THEN 'QuotationGenerated'
                WHEN 8 THEN 'QuotationAccepted'
                WHEN 9 THEN 'PaymentPending'
                WHEN 10 THEN 'Paid'
                WHEN 11 THEN 'InstallationScheduled'
                WHEN 12 THEN 'InstallationInProgress'
                WHEN 13 THEN 'Completed'
                WHEN 14 THEN 'Rejected'
                WHEN 15 THEN 'Cancelled'
                ELSE 'Unknown'
            END = @StatusFilter
      )
    ORDER BY sr.CreatedAt DESC;
END;";
}
