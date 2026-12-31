using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranCircles.Data.Migrations;

/// <inheritdoc />
public partial class _20261231112600_AddAuditSnapshots : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_AuditLogs_UserId",
            table: "AuditLogs");

        migrationBuilder.AddColumn<string>(
            name: "ActorName",
            table: "AuditLogs",
            type: "character varying(256)",
            maxLength: 256,
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "StudentId",
            table: "AuditLogs",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "StudentName",
            table: "AuditLogs",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_CreatedAt_Id",
            table: "AuditLogs",
            columns: new[] { "CreatedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_StudentId_CreatedAt_Id",
            table: "AuditLogs",
            columns: new[] { "StudentId", "CreatedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_UserId_CreatedAt_Id",
            table: "AuditLogs",
            columns: new[] { "UserId", "CreatedAt", "Id" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_AuditLogs_CreatedAt_Id",
            table: "AuditLogs");

        migrationBuilder.DropIndex(
            name: "IX_AuditLogs_StudentId_CreatedAt_Id",
            table: "AuditLogs");

        migrationBuilder.DropIndex(
            name: "IX_AuditLogs_UserId_CreatedAt_Id",
            table: "AuditLogs");

        migrationBuilder.DropColumn(
            name: "ActorName",
            table: "AuditLogs");

        migrationBuilder.DropColumn(
            name: "StudentId",
            table: "AuditLogs");

        migrationBuilder.DropColumn(
            name: "StudentName",
            table: "AuditLogs");

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_UserId",
            table: "AuditLogs",
            column: "UserId");
    }
}
