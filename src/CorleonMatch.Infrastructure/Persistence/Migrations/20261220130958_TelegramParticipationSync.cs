using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CorleonMatch.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TelegramParticipationSync : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "MessageId",
                table: "TelegramTournamentMessages",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<string>(
                name: "AnnouncementHash",
                table: "TelegramTournamentMessages",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AnnouncementVersion",
                table: "TelegramTournamentMessages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BotIdentity",
                table: "TelegramTournamentMessages",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HighlightsMessageId",
                table: "TelegramTournamentMessages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PollClosed",
                table: "TelegramTournamentMessages",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PollId",
                table: "TelegramTournamentMessages",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PollMessageId",
                table: "TelegramTournamentMessages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PollQuestion",
                table: "TelegramTournamentMessages",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PollVersion",
                table: "TelegramTournamentMessages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ResultsMessageId",
                table: "TelegramTournamentMessages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TopicId",
                table: "TelegramTournamentMessages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BotIdentity",
                table: "TelegramConfigurations",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "NextUpdateId",
                table: "TelegramConfigurations",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateTable(
                name: "TelegramLinkTickets",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "text", nullable: false),
                    CodeHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ExpiresDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ExpiresTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TelegramLinkTickets", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_TelegramLinkTickets_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TelegramTournamentMessages_PollId",
                table: "TelegramTournamentMessages",
                column: "PollId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TelegramLinkTickets_CodeHash",
                table: "TelegramLinkTickets",
                column: "CodeHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TelegramLinkTickets");

            migrationBuilder.DropIndex(
                name: "IX_TelegramTournamentMessages_PollId",
                table: "TelegramTournamentMessages");

            migrationBuilder.DropColumn(
                name: "AnnouncementHash",
                table: "TelegramTournamentMessages");

            migrationBuilder.DropColumn(
                name: "AnnouncementVersion",
                table: "TelegramTournamentMessages");

            migrationBuilder.DropColumn(
                name: "BotIdentity",
                table: "TelegramTournamentMessages");

            migrationBuilder.DropColumn(
                name: "HighlightsMessageId",
                table: "TelegramTournamentMessages");

            migrationBuilder.DropColumn(
                name: "PollClosed",
                table: "TelegramTournamentMessages");

            migrationBuilder.DropColumn(
                name: "PollId",
                table: "TelegramTournamentMessages");

            migrationBuilder.DropColumn(
                name: "PollMessageId",
                table: "TelegramTournamentMessages");

            migrationBuilder.DropColumn(
                name: "PollQuestion",
                table: "TelegramTournamentMessages");

            migrationBuilder.DropColumn(
                name: "PollVersion",
                table: "TelegramTournamentMessages");

            migrationBuilder.DropColumn(
                name: "ResultsMessageId",
                table: "TelegramTournamentMessages");

            migrationBuilder.DropColumn(
                name: "TopicId",
                table: "TelegramTournamentMessages");

            migrationBuilder.DropColumn(
                name: "BotIdentity",
                table: "TelegramConfigurations");

            migrationBuilder.DropColumn(
                name: "NextUpdateId",
                table: "TelegramConfigurations");

            migrationBuilder.AlterColumn<int>(
                name: "MessageId",
                table: "TelegramTournamentMessages",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);
        }
    }
}
