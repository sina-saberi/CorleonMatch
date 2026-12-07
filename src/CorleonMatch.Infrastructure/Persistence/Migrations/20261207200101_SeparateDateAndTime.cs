using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CorleonMatch.Infrastructure.Persistence.Migrations;

public partial class SeparateDateAndTime : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateOnly>("ConnectedDate", "ConnectedAccounts", type: "date", nullable: true);
        migrationBuilder.AddColumn<TimeOnly>("ConnectedTime", "ConnectedAccounts", type: "time without time zone", nullable: true);
        migrationBuilder.AddColumn<DateOnly>("CreatedDate", "AspNetUsers", type: "date", nullable: true);
        migrationBuilder.AddColumn<TimeOnly>("CreatedTime", "AspNetUsers", type: "time without time zone", nullable: true);
        migrationBuilder.AddColumn<DateOnly>("UpdatedDate", "AspNetUsers", type: "date", nullable: true);
        migrationBuilder.AddColumn<TimeOnly>("UpdatedTime", "AspNetUsers", type: "time without time zone", nullable: true);

        // Convert existing instants to UTC before removing the original columns.
        migrationBuilder.Sql("""
            UPDATE "ConnectedAccounts"
            SET "ConnectedDate" = ("ConnectedAt" AT TIME ZONE 'UTC')::date,
                "ConnectedTime" = ("ConnectedAt" AT TIME ZONE 'UTC')::time;
            UPDATE "AspNetUsers"
            SET "CreatedDate" = ("CreatedAt" AT TIME ZONE 'UTC')::date,
                "CreatedTime" = ("CreatedAt" AT TIME ZONE 'UTC')::time,
                "UpdatedDate" = ("UpdatedAt" AT TIME ZONE 'UTC')::date,
                "UpdatedTime" = ("UpdatedAt" AT TIME ZONE 'UTC')::time;
            """);

        migrationBuilder.AlterColumn<DateOnly>("ConnectedDate", "ConnectedAccounts", type: "date", nullable: false, oldClrType: typeof(DateOnly), oldType: "date", oldNullable: true);
        migrationBuilder.AlterColumn<TimeOnly>("ConnectedTime", "ConnectedAccounts", type: "time without time zone", nullable: false, oldClrType: typeof(TimeOnly), oldType: "time without time zone", oldNullable: true);

        migrationBuilder.DropColumn("ConnectedAt", "ConnectedAccounts");
        migrationBuilder.DropColumn("CreatedAt", "AspNetUsers");
        migrationBuilder.DropColumn("UpdatedAt", "AspNetUsers");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>("ConnectedAt", "ConnectedAccounts", type: "timestamp with time zone", nullable: true);
        migrationBuilder.AddColumn<DateTimeOffset>("CreatedAt", "AspNetUsers", type: "timestamp with time zone", nullable: true);
        migrationBuilder.AddColumn<DateTimeOffset>("UpdatedAt", "AspNetUsers", type: "timestamp with time zone", nullable: true);

        migrationBuilder.Sql("""
            UPDATE "ConnectedAccounts"
            SET "ConnectedAt" = ("ConnectedDate" + "ConnectedTime") AT TIME ZONE 'UTC';
            UPDATE "AspNetUsers"
            SET "CreatedAt" = ("CreatedDate" + "CreatedTime") AT TIME ZONE 'UTC',
                "UpdatedAt" = ("UpdatedDate" + "UpdatedTime") AT TIME ZONE 'UTC';
            """);

        migrationBuilder.AlterColumn<DateTimeOffset>("ConnectedAt", "ConnectedAccounts", type: "timestamp with time zone", nullable: false, oldClrType: typeof(DateTimeOffset), oldType: "timestamp with time zone", oldNullable: true);

        migrationBuilder.DropColumn("ConnectedDate", "ConnectedAccounts");
        migrationBuilder.DropColumn("ConnectedTime", "ConnectedAccounts");
        migrationBuilder.DropColumn("CreatedDate", "AspNetUsers");
        migrationBuilder.DropColumn("CreatedTime", "AspNetUsers");
        migrationBuilder.DropColumn("UpdatedDate", "AspNetUsers");
        migrationBuilder.DropColumn("UpdatedTime", "AspNetUsers");
    }
}
