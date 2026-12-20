using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CorleonMatch.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GameAdmissionTickets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GameAdmissionTicket",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RunId = table.Column<Guid>(type: "uuid", nullable: false),
                    MapIndex = table.Column<int>(type: "integer", nullable: false),
                    GameId = table.Column<string>(type: "character varying(17)", maxLength: 17, nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ExpiresDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ExpiresTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameAdmissionTicket", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GameAdmissionTicket_TournamentRun_RunId",
                        column: x => x.RunId,
                        principalTable: "TournamentRun",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GameAdmissionTicket_RunId_MapIndex_GameId",
                table: "GameAdmissionTicket",
                columns: new[] { "RunId", "MapIndex", "GameId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GameAdmissionTicket_TokenHash",
                table: "GameAdmissionTicket",
                column: "TokenHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GameAdmissionTicket");
        }
    }
}
