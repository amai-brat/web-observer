using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebObserver.CoreApi.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261212202132_AddPlaylistName : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "playlist_name",
            table: "tracked_resources",
            type: "character varying(512)",
            maxLength: 512,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "playlist_name",
            table: "tracked_resources");
    }
}
