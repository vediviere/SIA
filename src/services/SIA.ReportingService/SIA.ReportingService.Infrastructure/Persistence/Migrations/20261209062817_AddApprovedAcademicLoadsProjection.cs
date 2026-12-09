using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SIA.ReportingService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddApprovedAcademicLoadsProjection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApprovedAcademicLoads",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademicLoadId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProposalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EducationalProgramId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademicPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DivisionHeadId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ClassHours = table.Column<int>(type: "int", nullable: false),
                    SupportHours = table.Column<int>(type: "int", nullable: false),
                    IsOfficialized = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovedAcademicLoads", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovedAcademicLoads_TenantId_AcademicLoadId",
                table: "ApprovedAcademicLoads",
                columns: new[] { "TenantId", "AcademicLoadId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApprovedAcademicLoads_TenantId_AcademicPeriodId_EducationalProgramId",
                table: "ApprovedAcademicLoads",
                columns: new[] { "TenantId", "AcademicPeriodId", "EducationalProgramId" });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovedAcademicLoads_TenantId_TeacherId",
                table: "ApprovedAcademicLoads",
                columns: new[] { "TenantId", "TeacherId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApprovedAcademicLoads");
        }
    }
}
