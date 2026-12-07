using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CorleonMatch.Infrastructure.Persistence.Migrations;

public partial class TournamentConcurrency : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex("IX_TournamentMaps_TournamentId_MapName", "TournamentMaps");
        // xmin is a PostgreSQL system column, not an application-owned column.
        migrationBuilder.AddColumn<Guid>("Version", "Tournaments", type: "uuid", nullable: false, defaultValue: Guid.Empty);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("Version", "Tournaments");
        migrationBuilder.CreateIndex("IX_TournamentMaps_TournamentId_MapName", "TournamentMaps",
            new[] { "TournamentId", "MapName" }, unique: true);
    }
}
