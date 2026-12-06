using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using WebObserver.CoreApi.Core.Entities;

#nullable disable

namespace WebObserver.CoreApi.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261206170826_Init : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "templates",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                description = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                supports_storage = table.Column<bool>(type: "boolean", nullable: false),
                discriminator = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_templates", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "users",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                password = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_users", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "tracked_resources",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                template_id = table.Column<int>(type: "integer", nullable: false),
                started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                last_change_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                last_observation_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                cron_expression = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                lock_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                locked_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                save_to_storage = table.Column<bool>(type: "boolean", nullable: true),
                is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                discriminator = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                file_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tracked_resources", x => x.id);
                table.ForeignKey(
                    name: "fk_tracked_resources_templates_template_id",
                    column: x => x.template_id,
                    principalTable: "templates",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_tracked_resources_users_user_id",
                    column: x => x.user_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "observations",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tracked_resource_id = table.Column<Guid>(type: "uuid", nullable: false),
                occured_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                snapshot_summary = table.Column<SnapshotSummary>(type: "jsonb", nullable: false),
                diff_summary = table.Column<DiffSummary>(type: "jsonb", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_observations", x => x.id);
                table.ForeignKey(
                    name: "fk_observations_tracked_resources_tracked_resource_id",
                    column: x => x.tracked_resource_id,
                    principalTable: "tracked_resources",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "diffs",
            columns: table => new
            {
                first_observation_id = table.Column<Guid>(type: "uuid", nullable: false),
                second_observation_id = table.Column<Guid>(type: "uuid", nullable: false),
                payload = table.Column<DiffPayload>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_diffs", x => new { x.first_observation_id, x.second_observation_id });
                table.ForeignKey(
                    name: "fk_diffs_observations_first_observation_id",
                    column: x => x.first_observation_id,
                    principalTable: "observations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_diffs_observations_second_observation_id",
                    column: x => x.second_observation_id,
                    principalTable: "observations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "file_snapshots",
            columns: table => new
            {
                observation_id = table.Column<Guid>(type: "uuid", nullable: false),
                etag = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                sha256sum = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                length = table.Column<long>(type: "bigint", nullable: false),
                object_key = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_file_snapshots", x => x.observation_id);
                table.ForeignKey(
                    name: "fk_file_snapshots_observations_observation_id",
                    column: x => x.observation_id,
                    principalTable: "observations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.InsertData(
            table: "templates",
            columns: new[] { "id", "description", "discriminator", "name", "supports_storage" },
            values: new object[] { 1, "Отслеживание файла по URL: фиксирует изменения содержимого, размера и etag.", "file", "Файл в интернете", true });

        migrationBuilder.CreateIndex(
            name: "ix_diffs_second_observation_id",
            table: "diffs",
            column: "second_observation_id");

        migrationBuilder.CreateIndex(
            name: "ix_observations_tracked_resource_id_occured_at",
            table: "observations",
            columns: new[] { "tracked_resource_id", "occured_at" });

        migrationBuilder.CreateIndex(
            name: "ix_tracked_resources_template_id",
            table: "tracked_resources",
            column: "template_id");

        migrationBuilder.CreateIndex(
            name: "ix_tracked_resources_user_id",
            table: "tracked_resources",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_users_email",
            table: "users",
            column: "email",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "diffs");

        migrationBuilder.DropTable(
            name: "file_snapshots");

        migrationBuilder.DropTable(
            name: "observations");

        migrationBuilder.DropTable(
            name: "tracked_resources");

        migrationBuilder.DropTable(
            name: "templates");

        migrationBuilder.DropTable(
            name: "users");
    }
}
