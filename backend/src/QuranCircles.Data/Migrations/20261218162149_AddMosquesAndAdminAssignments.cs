using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20261218162149_AddMosquesAndAdminAssignments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_NoMosqueYet",
            table: "AuditLogs");

        migrationBuilder.CreateTable(
            name: "Mosques",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "text", nullable: true),
                Address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                PhoneNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                LogoPath = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Mosques", x => x.Id);
                table.ForeignKey(
                    name: "FK_Mosques_AspNetUsers_CreatedByUserId",
                    column: x => x.CreatedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Mosques_AspNetUsers_UpdatedByUserId",
                    column: x => x.UpdatedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "MosqueAdmins",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                MosqueId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                AssignedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                AssignedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                EndedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MosqueAdmins", x => x.Id);
                table.CheckConstraint("CK_MosqueAdmins_EndedAt", "\"EndedAt\" IS NULL OR \"EndedAt\" >= \"AssignedAt\"");
                table.ForeignKey(
                    name: "FK_MosqueAdmins_AspNetUsers_AssignedByUserId",
                    column: x => x.AssignedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_MosqueAdmins_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_MosqueAdmins_Mosques_MosqueId",
                    column: x => x.MosqueId,
                    principalTable: "Mosques",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_MosqueAdmins_AssignedByUserId",
            table: "MosqueAdmins",
            column: "AssignedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_MosqueAdmins_MosqueId_UserId",
            table: "MosqueAdmins",
            columns: new[] { "MosqueId", "UserId" },
            unique: true,
            filter: "\"EndedAt\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_MosqueAdmins_UserId_MosqueId",
            table: "MosqueAdmins",
            columns: new[] { "UserId", "MosqueId" },
            filter: "\"EndedAt\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Mosques_CreatedByUserId",
            table: "Mosques",
            column: "CreatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Mosques_UpdatedByUserId",
            table: "Mosques",
            column: "UpdatedByUserId");

        migrationBuilder.AddForeignKey(
            name: "FK_AuditLogs_Mosques_MosqueId",
            table: "AuditLogs",
            column: "MosqueId",
            principalTable: "Mosques",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_AuditLogs_Mosques_MosqueId",
            table: "AuditLogs");

        migrationBuilder.DropTable(
            name: "MosqueAdmins");

        migrationBuilder.DropTable(
            name: "Mosques");

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_NoMosqueYet",
            table: "AuditLogs",
            sql: "\"MosqueId\" IS NULL");
    }
}
