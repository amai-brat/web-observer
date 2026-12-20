using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebObserver.CoreApi.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261220183308_AddTemplateTriggers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "trigger",
            table: "templates",
            type: "character varying(64)",
            maxLength: 64,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "trigger_description",
            table: "templates",
            type: "character varying(512)",
            maxLength: 512,
            nullable: false,
            defaultValue: "");

        migrationBuilder.UpdateData(
            table: "templates",
            keyColumn: "id",
            keyValue: 1,
            columns: new[] { "trigger", "trigger_description" },
            values: new object[] { "file_sha256_changed", "Изменился SHA-256 файла" });

        migrationBuilder.UpdateData(
            table: "templates",
            keyColumn: "id",
            keyValue: 2,
            columns: new[] { "trigger", "trigger_description" },
            values: new object[] { "youtube_video_unavailable", "Ролик плейлиста стал недоступен" });

        migrationBuilder.UpdateData(
            table: "templates",
            keyColumn: "id",
            keyValue: 3,
            columns: new[] { "trigger", "trigger_description" },
            values: new object[] { "html_element_value_changed", "Изменилось значение элемента HTML" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "trigger",
            table: "templates");

        migrationBuilder.DropColumn(
            name: "trigger_description",
            table: "templates");
    }
}
