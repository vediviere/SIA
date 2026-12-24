using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SIA.NotificationsService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAcademicLoadNotification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "GeneratedAtUtc",
                table: "NotificationRecords",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Message",
                table: "NotificationRecords",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE [NotificationRecords] SET [Message] = N'La carga académica fue aprobada. Las cargas están disponibles para iniciar la generación de horarios.' WHERE [Message] IS NULL;");

            migrationBuilder.AlterColumn<string>(
                name: "Message",
                table: "NotificationRecords",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RecipientUserId",
                table: "NotificationRecords",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationRecords_TenantId_DivisionHeadId_GeneratedAtUtc",
                table: "NotificationRecords",
                columns: new[] { "TenantId", "DivisionHeadId", "GeneratedAtUtc" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_NotificationRecords_GenerationState",
                table: "NotificationRecords",
                sql: "([RecipientUserId] IS NULL AND [GeneratedAtUtc] IS NULL) OR ([RecipientUserId] IS NOT NULL AND [GeneratedAtUtc] IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_NotificationRecords_TenantId_DivisionHeadId_GeneratedAtUtc",
                table: "NotificationRecords");

            migrationBuilder.DropCheckConstraint(
                name: "CK_NotificationRecords_GenerationState",
                table: "NotificationRecords");

            migrationBuilder.DropColumn(
                name: "GeneratedAtUtc",
                table: "NotificationRecords");

            migrationBuilder.DropColumn(
                name: "Message",
                table: "NotificationRecords");

            migrationBuilder.DropColumn(
                name: "RecipientUserId",
                table: "NotificationRecords");
        }
    }
}
