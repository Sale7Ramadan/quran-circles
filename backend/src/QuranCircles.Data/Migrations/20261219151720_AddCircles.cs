using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20261219151720_AddCircles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.CreateTable(
            name: "Circles",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                MosqueId = table.Column<Guid>(type: "uuid", nullable: false),
                LevelId = table.Column<Guid>(type: "uuid", nullable: true),
                Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                Description = table.Column<string>(type: "text", nullable: true),
                Gender = table.Column<short>(type: "smallint", nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Circles", x => x.Id);
                table.UniqueConstraint("AK_Circles_Id_MosqueId", x => new { x.Id, x.MosqueId });
                table.CheckConstraint("CK_Circles_Gender", "\"Gender\" IN (1, 2)");
                table.CheckConstraint("CK_Circles_Name", "\"Name\" <> ''");
                table.ForeignKey(
                    name: "FK_Circles_AspNetUsers_CreatedByUserId",
                    column: x => x.CreatedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Circles_AspNetUsers_UpdatedByUserId",
                    column: x => x.UpdatedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Circles_CircleLevels_LevelId_MosqueId",
                    columns: x => new { x.LevelId, x.MosqueId },
                    principalTable: "CircleLevels",
                    principalColumns: new[] { "Id", "MosqueId" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Circles_Mosques_MosqueId",
                    column: x => x.MosqueId,
                    principalTable: "Mosques",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "CircleSchedules",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CircleId = table.Column<Guid>(type: "uuid", nullable: false),
                DayOfWeek = table.Column<short>(type: "smallint", nullable: false),
                StartTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                EndTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CircleSchedules", x => x.Id);
                table.CheckConstraint("CK_CircleSchedules_Day", "\"DayOfWeek\" BETWEEN 0 AND 6");
                table.CheckConstraint("CK_CircleSchedules_Time", "\"EndTime\" > \"StartTime\"");
                table.ForeignKey(
                    name: "FK_CircleSchedules_Circles_CircleId",
                    column: x => x.CircleId,
                    principalTable: "Circles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "CircleTeachers",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CircleId = table.Column<Guid>(type: "uuid", nullable: false),
                TeacherMosqueId = table.Column<Guid>(type: "uuid", nullable: false),
                MosqueId = table.Column<Guid>(type: "uuid", nullable: false),
                AssignedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                EndedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                AssignedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CircleTeachers", x => x.Id);
                table.UniqueConstraint("AK_CircleTeachers_Id_CircleId", x => new { x.Id, x.CircleId });
                table.CheckConstraint("CK_CircleTeachers_End", "\"EndedAt\" IS NULL OR \"EndedAt\" >= \"AssignedAt\"");
                table.ForeignKey(
                    name: "FK_CircleTeachers_AspNetUsers_AssignedByUserId",
                    column: x => x.AssignedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CircleTeachers_Circles_CircleId_MosqueId",
                    columns: x => new { x.CircleId, x.MosqueId },
                    principalTable: "Circles",
                    principalColumns: new[] { "Id", "MosqueId" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CircleTeachers_TeacherMosques_TeacherMosqueId_MosqueId",
                    columns: x => new { x.TeacherMosqueId, x.MosqueId },
                    principalTable: "TeacherMosques",
                    principalColumns: new[] { "Id", "MosqueId" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44)");

        migrationBuilder.CreateIndex(
            name: "IX_Circles_CreatedByUserId",
            table: "Circles",
            column: "CreatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Circles_LevelId_MosqueId",
            table: "Circles",
            columns: new[] { "LevelId", "MosqueId" });

        migrationBuilder.CreateIndex(
            name: "IX_Circles_MosqueId_Name",
            table: "Circles",
            columns: new[] { "MosqueId", "Name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Circles_UpdatedByUserId",
            table: "Circles",
            column: "UpdatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_CircleSchedules_CircleId_DayOfWeek",
            table: "CircleSchedules",
            columns: new[] { "CircleId", "DayOfWeek" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_CircleTeachers_AssignedByUserId",
            table: "CircleTeachers",
            column: "AssignedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_CircleTeachers_CircleId",
            table: "CircleTeachers",
            column: "CircleId",
            unique: true,
            filter: "\"EndedAt\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_CircleTeachers_CircleId_MosqueId",
            table: "CircleTeachers",
            columns: new[] { "CircleId", "MosqueId" });

        migrationBuilder.CreateIndex(
            name: "IX_CircleTeachers_TeacherMosqueId_EndedAt",
            table: "CircleTeachers",
            columns: new[] { "TeacherMosqueId", "EndedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_CircleTeachers_TeacherMosqueId_MosqueId",
            table: "CircleTeachers",
            columns: new[] { "TeacherMosqueId", "MosqueId" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CircleSchedules");

        migrationBuilder.DropTable(
            name: "CircleTeachers");

        migrationBuilder.DropTable(
            name: "Circles");

        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36)");
    }
}
