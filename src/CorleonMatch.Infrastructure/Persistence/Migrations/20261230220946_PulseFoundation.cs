using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CorleonMatch.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PulseFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PulsePosts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    ContentVersion = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    SummaryJson = table.Column<string>(type: "character varying(32768)", maxLength: 32768, nullable: false),
                    SummaryText = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Website = table.Column<bool>(type: "boolean", nullable: false),
                    Telegram = table.Column<bool>(type: "boolean", nullable: false),
                    AutoOpen = table.Column<bool>(type: "boolean", nullable: false),
                    AllowVoteChanges = table.Column<bool>(type: "boolean", nullable: false),
                    AuthorUserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    SourceKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    TournamentId = table.Column<Guid>(type: "uuid", nullable: true),
                    TelegramText = table.Column<string>(type: "character varying(4096)", maxLength: 4096, nullable: true),
                    TelegramKeyboardJson = table.Column<string>(type: "character varying(32768)", maxLength: 32768, nullable: true),
                    CreatedDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    UpdatedDate = table.Column<DateOnly>(type: "date", nullable: false),
                    UpdatedTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    PublicationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PublicationTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    ClosingDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ClosingTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PulsePosts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PulseDeliveries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PulseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Destination = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ChatId = table.Column<long>(type: "bigint", nullable: false),
                    TopicId = table.Column<int>(type: "integer", nullable: true),
                    BotIdentity = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    MessageId = table.Column<int>(type: "integer", nullable: true),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    SentHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    SentContentVersion = table.Column<Guid>(type: "uuid", nullable: true),
                    ErrorCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedDate = table.Column<DateOnly>(type: "date", nullable: false),
                    UpdatedTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    RetryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    RetryTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PulseDeliveries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PulseDeliveries_PulsePosts_PulseId",
                        column: x => x.PulseId,
                        principalTable: "PulsePosts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PulseOptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PulseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Text = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PulseOptions", x => x.Id);
                    table.UniqueConstraint("AK_PulseOptions_PulseId_Id", x => new { x.PulseId, x.Id });
                    table.ForeignKey(
                        name: "FK_PulseOptions_PulsePosts_PulseId",
                        column: x => x.PulseId,
                        principalTable: "PulsePosts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PulseUserStates",
                columns: table => new
                {
                    PulseId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    SeenDate = table.Column<DateOnly>(type: "date", nullable: true),
                    SeenTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    DismissedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DismissedTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PulseUserStates", x => new { x.PulseId, x.UserId });
                    table.ForeignKey(
                        name: "FK_PulseUserStates_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PulseUserStates_PulsePosts_PulseId",
                        column: x => x.PulseId,
                        principalTable: "PulsePosts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PulseVotes",
                columns: table => new
                {
                    PulseId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    OptionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Channel = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CreatedDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PulseVotes", x => new { x.PulseId, x.UserId });
                    table.ForeignKey(
                        name: "FK_PulseVotes_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PulseVotes_PulseOptions_PulseId_OptionId",
                        columns: x => new { x.PulseId, x.OptionId },
                        principalTable: "PulseOptions",
                        principalColumns: new[] { "PulseId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PulseDeliveries_PulseId_Destination",
                table: "PulseDeliveries",
                columns: new[] { "PulseId", "Destination" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PulseDeliveries_Status_RetryDate_RetryTime",
                table: "PulseDeliveries",
                columns: new[] { "Status", "RetryDate", "RetryTime" });

            migrationBuilder.CreateIndex(
                name: "IX_PulseOptions_PulseId_Order",
                table: "PulseOptions",
                columns: new[] { "PulseId", "Order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PulsePosts_SourceKey",
                table: "PulsePosts",
                column: "SourceKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PulsePosts_Status_PublicationDate_PublicationTime",
                table: "PulsePosts",
                columns: new[] { "Status", "PublicationDate", "PublicationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_PulsePosts_Website_Status_PublicationDate_PublicationTime",
                table: "PulsePosts",
                columns: new[] { "Website", "Status", "PublicationDate", "PublicationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_PulseUserStates_UserId_SeenDate",
                table: "PulseUserStates",
                columns: new[] { "UserId", "SeenDate" });

            migrationBuilder.CreateIndex(
                name: "IX_PulseVotes_PulseId_OptionId",
                table: "PulseVotes",
                columns: new[] { "PulseId", "OptionId" });

            migrationBuilder.CreateIndex(
                name: "IX_PulseVotes_UserId",
                table: "PulseVotes",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PulseDeliveries");

            migrationBuilder.DropTable(
                name: "PulseUserStates");

            migrationBuilder.DropTable(
                name: "PulseVotes");

            migrationBuilder.DropTable(
                name: "PulseOptions");

            migrationBuilder.DropTable(
                name: "PulsePosts");
        }
    }
}
