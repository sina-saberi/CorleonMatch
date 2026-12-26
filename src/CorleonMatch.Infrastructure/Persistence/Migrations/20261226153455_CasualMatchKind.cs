using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CorleonMatch.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CasualMatchKind : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "Tournaments",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Tournaments");
        }
    }
}
