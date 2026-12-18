using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20261218213526_AddGuardians : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.CreateTable(
            name: "Guardians",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                FullName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Guardians", x => x.Id);
                table.CheckConstraint("CK_Guardians_Name", "\"FullName\" <> ''");
                table.ForeignKey(
                    name: "FK_Guardians_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "StudentGuardians",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                GuardianId = table.Column<Guid>(type: "uuid", nullable: false),
                LinkedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LinkedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                EndedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudentGuardians", x => x.Id);
                table.CheckConstraint("CK_StudentGuardians_End", "\"EndedAt\" IS NULL OR \"EndedAt\" >= \"LinkedAt\"");
                table.ForeignKey(
                    name: "FK_StudentGuardians_AspNetUsers_LinkedByUserId",
                    column: x => x.LinkedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_StudentGuardians_Guardians_GuardianId",
                    column: x => x.GuardianId,
                    principalTable: "Guardians",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_StudentGuardians_Students_StudentId",
                    column: x => x.StudentId,
                    principalTable: "Students",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31)");

        migrationBuilder.CreateIndex(
            name: "IX_Guardians_UserId",
            table: "Guardians",
            column: "UserId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_StudentGuardians_GuardianId_EndedAt",
            table: "StudentGuardians",
            columns: new[] { "GuardianId", "EndedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_StudentGuardians_LinkedByUserId",
            table: "StudentGuardians",
            column: "LinkedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_StudentGuardians_StudentId",
            table: "StudentGuardians",
            column: "StudentId",
            unique: true,
            filter: "\"EndedAt\" IS NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "StudentGuardians");

        migrationBuilder.DropTable(
            name: "Guardians");

        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27)");
    }
}
