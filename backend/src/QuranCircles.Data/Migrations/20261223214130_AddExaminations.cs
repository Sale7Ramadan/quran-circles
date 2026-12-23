using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20261223214130_AddExaminations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        migrationBuilder.CreateTable(
            name: "Examinations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                StudentEnrollmentId = table.Column<Guid>(type: "uuid", nullable: false),
                CircleTeacherId = table.Column<Guid>(type: "uuid", nullable: false),
                CircleId = table.Column<Guid>(type: "uuid", nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                ExaminationAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Result = table.Column<short>(type: "smallint", nullable: false),
                Notes = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                DeletedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Examinations", x => x.Id);
                table.CheckConstraint("CK_Examinations_Metadata", "((\"UpdatedAt\" IS NULL AND \"UpdatedByUserId\" IS NULL) OR\n (\"UpdatedAt\" IS NOT NULL AND \"UpdatedByUserId\" IS NOT NULL AND \"UpdatedAt\" >= \"CreatedAt\")) AND\n((\"DeletedAt\" IS NULL AND \"DeletedByUserId\" IS NULL) OR\n (\"DeletedAt\" IS NOT NULL AND \"DeletedByUserId\" IS NOT NULL AND \"DeletedAt\" >= \"CreatedAt\")) AND\n\"ExaminationAt\" <= COALESCE(\"UpdatedAt\", \"CreatedAt\")");
                table.CheckConstraint("CK_Examinations_Notes", "\"Notes\" IS NULL OR length(\"Notes\") <= 10000");
                table.CheckConstraint("CK_Examinations_Result", "\"Result\" IN (1, 2)");
                table.CheckConstraint("CK_Examinations_Title", "length(btrim(\"Title\")) > 0 AND length(\"Title\") <= 200");
                table.ForeignKey(
                    name: "FK_Examinations_AspNetUsers_CreatedByUserId",
                    column: x => x.CreatedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Examinations_AspNetUsers_DeletedByUserId",
                    column: x => x.DeletedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Examinations_AspNetUsers_UpdatedByUserId",
                    column: x => x.UpdatedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Examinations_CircleTeachers_CircleTeacherId_CircleId",
                    columns: x => new { x.CircleTeacherId, x.CircleId },
                    principalTable: "CircleTeachers",
                    principalColumns: new[] { "Id", "CircleId" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Examinations_StudentEnrollments_StudentEnrollmentId_CircleId",
                    columns: x => new { x.StudentEnrollmentId, x.CircleId },
                    principalTable: "StudentEnrollments",
                    principalColumns: new[] { "Id", "CircleId" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ExaminationQuestions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ExaminationId = table.Column<Guid>(type: "uuid", nullable: false),
                QuestionNumber = table.Column<short>(type: "smallint", nullable: false),
                QuestionText = table.Column<string>(type: "text", nullable: true),
                MaxScore = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                ObtainedScore = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                Notes = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExaminationQuestions", x => x.Id);
                table.CheckConstraint("CK_ExaminationQuestions_Number", "\"QuestionNumber\" >= 1");
                table.CheckConstraint("CK_ExaminationQuestions_Scores", "((\"MaxScore\" IS NULL AND \"ObtainedScore\" IS NULL) OR\n (\"MaxScore\" IS NOT NULL AND \"ObtainedScore\" IS NOT NULL AND\n  \"MaxScore\" > 0 AND \"ObtainedScore\" >= 0 AND \"ObtainedScore\" <= \"MaxScore\"))");
                table.CheckConstraint("CK_ExaminationQuestions_Text", "(\"QuestionText\" IS NULL OR length(\"QuestionText\") <= 10000) AND\n(\"Notes\" IS NULL OR length(\"Notes\") <= 10000)");
                table.ForeignKey(
                    name: "FK_ExaminationQuestions_Examinations_ExaminationId",
                    column: x => x.ExaminationId,
                    principalTable: "Examinations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63)");

        migrationBuilder.CreateIndex(
            name: "IX_ExaminationQuestions_ExaminationId_QuestionNumber",
            table: "ExaminationQuestions",
            columns: new[] { "ExaminationId", "QuestionNumber" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Examinations_CircleTeacherId_CircleId",
            table: "Examinations",
            columns: new[] { "CircleTeacherId", "CircleId" });

        migrationBuilder.CreateIndex(
            name: "IX_Examinations_CircleTeacherId_ExaminationAt_Id",
            table: "Examinations",
            columns: new[] { "CircleTeacherId", "ExaminationAt", "Id" },
            filter: "\"DeletedAt\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Examinations_CreatedByUserId",
            table: "Examinations",
            column: "CreatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Examinations_DeletedByUserId",
            table: "Examinations",
            column: "DeletedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Examinations_StudentEnrollmentId_CircleId",
            table: "Examinations",
            columns: new[] { "StudentEnrollmentId", "CircleId" });

        migrationBuilder.CreateIndex(
            name: "IX_Examinations_StudentEnrollmentId_ExaminationAt_Id",
            table: "Examinations",
            columns: new[] { "StudentEnrollmentId", "ExaminationAt", "Id" },
            filter: "\"DeletedAt\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Examinations_UpdatedByUserId",
            table: "Examinations",
            column: "UpdatedByUserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ExaminationQuestions");

        migrationBuilder.DropTable(
            name: "Examinations");

        migrationBuilder.DropCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs");

        // Keep examination audit codes valid even when rolling back tables; AuditLogs are immutable.
        migrationBuilder.AddCheckConstraint(
            name: "CK_AuditLogs_Action",
            table: "AuditLogs",
            sql: "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63)");
    }
}
