using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20261218202353_AddStudents : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.CreateTable(
            name: "Students",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                FullName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                FatherName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                MotherName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Gender = table.Column<short>(type: "smallint", nullable: false),
                BirthYear = table.Column<short>(type: "smallint", nullable: false),
                Country = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                EducationLevelId = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Students", x => x.Id);
                table.CheckConstraint("CK_Students_BirthYear", "\"BirthYear\" BETWEEN 1900 AND EXTRACT(YEAR FROM CURRENT_TIMESTAMP AT TIME ZONE 'UTC')::integer");
                table.CheckConstraint("CK_Students_Gender", "\"Gender\" IN (1, 2)");
                table.CheckConstraint("CK_Students_Names", "\"FullName\" <> '' AND \"FatherName\" <> '' AND \"MotherName\" <> ''");
                table.ForeignKey(
                    name: "FK_Students_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Students_EducationLevels_EducationLevelId",
                    column: x => x.EducationLevelId,
                    principalTable: "EducationLevels",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "StudentMosques",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                MosqueId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<short>(type: "smallint", nullable: false),
                JoinedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                EndedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudentMosques", x => x.Id);
                table.UniqueConstraint("AK_StudentMosques_Id_MosqueId", x => new { x.Id, x.MosqueId });
                table.CheckConstraint("CK_StudentMosques_Status", "(\"Status\" = 1 AND \"EndedAt\" IS NULL) OR\n(\"Status\" = 2 AND \"EndedAt\" IS NOT NULL AND \"EndedAt\" >= \"JoinedAt\")");
                table.ForeignKey(
                    name: "FK_StudentMosques_AspNetUsers_CreatedByUserId",
                    column: x => x.CreatedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_StudentMosques_Mosques_MosqueId",
                    column: x => x.MosqueId,
                    principalTable: "Mosques",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_StudentMosques_Students_StudentId",
                    column: x => x.StudentId,
                    principalTable: "Students",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27)");

        migrationBuilder.CreateIndex(
            name: "IX_StudentMosques_CreatedByUserId",
            table: "StudentMosques",
            column: "CreatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_StudentMosques_MosqueId_StudentId",
            table: "StudentMosques",
            columns: new[] { "MosqueId", "StudentId" },
            filter: "\"EndedAt\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_StudentMosques_StudentId",
            table: "StudentMosques",
            column: "StudentId",
            unique: true,
            filter: "\"EndedAt\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Students_EducationLevelId",
            table: "Students",
            column: "EducationLevelId");

        migrationBuilder.CreateIndex(
            name: "IX_Students_UserId",
            table: "Students",
            column: "UserId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "StudentMosques");

        migrationBuilder.DropTable(
            name: "Students");

        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23)");
    }
}
