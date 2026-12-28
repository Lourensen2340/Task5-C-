using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Task5.Migrations;

/// <inheritdoc />
public partial class _20261228103020_AddLastActivityAtToUser : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "LastActivityAt",
            table: "users",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Action",
            table: "user_activity_logs",
            type: "text",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "CreatedAt",
            table: "user_activity_logs",
            type: "timestamp with time zone",
            nullable: false,
            defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

        migrationBuilder.AddColumn<string>(
            name: "IpAddress",
            table: "user_activity_logs",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ConfirmedAt",
            table: "email_confirmations",
            type: "timestamp with time zone",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "LastActivityAt",
            table: "users");

        migrationBuilder.DropColumn(
            name: "Action",
            table: "user_activity_logs");

        migrationBuilder.DropColumn(
            name: "CreatedAt",
            table: "user_activity_logs");

        migrationBuilder.DropColumn(
            name: "IpAddress",
            table: "user_activity_logs");

        migrationBuilder.DropColumn(
            name: "ConfirmedAt",
            table: "email_confirmations");
    }
}
