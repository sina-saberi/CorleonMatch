using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CorleonMatch.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TournamentFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Tournaments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    HostUserId = table.Column<string>(type: "text", nullable: false),
                    ScheduledDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ScheduledTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Capacity = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    UpdatedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    UpdatedTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    Configuration_Rounds = table.Column<int>(type: "integer", nullable: false),
                    Configuration_SwitchAfter = table.Column<int>(type: "integer", nullable: false),
                    Configuration_RoundTime = table.Column<int>(type: "integer", nullable: false),
                    Configuration_BuyTime = table.Column<int>(type: "integer", nullable: false),
                    Configuration_FreezeTime = table.Column<int>(type: "integer", nullable: false),
                    Configuration_BombTime = table.Column<int>(type: "integer", nullable: false),
                    Configuration_StartMoney = table.Column<int>(type: "integer", nullable: false),
                    Configuration_FriendlyFire = table.Column<bool>(type: "boolean", nullable: false),
                    Warmup_Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    Warmup_BeforeEveryMap = table.Column<bool>(type: "boolean", nullable: false),
                    Warmup_FriendlyFire = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    RestrictedWeapons = table.Column<List<string>>(type: "text[]", nullable: false),
                    WarmupWeapons = table.Column<List<string>>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tournaments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Tournaments_AspNetUsers_HostUserId",
                        column: x => x.HostUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TournamentMaps",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TournamentId = table.Column<Guid>(type: "uuid", nullable: false),
                    MapName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    WarmupEnabled = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TournamentMaps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TournamentMaps_Tournaments_TournamentId",
                        column: x => x.TournamentId,
                        principalTable: "Tournaments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TournamentParticipants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TournamentId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TournamentParticipants", x => x.Id);
                    table.UniqueConstraint("AK_TournamentParticipants_TournamentId_Id", x => new { x.TournamentId, x.Id });
                    table.ForeignKey(
                        name: "FK_TournamentParticipants_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TournamentParticipants_Tournaments_TournamentId",
                        column: x => x.TournamentId,
                        principalTable: "Tournaments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TournamentTeams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TournamentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Side = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TournamentTeams", x => x.Id);
                    table.UniqueConstraint("AK_TournamentTeams_TournamentId_Id", x => new { x.TournamentId, x.Id });
                    table.ForeignKey(
                        name: "FK_TournamentTeams_Tournaments_TournamentId",
                        column: x => x.TournamentId,
                        principalTable: "Tournaments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TournamentTeamMembers",
                columns: table => new
                {
                    TournamentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uuid", nullable: false),
                    TeamId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TournamentTeamMembers", x => new { x.TournamentId, x.ParticipantId });
                    table.ForeignKey(
                        name: "FK_TournamentTeamMembers_TournamentParticipants_TournamentId_P~",
                        columns: x => new { x.TournamentId, x.ParticipantId },
                        principalTable: "TournamentParticipants",
                        principalColumns: new[] { "TournamentId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TournamentTeamMembers_TournamentTeams_TournamentId_TeamId",
                        columns: x => new { x.TournamentId, x.TeamId },
                        principalTable: "TournamentTeams",
                        principalColumns: new[] { "TournamentId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TournamentTeamMembers_Tournaments_TournamentId",
                        column: x => x.TournamentId,
                        principalTable: "Tournaments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TournamentMaps_TournamentId_MapName",
                table: "TournamentMaps",
                columns: new[] { "TournamentId", "MapName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TournamentMaps_TournamentId_Order",
                table: "TournamentMaps",
                columns: new[] { "TournamentId", "Order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TournamentParticipants_TournamentId_UserId",
                table: "TournamentParticipants",
                columns: new[] { "TournamentId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TournamentParticipants_UserId",
                table: "TournamentParticipants",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Tournaments_HostUserId",
                table: "Tournaments",
                column: "HostUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Tournaments_Status_ScheduledDate_ScheduledTime",
                table: "Tournaments",
                columns: new[] { "Status", "ScheduledDate", "ScheduledTime" });

            migrationBuilder.CreateIndex(
                name: "IX_TournamentTeamMembers_TournamentId_TeamId",
                table: "TournamentTeamMembers",
                columns: new[] { "TournamentId", "TeamId" });

            migrationBuilder.CreateIndex(
                name: "IX_TournamentTeams_TournamentId_Side",
                table: "TournamentTeams",
                columns: new[] { "TournamentId", "Side" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TournamentMaps");

            migrationBuilder.DropTable(
                name: "TournamentTeamMembers");

            migrationBuilder.DropTable(
                name: "TournamentParticipants");

            migrationBuilder.DropTable(
                name: "TournamentTeams");

            migrationBuilder.DropTable(
                name: "Tournaments");
        }
    }
}
