using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CorleonMatch.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IndependentPlayers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TournamentParticipants_AspNetUsers_UserId",
                table: "TournamentParticipants");

            migrationBuilder.CreateTable(
                name: "Players",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    IsBot = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Players", x => x.Id);
                });

            // Preserve permanent human identifiers before rebinding existing participant references.
            migrationBuilder.Sql("INSERT INTO \"Players\" (\"Id\", \"DisplayName\", \"IsBot\") SELECT \"Id\", COALESCE(NULLIF(\"DisplayName\", ''), \"UserName\", \"Id\"), FALSE FROM \"AspNetUsers\"");

            migrationBuilder.InsertData(
                table: "Players",
                columns: new[] { "Id", "DisplayName", "IsBot" },
                values: new object[,]
                {
                    { "corleon-bot-01", "Vito", true },
                    { "corleon-bot-02", "Michael", true },
                    { "corleon-bot-03", "Sonny", true },
                    { "corleon-bot-04", "Fredo", true },
                    { "corleon-bot-05", "Tom", true },
                    { "corleon-bot-06", "Barzini", true },
                    { "corleon-bot-07", "Tattaglia", true },
                    { "corleon-bot-08", "Sollozzo", true },
                    { "corleon-bot-09", "Clemenza", true },
                    { "corleon-bot-10", "Tessio", true }
                });

            migrationBuilder.AddForeignKey(
                name: "FK_TournamentParticipants_Players_UserId",
                table: "TournamentParticipants",
                column: "UserId",
                principalTable: "Players",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TournamentParticipants_Players_UserId",
                table: "TournamentParticipants");

            migrationBuilder.DropTable(
                name: "Players");

            migrationBuilder.AddForeignKey(
                name: "FK_TournamentParticipants_AspNetUsers_UserId",
                table: "TournamentParticipants",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}

