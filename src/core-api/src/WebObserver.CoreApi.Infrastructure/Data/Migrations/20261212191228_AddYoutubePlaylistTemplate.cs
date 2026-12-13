using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebObserver.CoreApi.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261212191228_AddYoutubePlaylistTemplate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "playlist_url",
            table: "tracked_resources",
            type: "character varying(2048)",
            maxLength: 2048,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "playlist_snapshots",
            columns: table => new
            {
                observation_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_playlist_snapshots", x => x.observation_id);
                table.ForeignKey(
                    name: "fk_playlist_snapshots_observations_observation_id",
                    column: x => x.observation_id,
                    principalTable: "observations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "video_states",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                saved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                video_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                title = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                description = table.Column<string>(type: "text", nullable: false),
                thumbnail_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                published_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                video_owner_channel_title = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_video_states", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "playlist_snapshot_videos",
            columns: table => new
            {
                observation_id = table.Column<Guid>(type: "uuid", nullable: false),
                position = table.Column<int>(type: "integer", nullable: false),
                video_state_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_playlist_snapshot_videos", x => new { x.observation_id, x.position });
                table.ForeignKey(
                    name: "fk_playlist_snapshot_videos_playlist_snapshots_observation_id",
                    column: x => x.observation_id,
                    principalTable: "playlist_snapshots",
                    principalColumn: "observation_id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_playlist_snapshot_videos_video_states_video_state_id",
                    column: x => x.video_state_id,
                    principalTable: "video_states",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "playlist_unavailable_videos",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tracked_resource_id = table.Column<Guid>(type: "uuid", nullable: false),
                video_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                saved_video_state_id = table.Column<Guid>(type: "uuid", nullable: true),
                current_video_state_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_playlist_unavailable_videos", x => x.id);
                table.ForeignKey(
                    name: "fk_playlist_unavailable_videos_tracked_resources_tracked_resou",
                    column: x => x.tracked_resource_id,
                    principalTable: "tracked_resources",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_playlist_unavailable_videos_video_states_current_video_stat",
                    column: x => x.current_video_state_id,
                    principalTable: "video_states",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_playlist_unavailable_videos_video_states_saved_video_state_",
                    column: x => x.saved_video_state_id,
                    principalTable: "video_states",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.InsertData(
            table: "templates",
            columns: new[] { "id", "description", "discriminator", "name", "supports_storage" },
            values: new object[] { 2, "Отслеживание плейлиста YouTube: добавленные, удалённые, изменённые и ставшие недоступными ролики.", "youtube_playlist", "Плейлист YouTube", false });

        migrationBuilder.CreateIndex(
            name: "ix_playlist_snapshot_videos_video_state_id",
            table: "playlist_snapshot_videos",
            column: "video_state_id");

        migrationBuilder.CreateIndex(
            name: "ix_playlist_unavailable_videos_current_video_state_id",
            table: "playlist_unavailable_videos",
            column: "current_video_state_id");

        migrationBuilder.CreateIndex(
            name: "ix_playlist_unavailable_videos_saved_video_state_id",
            table: "playlist_unavailable_videos",
            column: "saved_video_state_id");

        migrationBuilder.CreateIndex(
            name: "ix_playlist_unavailable_videos_tracked_resource_id_video_id",
            table: "playlist_unavailable_videos",
            columns: new[] { "tracked_resource_id", "video_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_video_states_video_id_saved_at",
            table: "video_states",
            columns: new[] { "video_id", "saved_at" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "playlist_snapshot_videos");

        migrationBuilder.DropTable(
            name: "playlist_unavailable_videos");

        migrationBuilder.DropTable(
            name: "playlist_snapshots");

        migrationBuilder.DropTable(
            name: "video_states");

        migrationBuilder.DeleteData(
            table: "templates",
            keyColumn: "id",
            keyValue: 2);

        migrationBuilder.DropColumn(
            name: "playlist_url",
            table: "tracked_resources");
    }
}
