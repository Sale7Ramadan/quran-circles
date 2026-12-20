using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20261220115346_AddRecitationRecords : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.CreateTable(
            name: "RecitationRecords",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                StudentEnrollmentId = table.Column<Guid>(type: "uuid", nullable: false),
                CircleTeacherId = table.Column<Guid>(type: "uuid", nullable: false),
                CircleId = table.Column<Guid>(type: "uuid", nullable: false),
                RecitationAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                JuzNumber = table.Column<short>(type: "smallint", nullable: false),
                FromPage = table.Column<short>(type: "smallint", nullable: false),
                ToPage = table.Column<short>(type: "smallint", nullable: false),
                MemorizationText = table.Column<string>(type: "text", nullable: true),
                RecitationText = table.Column<string>(type: "text", nullable: true),
                Notes = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                DeletedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RecitationRecords", x => x.Id);
                table.CheckConstraint("CK_RecitationRecords_Metadata", "((\"UpdatedAt\" IS NULL AND \"UpdatedByUserId\" IS NULL) OR\n (\"UpdatedAt\" IS NOT NULL AND \"UpdatedByUserId\" IS NOT NULL AND \"UpdatedAt\" >= \"CreatedAt\")) AND\n((\"DeletedAt\" IS NULL AND \"DeletedByUserId\" IS NULL) OR\n (\"DeletedAt\" IS NOT NULL AND \"DeletedByUserId\" IS NOT NULL AND \"DeletedAt\" >= \"CreatedAt\")) AND\n\"RecitationAt\" <= COALESCE(\"UpdatedAt\", \"CreatedAt\")");
                table.CheckConstraint("CK_RecitationRecords_Range", "\"JuzNumber\" BETWEEN 1 AND 30 AND \"FromPage\" >= 1 AND \"ToPage\" >= \"FromPage\" AND \"ToPage\" <= 604");
                table.CheckConstraint("CK_RecitationRecords_Text", "(\"MemorizationText\" IS NULL OR length(\"MemorizationText\") <= 10000) AND\n(\"RecitationText\" IS NULL OR length(\"RecitationText\") <= 10000) AND\n(\"Notes\" IS NULL OR length(\"Notes\") <= 10000)");
                table.ForeignKey(
                    name: "FK_RecitationRecords_AspNetUsers_CreatedByUserId",
                    column: x => x.CreatedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RecitationRecords_AspNetUsers_DeletedByUserId",
                    column: x => x.DeletedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RecitationRecords_AspNetUsers_UpdatedByUserId",
                    column: x => x.UpdatedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RecitationRecords_CircleTeachers_CircleTeacherId_CircleId",
                    columns: x => new { x.CircleTeacherId, x.CircleId },
                    principalTable: "CircleTeachers",
                    principalColumns: new[] { "Id", "CircleId" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RecitationRecords_StudentEnrollments_StudentEnrollmentId_Ci~",
                    columns: x => new { x.StudentEnrollmentId, x.CircleId },
                    principalTable: "StudentEnrollments",
                    principalColumns: new[] { "Id", "CircleId" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50)");

        migrationBuilder.CreateIndex(
            name: "IX_RecitationRecords_CircleTeacherId_CircleId",
            table: "RecitationRecords",
            columns: new[] { "CircleTeacherId", "CircleId" });

        migrationBuilder.CreateIndex(
            name: "IX_RecitationRecords_CircleTeacherId_RecitationAt_Id",
            table: "RecitationRecords",
            columns: new[] { "CircleTeacherId", "RecitationAt", "Id" },
            filter: "\"DeletedAt\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_RecitationRecords_CreatedByUserId",
            table: "RecitationRecords",
            column: "CreatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_RecitationRecords_DeletedByUserId",
            table: "RecitationRecords",
            column: "DeletedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_RecitationRecords_StudentEnrollmentId_CircleId",
            table: "RecitationRecords",
            columns: new[] { "StudentEnrollmentId", "CircleId" });

        migrationBuilder.CreateIndex(
            name: "IX_RecitationRecords_StudentEnrollmentId_RecitationAt_Id",
            table: "RecitationRecords",
            columns: new[] { "StudentEnrollmentId", "RecitationAt", "Id" },
            filter: "\"DeletedAt\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_RecitationRecords_UpdatedByUserId",
            table: "RecitationRecords",
            column: "UpdatedByUserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "RecitationRecords");

        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47)");
    }
}
