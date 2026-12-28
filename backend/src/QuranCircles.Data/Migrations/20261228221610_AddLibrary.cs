using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20261228221610_AddLibrary : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.CreateTable(
            name: "EducationalCategories",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                Description = table.Column<string>(type: "text", nullable: true),
                ImagePath = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EducationalCategories", x => x.Id);
                table.CheckConstraint("CK_EducationalCategories_DisplayOrder", "\"DisplayOrder\" >= 0");
                table.CheckConstraint("CK_EducationalCategories_Name", "btrim(\"Name\") <> ''");
            });

        migrationBuilder.CreateTable(
            name: "EducationalContents",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "text", nullable: true),
                CoverImagePath = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                IsPublished = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EducationalContents", x => x.Id);
                table.CheckConstraint("CK_EducationalContents_DisplayOrder", "\"DisplayOrder\" >= 0");
                table.CheckConstraint("CK_EducationalContents_Title", "btrim(\"Title\") <> ''");
                table.ForeignKey(
                    name: "FK_EducationalContents_AspNetUsers_CreatedByUserId",
                    column: x => x.CreatedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_EducationalContents_AspNetUsers_UpdatedByUserId",
                    column: x => x.UpdatedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_EducationalContents_EducationalCategories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "EducationalCategories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "EducationalSections",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ContentId = table.Column<Guid>(type: "uuid", nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Body = table.Column<string>(type: "text", nullable: true),
                DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EducationalSections", x => x.Id);
                table.CheckConstraint("CK_EducationalSections_DisplayOrder", "\"DisplayOrder\" >= 0");
                table.CheckConstraint("CK_EducationalSections_Title", "btrim(\"Title\") <> ''");
                table.ForeignKey(
                    name: "FK_EducationalSections_EducationalContents_ContentId",
                    column: x => x.ContentId,
                    principalTable: "EducationalContents",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 70, 71, 72, 73, 74, 75)");

        migrationBuilder.CreateIndex(
            name: "IX_EducationalCategories_DisplayOrder_Id",
            table: "EducationalCategories",
            columns: new[] { "DisplayOrder", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_EducationalContents_CategoryId_DisplayOrder_Id",
            table: "EducationalContents",
            columns: new[] { "CategoryId", "DisplayOrder", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_EducationalContents_CreatedByUserId",
            table: "EducationalContents",
            column: "CreatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_EducationalContents_DisplayOrder_Id",
            table: "EducationalContents",
            columns: new[] { "DisplayOrder", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_EducationalContents_UpdatedByUserId",
            table: "EducationalContents",
            column: "UpdatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_EducationalSections_ContentId_DisplayOrder_Id",
            table: "EducationalSections",
            columns: new[] { "ContentId", "DisplayOrder", "Id" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EducationalSections");

        migrationBuilder.DropTable(
            name: "EducationalContents");

        migrationBuilder.DropTable(
            name: "EducationalCategories");

        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63)");
    }
}
