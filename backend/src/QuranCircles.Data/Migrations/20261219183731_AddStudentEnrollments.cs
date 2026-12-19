using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20261219183731_AddStudentEnrollments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.CreateTable(
            name: "StudentEnrollments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                StudentMosqueId = table.Column<Guid>(type: "uuid", nullable: false),
                CircleId = table.Column<Guid>(type: "uuid", nullable: false),
                MosqueId = table.Column<Guid>(type: "uuid", nullable: false),
                EnrolledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                EndedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                EnrolledByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                EndedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudentEnrollments", x => x.Id);
                table.UniqueConstraint("AK_StudentEnrollments_Id_CircleId", x => new { x.Id, x.CircleId });
                table.CheckConstraint("CK_StudentEnrollments_End", "(\"EndedAt\" IS NULL AND \"EndedByUserId\" IS NULL) OR\n(\"EndedAt\" IS NOT NULL AND \"EndedAt\" >= \"EnrolledAt\" AND \"EndedByUserId\" IS NOT NULL)");
                table.ForeignKey(
                    name: "FK_StudentEnrollments_AspNetUsers_EndedByUserId",
                    column: x => x.EndedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_StudentEnrollments_AspNetUsers_EnrolledByUserId",
                    column: x => x.EnrolledByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_StudentEnrollments_Circles_CircleId_MosqueId",
                    columns: x => new { x.CircleId, x.MosqueId },
                    principalTable: "Circles",
                    principalColumns: new[] { "Id", "MosqueId" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_StudentEnrollments_StudentMosques_StudentMosqueId_MosqueId",
                    columns: x => new { x.StudentMosqueId, x.MosqueId },
                    principalTable: "StudentMosques",
                    principalColumns: new[] { "Id", "MosqueId" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47)");

        migrationBuilder.CreateIndex(
            name: "IX_StudentEnrollments_CircleId_EndedAt",
            table: "StudentEnrollments",
            columns: new[] { "CircleId", "EndedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_StudentEnrollments_CircleId_MosqueId",
            table: "StudentEnrollments",
            columns: new[] { "CircleId", "MosqueId" });

        migrationBuilder.CreateIndex(
            name: "IX_StudentEnrollments_EndedByUserId",
            table: "StudentEnrollments",
            column: "EndedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_StudentEnrollments_EnrolledByUserId",
            table: "StudentEnrollments",
            column: "EnrolledByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_StudentEnrollments_StudentMosqueId",
            table: "StudentEnrollments",
            column: "StudentMosqueId",
            unique: true,
            filter: "\"EndedAt\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_StudentEnrollments_StudentMosqueId_MosqueId",
            table: "StudentEnrollments",
            columns: new[] { "StudentMosqueId", "MosqueId" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "StudentEnrollments");

        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44)");
    }
}
