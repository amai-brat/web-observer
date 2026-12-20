using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebObserver.CoreApi.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261219125232_AddHtmlElementTemplate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "page_url",
            table: "tracked_resources",
            type: "character varying(2048)",
            maxLength: 2048,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "xpath",
            table: "tracked_resources",
            type: "character varying(2048)",
            maxLength: 2048,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "html_element_snapshots",
            columns: table => new
            {
                observation_id = table.Column<Guid>(type: "uuid", nullable: false),
                inner_html = table.Column<string>(type: "text", nullable: true),
                outer_html = table.Column<string>(type: "text", nullable: true),
                text_content = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_html_element_snapshots", x => x.observation_id);
                table.ForeignKey(
                    name: "fk_html_element_snapshots_observations_observation_id",
                    column: x => x.observation_id,
                    principalTable: "observations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.InsertData(
            table: "templates",
            columns: new[] { "id", "description", "discriminator", "name", "supports_storage" },
            values: new object[] { 3, "Отслеживание элемента HTML-страницы по XPath: фиксирует изменения разметки и текста. Страница загружается без выполнения JavaScript.", "html_element", "Элемент HTML", false });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "html_element_snapshots");

        migrationBuilder.DeleteData(
            table: "templates",
            keyColumn: "id",
            keyValue: 3);

        migrationBuilder.DropColumn(
            name: "page_url",
            table: "tracked_resources");

        migrationBuilder.DropColumn(
            name: "xpath",
            table: "tracked_resources");
    }
}
