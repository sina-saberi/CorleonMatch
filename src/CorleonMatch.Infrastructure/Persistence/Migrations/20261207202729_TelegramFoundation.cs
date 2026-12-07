using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CorleonMatch.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TelegramFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TelegramConfigurations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    ProtectedBotToken = table.Column<string>(type: "text", nullable: true),
                    ChatId = table.Column<long>(type: "bigint", nullable: true),
                    TopicId = table.Column<int>(type: "integer", nullable: true),
                    ProxyEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    ProxyAddress = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    AnnounceTournaments = table.Column<bool>(type: "boolean", nullable: false),
                    NotifyParticipation = table.Column<bool>(type: "boolean", nullable: false),
                    PublishResults = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TelegramConfigurations", x => x.Id);
                    table.CheckConstraint("CK_TelegramConfigurations_Singleton", "\"Id\" = '2fa309d2-2e9d-4f38-a701-ff70be4e1435'");
                });

            migrationBuilder.CreateTable(
                name: "TelegramTournamentMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TournamentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChatId = table.Column<long>(type: "bigint", nullable: false),
                    MessageId = table.Column<int>(type: "integer", nullable: false),
                    CreatedDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TelegramTournamentMessages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TelegramTournamentMessages_Tournaments_TournamentId",
                        column: x => x.TournamentId,
                        principalTable: "Tournaments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TelegramTournamentMessages_ChatId_MessageId",
                table: "TelegramTournamentMessages",
                columns: new[] { "ChatId", "MessageId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TelegramTournamentMessages_TournamentId",
                table: "TelegramTournamentMessages",
                column: "TournamentId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TelegramConfigurations");

            migrationBuilder.DropTable(
                name: "TelegramTournamentMessages");
        }
    }
}
