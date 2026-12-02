using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SIA.DocumentsService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReferenceDataCopies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AcademicPeriodReferences",
                columns: table => new
                {
                    AcademicPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PlanningSubmissionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FirstPartialGradeReportDate = table.Column<DateOnly>(type: "date", nullable: false),
                    SecondPartialGradeReportDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ThirdPartialGradeReportDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FinalMinutesSubmissionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    SourceOccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcademicPeriodReferences", x => x.AcademicPeriodId);
                });

            migrationBuilder.CreateTable(
                name: "DivisionHeadReferences",
                columns: table => new
                {
                    DivisionHeadId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EducationalProgramId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    SourceOccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DivisionHeadReferences", x => x.DivisionHeadId);
                });

            migrationBuilder.CreateTable(
                name: "EducationalProgramReferences",
                columns: table => new
                {
                    EducationalProgramId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Level = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    SourceOccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EducationalProgramReferences", x => x.EducationalProgramId);
                });

            migrationBuilder.CreateTable(
                name: "PersonReferences",
                columns: table => new
                {
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PaternalLastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MaternalLastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AcademicDegree = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    SourceOccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonReferences", x => x.PersonId);
                });

            migrationBuilder.CreateTable(
                name: "SubjectReferences",
                columns: table => new
                {
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TheoryHours = table.Column<int>(type: "int", nullable: false),
                    PracticeHours = table.Column<int>(type: "int", nullable: false),
                    Credits = table.Column<int>(type: "int", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    SourceOccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubjectReferences", x => x.SubjectId);
                });

            migrationBuilder.CreateTable(
                name: "TeacherReferences",
                columns: table => new
                {
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    SourceOccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherReferences", x => x.TeacherId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AcademicPeriodReferences_TenantId",
                table: "AcademicPeriodReferences",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_DivisionHeadReferences_TenantId",
                table: "DivisionHeadReferences",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_DivisionHeadReferences_TenantId_EducationalProgramId",
                table: "DivisionHeadReferences",
                columns: new[] { "TenantId", "EducationalProgramId" });

            migrationBuilder.CreateIndex(
                name: "IX_EducationalProgramReferences_TenantId",
                table: "EducationalProgramReferences",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonReferences_TenantId",
                table: "PersonReferences",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_SubjectReferences_TenantId",
                table: "SubjectReferences",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherReferences_TenantId",
                table: "TeacherReferences",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AcademicPeriodReferences");

            migrationBuilder.DropTable(
                name: "DivisionHeadReferences");

            migrationBuilder.DropTable(
                name: "EducationalProgramReferences");

            migrationBuilder.DropTable(
                name: "PersonReferences");

            migrationBuilder.DropTable(
                name: "SubjectReferences");

            migrationBuilder.DropTable(
                name: "TeacherReferences");
        }
    }
}
