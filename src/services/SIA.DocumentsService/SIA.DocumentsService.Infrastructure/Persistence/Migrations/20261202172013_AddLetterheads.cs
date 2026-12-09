using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SIA.DocumentsService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLetterheads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Letterheads",
                columns: table => new
                {
                    LetterheadId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    InstitutionName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Place = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HeaderImageContent = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    HeaderImageContentType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FooterImageContent = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    FooterImageContentType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    UploadedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Letterheads", x => x.LetterheadId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Letterheads_TenantId_ValidFrom",
                table: "Letterheads",
                columns: new[] { "TenantId", "ValidFrom" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Letterheads");
        }
    }
}
