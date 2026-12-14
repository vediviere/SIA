using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SIA.DocumentsService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTeacherContractType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContractType",
                table: "TeacherReferences",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContractType",
                table: "TeacherReferences");
        }
    }
}
