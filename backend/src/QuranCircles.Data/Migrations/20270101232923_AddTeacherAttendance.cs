using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20270101232923_AddTeacherAttendance : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.CreateTable(
            name: "TeacherCheckIns",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CircleId = table.Column<Guid>(type: "uuid", nullable: false),
                CircleTeacherId = table.Column<Guid>(type: "uuid", nullable: false),
                SubmittedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                LessonTopic = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                SubmittedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TeacherCheckIns", x => x.Id);
                table.CheckConstraint("CK_TeacherCheckIns_Topic", "char_length(btrim(\"LessonTopic\")) BETWEEN 1 AND 300");
                table.ForeignKey(
                    name: "FK_TeacherCheckIns_AspNetUsers_SubmittedByUserId",
                    column: x => x.SubmittedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_TeacherCheckIns_CircleTeachers_CircleTeacherId_CircleId",
                    columns: x => new { x.CircleTeacherId, x.CircleId },
                    principalTable: "CircleTeachers",
                    principalColumns: new[] { "Id", "CircleId" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 70, 71, 72, 73, 74, 75, 76, 77, 78, 79, 80, 81)");

        migrationBuilder.CreateIndex(
            name: "IX_TeacherCheckIns_CircleId_Date",
            table: "TeacherCheckIns",
            columns: new[] { "CircleId", "Date" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_TeacherCheckIns_CircleTeacherId_CircleId",
            table: "TeacherCheckIns",
            columns: new[] { "CircleTeacherId", "CircleId" });

        migrationBuilder.CreateIndex(
            name: "IX_TeacherCheckIns_SubmittedByUserId",
            table: "TeacherCheckIns",
            column: "SubmittedByUserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "TeacherCheckIns");
        // Retain action 81 so a rollback can keep existing teacher check-in audit history.
    }
}
