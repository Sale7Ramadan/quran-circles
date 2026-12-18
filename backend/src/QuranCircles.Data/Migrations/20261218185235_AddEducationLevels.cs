using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20261218185235_AddEducationLevels : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.CreateTable(
            name: "EducationLevels",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:IdentitySequenceOptions", "'7', '1', '', '', 'False', '1'")
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EducationLevels", x => x.Id);
                table.CheckConstraint("CK_EducationLevels_DisplayOrder", "\"DisplayOrder\" >= 0");
                table.CheckConstraint("CK_EducationLevels_Name", "\"Name\" <> ''");
            });

        migrationBuilder.InsertData(
            table: "EducationLevels",
            columns: new[] { "Id", "CreatedAt", "DisplayOrder", "IsActive", "Name", "UpdatedAt" },
            values: new object[,]
            {
                { 1, new DateTime(2026, 12, 18, 0, 0, 0, 0, DateTimeKind.Utc), 1, true, "دون تعليم", null },
                { 2, new DateTime(2026, 12, 18, 0, 0, 0, 0, DateTimeKind.Utc), 2, true, "محو أمية", null },
                { 3, new DateTime(2026, 12, 18, 0, 0, 0, 0, DateTimeKind.Utc), 3, true, "ابتدائي", null },
                { 4, new DateTime(2026, 12, 18, 0, 0, 0, 0, DateTimeKind.Utc), 4, true, "إعدادي", null },
                { 5, new DateTime(2026, 12, 18, 0, 0, 0, 0, DateTimeKind.Utc), 5, true, "ثانوي", null },
                { 6, new DateTime(2026, 12, 18, 0, 0, 0, 0, DateTimeKind.Utc), 6, true, "جامعي", null }
            });

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18)");

        migrationBuilder.CreateIndex(
            name: "IX_EducationLevels_Name",
            table: "EducationLevels",
            column: "Name",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EducationLevels");

        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13)");
    }
}
