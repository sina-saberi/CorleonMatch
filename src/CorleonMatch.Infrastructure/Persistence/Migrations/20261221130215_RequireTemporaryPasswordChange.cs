using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CorleonMatch.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RequireTemporaryPasswordChange : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "MustChangePassword",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Existing accounts created or reset through player administration received generated passwords.
            migrationBuilder.Sql("""
                UPDATE "AspNetUsers" AS u SET "MustChangePassword" = TRUE
                WHERE EXISTS (SELECT 1 FROM "AuditLogs" a WHERE a."TargetId" = u."Id" AND a."Resource" = 3
                    AND (a."Action" = 1 OR a."AfterJson" LIKE '%"PasswordChanged":true%'));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MustChangePassword",
                table: "AspNetUsers");
        }
    }
}
