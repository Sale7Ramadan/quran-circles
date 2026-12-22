using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20261222115018_AddAttendance : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.CreateTable(
            name: "CircleSessions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CircleId = table.Column<Guid>(type: "uuid", nullable: false),
                CircleTeacherId = table.Column<Guid>(type: "uuid", nullable: false),
                SessionDate = table.Column<DateOnly>(type: "date", nullable: false),
                StartTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                EndTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CircleSessions", x => x.Id);
                table.UniqueConstraint("AK_CircleSessions_Id_CircleId", x => new { x.Id, x.CircleId });
                table.CheckConstraint("CK_CircleSessions_Time", "\"EndTime\" > \"StartTime\"");
                table.ForeignKey(
                    name: "FK_CircleSessions_AspNetUsers_CreatedByUserId",
                    column: x => x.CreatedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CircleSessions_CircleTeachers_CircleTeacherId_CircleId",
                    columns: x => new { x.CircleTeacherId, x.CircleId },
                    principalTable: "CircleTeachers",
                    principalColumns: new[] { "Id", "CircleId" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CircleSessions_Circles_CircleId",
                    column: x => x.CircleId,
                    principalTable: "Circles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "AttendanceRecords",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CircleSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                StudentEnrollmentId = table.Column<Guid>(type: "uuid", nullable: false),
                CircleId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<short>(type: "smallint", nullable: false),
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
                table.PrimaryKey("PK_AttendanceRecords", x => x.Id);
                table.CheckConstraint("CK_AttendanceRecords_Metadata", "((\"UpdatedAt\" IS NULL AND \"UpdatedByUserId\" IS NULL) OR\n (\"UpdatedAt\" IS NOT NULL AND \"UpdatedByUserId\" IS NOT NULL AND \"UpdatedAt\" >= \"CreatedAt\")) AND\n((\"DeletedAt\" IS NULL AND \"DeletedByUserId\" IS NULL) OR\n (\"DeletedAt\" IS NOT NULL AND \"DeletedByUserId\" IS NOT NULL AND \"DeletedAt\" >= \"CreatedAt\"))");
                table.CheckConstraint("CK_AttendanceRecords_Notes", "\"Notes\" IS NULL OR length(\"Notes\") <= 10000");
                table.CheckConstraint("CK_AttendanceRecords_Status", "\"Status\" IN (1, 2, 3)");
                table.ForeignKey(
                    name: "FK_AttendanceRecords_AspNetUsers_CreatedByUserId",
                    column: x => x.CreatedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_AttendanceRecords_AspNetUsers_DeletedByUserId",
                    column: x => x.DeletedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_AttendanceRecords_AspNetUsers_UpdatedByUserId",
                    column: x => x.UpdatedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_AttendanceRecords_CircleSessions_CircleSessionId_CircleId",
                    columns: x => new { x.CircleSessionId, x.CircleId },
                    principalTable: "CircleSessions",
                    principalColumns: new[] { "Id", "CircleId" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_AttendanceRecords_StudentEnrollments_StudentEnrollmentId_Ci~",
                    columns: x => new { x.StudentEnrollmentId, x.CircleId },
                    principalTable: "StudentEnrollments",
                    principalColumns: new[] { "Id", "CircleId" },
                    onDelete: ReferentialAction.Restrict);
            });


        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60)");

        migrationBuilder.CreateIndex(
            name: "IX_AttendanceRecords_CircleSessionId_CircleId",
            table: "AttendanceRecords",
            columns: new[] { "CircleSessionId", "CircleId" });

        migrationBuilder.CreateIndex(
            name: "IX_AttendanceRecords_CircleSessionId_StudentEnrollmentId",
            table: "AttendanceRecords",
            columns: new[] { "CircleSessionId", "StudentEnrollmentId" },
            unique: true,
            filter: "\"DeletedAt\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_AttendanceRecords_CreatedByUserId",
            table: "AttendanceRecords",
            column: "CreatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_AttendanceRecords_DeletedByUserId",
            table: "AttendanceRecords",
            column: "DeletedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_AttendanceRecords_StudentEnrollmentId_CircleId",
            table: "AttendanceRecords",
            columns: new[] { "StudentEnrollmentId", "CircleId" });

        migrationBuilder.CreateIndex(
            name: "IX_AttendanceRecords_StudentEnrollmentId_CircleSessionId",
            table: "AttendanceRecords",
            columns: new[] { "StudentEnrollmentId", "CircleSessionId" },
            filter: "\"DeletedAt\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_AttendanceRecords_UpdatedByUserId",
            table: "AttendanceRecords",
            column: "UpdatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_CircleSessions_CircleId_SessionDate",
            table: "CircleSessions",
            columns: new[] { "CircleId", "SessionDate" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_CircleSessions_CircleTeacherId",
            table: "CircleSessions",
            column: "CircleTeacherId");

        migrationBuilder.CreateIndex(
            name: "IX_CircleSessions_CircleTeacherId_CircleId",
            table: "CircleSessions",
            columns: new[] { "CircleTeacherId", "CircleId" });

        migrationBuilder.CreateIndex(
            name: "IX_CircleSessions_CreatedByUserId",
            table: "CircleSessions",
            column: "CreatedByUserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AttendanceRecords");

        migrationBuilder.DropTable(
            name: "CircleSessions");

        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        // Keep attendance audit codes valid even when rolling back tables; AuditLogs are immutable.
        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60)");
    }
}
