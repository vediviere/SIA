using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SIA.DocumentsService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentAccessScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AcademicPeriodId",
                table: "Documents",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "EducationalProgramId",
                table: "Documents",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TeacherId",
                table: "Documents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PersonAccountReferences",
                columns: table => new
                {
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    SourceOccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonAccountReferences", x => x.PersonId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Documents_TenantId_EducationalProgramId_AcademicPeriodId",
                table: "Documents",
                columns: new[] { "TenantId", "EducationalProgramId", "AcademicPeriodId" });

            migrationBuilder.CreateIndex(
                name: "IX_Documents_TenantId_TeacherId",
                table: "Documents",
                columns: new[] { "TenantId", "TeacherId" });

            migrationBuilder.CreateIndex(
                name: "IX_PersonAccountReferences_TenantId",
                table: "PersonAccountReferences",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonAccountReferences_TenantId_UserId",
                table: "PersonAccountReferences",
                columns: new[] { "TenantId", "UserId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PersonAccountReferences");

            migrationBuilder.DropIndex(
                name: "IX_Documents_TenantId_EducationalProgramId_AcademicPeriodId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_TenantId_TeacherId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "AcademicPeriodId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "EducationalProgramId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "Documents");
        }
    }
}
