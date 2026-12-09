using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebObserver.CoreApi.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261208161819_AddSchedulingFields : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "consecutive_failures",
            table: "tracked_resources",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "next_run_at",
            table: "tracked_resources",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "object_key",
            table: "file_snapshots",
            type: "character varying(1024)",
            maxLength: 1024,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(1024)",
            oldMaxLength: 1024);

        migrationBuilder.CreateIndex(
            name: "ix_tracked_resources_due",
            table: "tracked_resources",
            column: "next_run_at",
            filter: "is_deleted = false AND ended_at IS NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_tracked_resources_due",
            table: "tracked_resources");

        migrationBuilder.DropColumn(
            name: "consecutive_failures",
            table: "tracked_resources");

        migrationBuilder.DropColumn(
            name: "next_run_at",
            table: "tracked_resources");

        migrationBuilder.AlterColumn<string>(
            name: "object_key",
            table: "file_snapshots",
            type: "character varying(1024)",
            maxLength: 1024,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "character varying(1024)",
            oldMaxLength: 1024,
            oldNullable: true);
    }
}
