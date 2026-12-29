using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20261229230158_AddLibraryMedia : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.CreateTable(
            name: "EducationalAttachments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                SectionId = table.Column<Guid>(type: "uuid", nullable: false),
                UploadId = table.Column<Guid>(type: "uuid", nullable: false),
                OriginalSha256 = table.Column<byte[]>(type: "bytea", nullable: false),
                FileType = table.Column<short>(type: "smallint", nullable: false),
                FilePath = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EducationalAttachments", x => x.Id);
                table.CheckConstraint("CK_EducationalAttachments_Order", "\"DisplayOrder\" >= 0");
                table.CheckConstraint("CK_EducationalAttachments_Size", "\"FileSizeBytes\" > 0");
                table.CheckConstraint("CK_EducationalAttachments_Source", "octet_length(\"OriginalSha256\") = 32");
                table.CheckConstraint("CK_EducationalAttachments_Type", "\"FileType\" IN (1, 2)");
                table.ForeignKey(
                    name: "FK_EducationalAttachments_EducationalSections_SectionId",
                    column: x => x.SectionId,
                    principalTable: "EducationalSections",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 70, 71, 72, 73, 74, 75, 76, 77, 78, 79, 80)");

        migrationBuilder.CreateIndex(
            name: "IX_EducationalAttachments_SectionId_DisplayOrder_Id",
            table: "EducationalAttachments",
            columns: new[] { "SectionId", "DisplayOrder", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_EducationalAttachments_UploadId",
            table: "EducationalAttachments",
            column: "UploadId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EducationalAttachments");

        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 70, 71, 72, 73, 74, 75)");
    }
}
