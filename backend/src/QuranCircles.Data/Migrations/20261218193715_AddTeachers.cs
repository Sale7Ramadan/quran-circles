using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20261218193715_AddTeachers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.CreateTable(
            name: "Teachers",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                FullName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Gender = table.Column<short>(type: "smallint", nullable: false),
                ProfileImagePath = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Teachers", x => x.Id);
                table.CheckConstraint("CK_Teachers_Gender", "\"Gender\" IN (1, 2)");
                table.CheckConstraint("CK_Teachers_Name", "\"FullName\" <> ''");
                table.CheckConstraint("CK_Teachers_Photo", "\"Gender\" = 1 OR \"ProfileImagePath\" IS NULL");
                table.ForeignKey(
                    name: "FK_Teachers_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "TeacherMosques",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TeacherId = table.Column<Guid>(type: "uuid", nullable: false),
                MosqueId = table.Column<Guid>(type: "uuid", nullable: false),
                JoinedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                JoinedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                EndedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                EndedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TeacherMosques", x => x.Id);
                table.UniqueConstraint("AK_TeacherMosques_Id_MosqueId", x => new { x.Id, x.MosqueId });
                table.CheckConstraint("CK_TeacherMosques_End", "(\"EndedAt\" IS NULL AND \"EndedByUserId\" IS NULL) OR\n(\"EndedAt\" IS NOT NULL AND \"EndedAt\" >= \"JoinedAt\" AND \"EndedByUserId\" IS NOT NULL)");
                table.ForeignKey(
                    name: "FK_TeacherMosques_AspNetUsers_EndedByUserId",
                    column: x => x.EndedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_TeacherMosques_AspNetUsers_JoinedByUserId",
                    column: x => x.JoinedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_TeacherMosques_Mosques_MosqueId",
                    column: x => x.MosqueId,
                    principalTable: "Mosques",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_TeacherMosques_Teachers_TeacherId",
                    column: x => x.TeacherId,
                    principalTable: "Teachers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23)");

        migrationBuilder.CreateIndex(
            name: "IX_TeacherMosques_EndedByUserId",
            table: "TeacherMosques",
            column: "EndedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_TeacherMosques_JoinedByUserId",
            table: "TeacherMosques",
            column: "JoinedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_TeacherMosques_MosqueId_TeacherId",
            table: "TeacherMosques",
            columns: new[] { "MosqueId", "TeacherId" },
            unique: true,
            filter: "\"EndedAt\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_TeacherMosques_TeacherId_MosqueId",
            table: "TeacherMosques",
            columns: new[] { "TeacherId", "MosqueId" },
            filter: "\"EndedAt\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Teachers_UserId",
            table: "Teachers",
            column: "UserId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "TeacherMosques");

        migrationBuilder.DropTable(
            name: "Teachers");

        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18)");
    }
}
