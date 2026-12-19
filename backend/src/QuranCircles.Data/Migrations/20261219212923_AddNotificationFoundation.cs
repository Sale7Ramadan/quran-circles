using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20261219212923_AddNotificationFoundation : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Notifications",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                RecipientUserId = table.Column<Guid>(type: "uuid", nullable: false),
                StudentId = table.Column<Guid>(type: "uuid", nullable: true),
                StudentGuardianId = table.Column<Guid>(type: "uuid", nullable: true),
                MosqueId = table.Column<Guid>(type: "uuid", nullable: true),
                Type = table.Column<short>(type: "smallint", nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Body = table.Column<string>(type: "text", nullable: false),
                EntityId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ReadAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Notifications", x => x.Id);
                table.UniqueConstraint("AK_Notifications_Id_RecipientUserId", x => new { x.Id, x.RecipientUserId });
                table.CheckConstraint("CK_Notifications_Content", "length(btrim(\"Title\")) > 0 AND length(btrim(\"Body\")) > 0");
                table.CheckConstraint("CK_Notifications_Education", "\"StudentId\" IS NOT NULL AND \"StudentGuardianId\" IS NOT NULL\nAND \"MosqueId\" IS NOT NULL AND \"EntityId\" IS NOT NULL");
                table.CheckConstraint("CK_Notifications_ReadAt", "\"ReadAt\" IS NULL OR \"ReadAt\" >= \"CreatedAt\"");
                table.CheckConstraint("CK_Notifications_Type", "\"Type\" BETWEEN 1 AND 14");
                table.ForeignKey(
                    name: "FK_Notifications_AspNetUsers_RecipientUserId",
                    column: x => x.RecipientUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Notifications_Mosques_MosqueId",
                    column: x => x.MosqueId,
                    principalTable: "Mosques",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Notifications_StudentGuardians_StudentGuardianId",
                    column: x => x.StudentGuardianId,
                    principalTable: "StudentGuardians",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Notifications_Students_StudentId",
                    column: x => x.StudentId,
                    principalTable: "Students",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "UserDevices",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                FirebaseInstallationId = table.Column<string>(type: "text", nullable: true),
                DeviceName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastSeenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserDevices", x => x.Id);
                table.UniqueConstraint("AK_UserDevices_Id_UserId", x => new { x.Id, x.UserId });
                table.CheckConstraint("CK_UserDevices_LastSeenAt", "\"LastSeenAt\" >= \"CreatedAt\"");
                table.CheckConstraint("CK_UserDevices_Registration", "(\"IsActive\" AND \"FirebaseInstallationId\" IS NOT NULL) OR\n(NOT \"IsActive\" AND \"FirebaseInstallationId\" IS NULL)");
                table.ForeignKey(
                    name: "FK_UserDevices_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_UserDevices_UserSessions_SessionId_UserId",
                    columns: x => new { x.SessionId, x.UserId },
                    principalTable: "UserSessions",
                    principalColumns: new[] { "Id", "UserId" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "NotificationOutbox",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                NotificationId = table.Column<Guid>(type: "uuid", nullable: false),
                UserDeviceId = table.Column<Guid>(type: "uuid", nullable: false),
                RecipientUserId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<short>(type: "smallint", nullable: false),
                AttemptCount = table.Column<int>(type: "integer", nullable: false),
                NextAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LeaseUntil = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ClaimToken = table.Column<Guid>(type: "uuid", nullable: true),
                ProcessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LastError = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_NotificationOutbox", x => x.Id);
                table.CheckConstraint("CK_NotificationOutbox_Accepted", "\"Status\" <> 3 OR \"LastError\" IS NULL");
                table.CheckConstraint("CK_NotificationOutbox_AttemptCount", "\"AttemptCount\" >= 0");
                table.CheckConstraint("CK_NotificationOutbox_State", "(\"Status\" = 1 AND \"NextAttemptAt\" IS NOT NULL AND \"ProcessedAt\" IS NULL\n    AND \"LeaseUntil\" IS NULL AND \"ClaimToken\" IS NULL) OR\n(\"Status\" = 2 AND \"NextAttemptAt\" IS NULL AND \"ProcessedAt\" IS NULL\n    AND \"LeaseUntil\" IS NOT NULL AND \"ClaimToken\" IS NOT NULL) OR\n(\"Status\" IN (3, 4, 5) AND \"NextAttemptAt\" IS NULL AND \"ProcessedAt\" IS NOT NULL\n    AND \"LeaseUntil\" IS NULL AND \"ClaimToken\" IS NULL)");
                table.CheckConstraint("CK_NotificationOutbox_Status", "\"Status\" BETWEEN 1 AND 5");
                table.CheckConstraint("CK_NotificationOutbox_Timestamps", "(\"NextAttemptAt\" IS NULL OR \"NextAttemptAt\" >= \"CreatedAt\") AND\n(\"LeaseUntil\" IS NULL OR \"LeaseUntil\" > \"CreatedAt\") AND\n(\"ProcessedAt\" IS NULL OR \"ProcessedAt\" >= \"CreatedAt\")");
                table.ForeignKey(
                    name: "FK_NotificationOutbox_Notifications_NotificationId_RecipientUs~",
                    columns: x => new { x.NotificationId, x.RecipientUserId },
                    principalTable: "Notifications",
                    principalColumns: new[] { "Id", "RecipientUserId" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_NotificationOutbox_UserDevices_UserDeviceId_RecipientUserId",
                    columns: x => new { x.UserDeviceId, x.RecipientUserId },
                    principalTable: "UserDevices",
                    principalColumns: new[] { "Id", "UserId" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_NotificationOutbox_LeaseUntil_Id",
            table: "NotificationOutbox",
            columns: new[] { "LeaseUntil", "Id" },
            filter: "\"Status\" = 2");

        migrationBuilder.CreateIndex(
            name: "IX_NotificationOutbox_NextAttemptAt_Id",
            table: "NotificationOutbox",
            columns: new[] { "NextAttemptAt", "Id" },
            filter: "\"Status\" = 1");

        migrationBuilder.CreateIndex(
            name: "IX_NotificationOutbox_NotificationId_RecipientUserId",
            table: "NotificationOutbox",
            columns: new[] { "NotificationId", "RecipientUserId" });

        migrationBuilder.CreateIndex(
            name: "IX_NotificationOutbox_NotificationId_UserDeviceId",
            table: "NotificationOutbox",
            columns: new[] { "NotificationId", "UserDeviceId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_NotificationOutbox_UserDeviceId_RecipientUserId",
            table: "NotificationOutbox",
            columns: new[] { "UserDeviceId", "RecipientUserId" });

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_CreatedAt_Id",
            table: "Notifications",
            columns: new[] { "CreatedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_MosqueId",
            table: "Notifications",
            column: "MosqueId");

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_RecipientUserId_CreatedAt_Id",
            table: "Notifications",
            columns: new[] { "RecipientUserId", "CreatedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_StudentGuardianId",
            table: "Notifications",
            column: "StudentGuardianId");

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_StudentId",
            table: "Notifications",
            column: "StudentId");

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_Unread",
            table: "Notifications",
            columns: new[] { "RecipientUserId", "CreatedAt", "Id" },
            filter: "\"ReadAt\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_UserDevices_FirebaseInstallationId",
            table: "UserDevices",
            column: "FirebaseInstallationId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UserDevices_SessionId",
            table: "UserDevices",
            column: "SessionId",
            unique: true,
            filter: "\"IsActive\" = TRUE");

        migrationBuilder.CreateIndex(
            name: "IX_UserDevices_SessionId_UserId",
            table: "UserDevices",
            columns: new[] { "SessionId", "UserId" });

        migrationBuilder.CreateIndex(
            name: "IX_UserDevices_UserId_IsActive",
            table: "UserDevices",
            columns: new[] { "UserId", "IsActive" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "NotificationOutbox");

        migrationBuilder.DropTable(
            name: "Notifications");

        migrationBuilder.DropTable(
            name: "UserDevices");
    }
}
