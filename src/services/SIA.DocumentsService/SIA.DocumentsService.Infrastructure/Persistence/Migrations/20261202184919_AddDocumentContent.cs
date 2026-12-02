using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SIA.DocumentsService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Hasta esta migración ningún flujo registra documentos, así que la tabla está vacía. Los valores por
            // defecto solo satisfacen la sintaxis; si existieran filas, la llave foránea fallaría a propósito en
            // lugar de dejar documentos sin foto de datos ni membrete.

            migrationBuilder.AddColumn<string>(
                name: "DataSnapshot",
                table: "Documents",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "LetterheadId",
                table: "Documents",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "TemplateVersion",
                table: "Documents",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Documents_LetterheadId",
                table: "Documents",
                column: "LetterheadId");

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_Letterheads_LetterheadId",
                table: "Documents",
                column: "LetterheadId",
                principalTable: "Letterheads",
                principalColumn: "LetterheadId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Letterheads_LetterheadId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_LetterheadId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "DataSnapshot",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "LetterheadId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "TemplateVersion",
                table: "Documents");
        }
    }
}
