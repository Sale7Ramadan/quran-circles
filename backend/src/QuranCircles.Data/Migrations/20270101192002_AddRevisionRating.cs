using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20270101192002_AddRevisionRating : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<short>(
            name: "Rating",
            table: "RevisionRecords",
            type: "smallint",
            nullable: true);

        migrationBuilder.AddCheckConstraint(
            name: "CK_RevisionRecords_Rating",
            table: "RevisionRecords",
            sql: "\"Rating\" BETWEEN 1 AND 4");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_RevisionRecords_Rating",
            table: "RevisionRecords");

        migrationBuilder.DropColumn(
            name: "Rating",
            table: "RevisionRecords");
    }
}
