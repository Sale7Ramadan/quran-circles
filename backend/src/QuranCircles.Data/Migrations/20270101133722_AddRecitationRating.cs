using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20270101133722_AddRecitationRating : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<short>(
            name: "Rating",
            table: "RecitationRecords",
            type: "smallint",
            nullable: true);

        migrationBuilder.AddCheckConstraint(
            name: "CK_RecitationRecords_Rating",
            table: "RecitationRecords",
            sql: "\"Rating\" BETWEEN 1 AND 4");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_RecitationRecords_Rating",
            table: "RecitationRecords");

        migrationBuilder.DropColumn(
            name: "Rating",
            table: "RecitationRecords");
    }
}
