using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20261230000736_AddCircleHistory : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_CircleSchedules_CircleId_DayOfWeek",
            table: "CircleSchedules");

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidFrom",
            table: "CircleSchedules",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidTo",
            table: "CircleSchedules",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "CircleSuspensionPeriods",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CircleId = table.Column<Guid>(type: "uuid", nullable: false),
                StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                EndedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CircleSuspensionPeriods", x => x.Id);
                table.CheckConstraint("CK_CircleSuspensionPeriods_Range", "\"EndedAt\" IS NULL OR \"EndedAt\" >= \"StartedAt\"");
                table.ForeignKey(
                    name: "FK_CircleSuspensionPeriods_Circles_CircleId",
                    column: x => x.CircleId,
                    principalTable: "Circles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        // The old schema only knew the current state. Both histories begin at the same UTC instant.
        migrationBuilder.Sql("""
            UPDATE "CircleSchedules"
            SET "ValidFrom" = CURRENT_TIMESTAMP,
                "ValidTo" = CASE WHEN NOT "IsActive" THEN CURRENT_TIMESTAMP END;
            ALTER TABLE "CircleSchedules" ALTER COLUMN "ValidFrom" SET NOT NULL;
            INSERT INTO "CircleSuspensionPeriods" ("Id", "CircleId", "StartedAt")
            SELECT gen_random_uuid(), "Id", CURRENT_TIMESTAMP FROM "Circles" WHERE NOT "IsActive";
            """);

        migrationBuilder.CreateIndex(
            name: "IX_CircleSchedules_CircleId_DayOfWeek",
            table: "CircleSchedules",
            columns: new[] { "CircleId", "DayOfWeek" },
            unique: true,
            filter: "\"ValidTo\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_CircleSchedules_CircleId_ValidFrom",
            table: "CircleSchedules",
            columns: new[] { "CircleId", "ValidFrom" });

        migrationBuilder.AddCheckConstraint(
            name: "CK_CircleSchedules_Range",
            table: "CircleSchedules",
            sql: "\"IsActive\" = (\"ValidTo\" IS NULL) AND (\"ValidTo\" IS NULL OR \"ValidTo\" >= \"ValidFrom\")");

        migrationBuilder.CreateIndex(
            name: "IX_CircleSuspensionPeriods_CircleId",
            table: "CircleSuspensionPeriods",
            column: "CircleId",
            unique: true,
            filter: "\"EndedAt\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_CircleSuspensionPeriods_CircleId_StartedAt",
            table: "CircleSuspensionPeriods",
            columns: new[] { "CircleId", "StartedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CircleSuspensionPeriods");

        migrationBuilder.DropIndex(
            name: "IX_CircleSchedules_CircleId_DayOfWeek",
            table: "CircleSchedules");

        migrationBuilder.DropIndex(
            name: "IX_CircleSchedules_CircleId_ValidFrom",
            table: "CircleSchedules");

        migrationBuilder.DropCheckConstraint(
            name: "CK_CircleSchedules_Range",
            table: "CircleSchedules");

        // A downgrade can retain only the current weekly timetable, not superseded versions.
        migrationBuilder.Sql("""DELETE FROM "CircleSchedules" WHERE "ValidTo" IS NOT NULL;""");

        migrationBuilder.DropColumn(
            name: "ValidFrom",
            table: "CircleSchedules");

        migrationBuilder.DropColumn(
            name: "ValidTo",
            table: "CircleSchedules");

        migrationBuilder.CreateIndex(
            name: "IX_CircleSchedules_CircleId_DayOfWeek",
            table: "CircleSchedules",
            columns: new[] { "CircleId", "DayOfWeek" },
            unique: true);
    }
}
