using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SIA.NotificationsService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDivisionHeadReference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DivisionHeadReferences",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DivisionHeadId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceOccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DivisionHeadReferences", x => new { x.TenantId, x.DivisionHeadId });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DivisionHeadReferences");
        }
    }
}
