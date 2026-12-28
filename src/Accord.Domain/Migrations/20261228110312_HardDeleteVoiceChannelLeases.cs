using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Accord.Domain.Migrations;

/// <inheritdoc />
public partial class _20261228110312_HardDeleteVoiceChannelLeases : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_VoiceChannelLeases_Users_ClosedByUserId",
            table: "VoiceChannelLeases");

        // Only active leases may survive the removal of the closure fields.
        migrationBuilder.Sql("""
            DELETE FROM "VoiceChannelLeases" WHERE "ClosedDateTime" IS NOT NULL;
            """);

        migrationBuilder.DropIndex(
            name: "IX_VoiceChannelLeases_ClosedByUserId",
            table: "VoiceChannelLeases");

        migrationBuilder.DropIndex(
            name: "IX_VoiceChannelLeases_OwnerUserId",
            table: "VoiceChannelLeases");

        migrationBuilder.DropColumn(
            name: "ClosedByUserId",
            table: "VoiceChannelLeases");

        migrationBuilder.DropColumn(
            name: "ClosedDateTime",
            table: "VoiceChannelLeases");

        migrationBuilder.CreateIndex(
            name: "IX_VoiceChannelLeases_OwnerUserId",
            table: "VoiceChannelLeases",
            column: "OwnerUserId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Restoring the schema cannot recover completed leases.
        migrationBuilder.DropIndex(
            name: "IX_VoiceChannelLeases_OwnerUserId",
            table: "VoiceChannelLeases");

        migrationBuilder.AddColumn<decimal>(
            name: "ClosedByUserId",
            table: "VoiceChannelLeases",
            type: "numeric(20,0)",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ClosedDateTime",
            table: "VoiceChannelLeases",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_VoiceChannelLeases_ClosedByUserId",
            table: "VoiceChannelLeases",
            column: "ClosedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_VoiceChannelLeases_OwnerUserId",
            table: "VoiceChannelLeases",
            column: "OwnerUserId");

        migrationBuilder.AddForeignKey(
            name: "FK_VoiceChannelLeases_Users_ClosedByUserId",
            table: "VoiceChannelLeases",
            column: "ClosedByUserId",
            principalTable: "Users",
            principalColumn: "Id");
    }
}
