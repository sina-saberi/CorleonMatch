using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CorleonMatch.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TournamentStatisticsEvidence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "StatisticsJson",
                table: "MatchAnalysisRevisions",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TournamentStatisticsSnapshots",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TournamentId = table.Column<Guid>(type: "uuid", nullable: false),
                    FormulaVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ReportJson = table.Column<string>(type: "text", nullable: false),
                    CreatedDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TournamentStatisticsSnapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TournamentStatisticsSnapshots_Tournaments_TournamentId",
                        column: x => x.TournamentId,
                        principalTable: "Tournaments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TournamentStatisticsSnapshots_TournamentId_CreatedDate_Crea~",
                table: "TournamentStatisticsSnapshots",
                columns: new[] { "TournamentId", "CreatedDate", "CreatedTime" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TournamentStatisticsSnapshots");

            migrationBuilder.DropColumn(
                name: "StatisticsJson",
                table: "MatchAnalysisRevisions");
        }
    }
}
