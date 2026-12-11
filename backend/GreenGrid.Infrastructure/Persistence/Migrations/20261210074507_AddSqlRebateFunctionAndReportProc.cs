using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GreenGrid.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSqlRebateFunctionAndReportProc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(SqlObjectsScript.CreateGreenRebateFunctionSql);
            migrationBuilder.Sql(SqlObjectsScript.CreateFullReportStoredProcedureSql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_GetSolarApplicationFullReport;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS dbo.fn_CalculateGreenRebate;");
        }
    }
}
