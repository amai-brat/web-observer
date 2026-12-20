// Package store implements lease-based claiming and result persistence in PostgreSQL.
package store

import (
	"context"
	"encoding/json"
	"errors"
	"fmt"
	"strings"
	"time"

	"github.com/google/uuid"
	"github.com/jackc/pgx/v5"
	"github.com/jackc/pgx/v5/pgxpool"

	"webobserver/collector/internal/domain"
)

// ErrLockLost means the resource lease expired or was taken by another collector instance.
var ErrLockLost = errors.New("resource lock is lost")

// Store wraps the PostgreSQL connection pool.
type Store struct {
	pool *pgxpool.Pool
}

// New creates a store and verifies database connectivity.
func New(ctx context.Context, databaseURL string, maxConns int32) (*Store, error) {
	cfg, err := pgxpool.ParseConfig(databaseURL)
	if err != nil {
		return nil, fmt.Errorf("parse database URL: %w", err)
	}
	if maxConns < 1 {
		maxConns = 4
	}
	cfg.MaxConns = maxConns
	cfg.MaxConnLifetime = time.Hour
	cfg.MaxConnIdleTime = 30 * time.Minute

	pool, err := pgxpool.NewWithConfig(ctx, cfg)
	if err != nil {
		return nil, fmt.Errorf("create connection pool: %w", err)
	}

	pingCtx, cancel := context.WithTimeout(ctx, 10*time.Second)
	defer cancel()
	if err := pool.Ping(pingCtx); err != nil {
		pool.Close()
		return nil, fmt.Errorf("ping database: %w", err)
	}

	return &Store{pool: pool}, nil
}

// Close closes the connection pool.
func (s *Store) Close() {
	s.pool.Close()
}

const claimSelect = `
SELECT tr.id::text,
       tr.user_id::text,
       u.email,
       tr.template_id,
       t.name,
       t.trigger,
       t.trigger_description,
       tr.cron_expression,
       tr.save_to_storage,
       t.supports_storage,
       tr.discriminator,
       tr.file_url,
       tr.playlist_url,
       tr.page_url,
       tr.xpath,
       tr.next_run_at,
       tr.consecutive_failures
FROM tracked_resources tr
JOIN templates t ON t.id = tr.template_id
JOIN users u ON u.id = tr.user_id
WHERE tr.is_deleted = false
  AND tr.ended_at IS NULL
  AND (tr.next_run_at IS NULL OR tr.next_run_at <= now())
  AND (tr.locked_until IS NULL OR tr.locked_until < now())
ORDER BY tr.next_run_at NULLS FIRST
LIMIT $1
FOR UPDATE OF tr SKIP LOCKED`

// Claim atomically claims up to limit due resources for instanceID. The row locks
// are held only for this short transaction; the lease keeps the resource reserved
// while the collector performs network I/O outside of any database transaction.
func (s *Store) Claim(ctx context.Context, instanceID string, limit int, lease time.Duration) ([]domain.Resource, error) {
	if limit < 1 {
		return nil, nil
	}

	tx, err := s.pool.Begin(ctx)
	if err != nil {
		return nil, err
	}
	defer func() { _ = tx.Rollback(ctx) }()

	rows, err := tx.Query(ctx, claimSelect, limit)
	if err != nil {
		return nil, err
	}

	resources := make([]domain.Resource, 0, limit)
	for rows.Next() {
		var (
			resource    domain.Resource
			fileURL     *string
			playlistURL *string
			pageURL     *string
			xpath       *string
			save        *bool
			nextRunAt   *time.Time
		)
		if err := rows.Scan(
			&resource.ID,
			&resource.UserID,
			&resource.UserEmail,
			&resource.TemplateID,
			&resource.TemplateName,
			&resource.Trigger,
			&resource.TriggerDescription,
			&resource.CronExpression,
			&save,
			&resource.SupportsStorage,
			&resource.Discriminator,
			&fileURL,
			&playlistURL,
			&pageURL,
			&xpath,
			&nextRunAt,
			&resource.ConsecutiveFailures,
		); err != nil {
			rows.Close()
			return nil, err
		}
		if fileURL != nil {
			resource.FileURL = *fileURL
		}
		if playlistURL != nil {
			resource.PlaylistURL = *playlistURL
		}
		if pageURL != nil {
			resource.PageURL = *pageURL
		}
		if xpath != nil {
			resource.XPath = *xpath
		}
		resource.SaveToStorage = save
		resource.NextRunAt = nextRunAt
		resources = append(resources, resource)
	}
	rows.Close()
	if err := rows.Err(); err != nil {
		return nil, err
	}
	if len(resources) == 0 {
		if err := tx.Commit(ctx); err != nil {
			return nil, err
		}
		return nil, nil
	}

	ids := make([]string, len(resources))
	for i := range resources {
		ids[i] = resources[i].ID
	}

	if _, err := tx.Exec(ctx, `
UPDATE tracked_resources
SET lock_id = $1,
    locked_until = now() + make_interval(secs => $2)
WHERE id = ANY($3::uuid[])`, instanceID, lease.Seconds(), ids); err != nil {
		return nil, err
	}

	if err := tx.Commit(ctx); err != nil {
		return nil, err
	}
	return resources, nil
}

// PreviousObservation returns the latest observation state needed by the resource observer.
func (s *Store) PreviousObservation(ctx context.Context, resource domain.Resource) (*domain.PreviousObservation, error) {
	switch resource.Discriminator {
	case "youtube_playlist":
		return s.previousPlaylistObservation(ctx, resource.ID)
	case "html_element":
		return s.previousHTMLElementObservation(ctx, resource.ID)
	default:
		return s.previousFileObservation(ctx, resource.ID)
	}
}

func (s *Store) previousFileObservation(ctx context.Context, resourceID string) (*domain.PreviousObservation, error) {
	var (
		prev      domain.PreviousObservation
		etag      *string
		objectKey *string
		sha256Sum string
		length    int64
	)

	err := s.pool.QueryRow(ctx, `
SELECT o.id::text, o.occured_at, fs.etag, fs.sha256sum, fs.length, fs.object_key
FROM observations o
JOIN file_snapshots fs ON fs.observation_id = o.id
WHERE o.tracked_resource_id = $1::uuid
ORDER BY o.occured_at DESC, o.id DESC
LIMIT 1`, resourceID).Scan(
		&prev.ObservationID,
		&prev.OccurredAt,
		&etag,
		&sha256Sum,
		&length,
		&objectKey,
	)
	if errors.Is(err, pgx.ErrNoRows) {
		return nil, nil
	}
	if err != nil {
		return nil, err
	}

	prev.File = &domain.FileSnapshotRecord{
		Etag:      etag,
		Sha256Sum: sha256Sum,
		Length:    length,
		ObjectKey: objectKey,
	}
	return &prev, nil
}

func (s *Store) previousPlaylistObservation(ctx context.Context, resourceID string) (*domain.PreviousObservation, error) {
	var snapshot domain.PlaylistSnapshotRecord

	err := s.pool.QueryRow(ctx, `
SELECT o.id::text, o.occured_at
FROM observations o
JOIN playlist_snapshots ps ON ps.observation_id = o.id
WHERE o.tracked_resource_id = $1::uuid
ORDER BY o.occured_at DESC, o.id DESC
LIMIT 1`, resourceID).Scan(&snapshot.ObservationID, &snapshot.OccurredAt)
	if errors.Is(err, pgx.ErrNoRows) {
		return nil, nil
	}
	if err != nil {
		return nil, err
	}

	rows, err := s.pool.Query(ctx, `
SELECT vs.id::text,
       vs.saved_at,
       vs.video_id,
       vs.title,
       vs.description,
       vs.thumbnail_url,
       vs.published_at,
       vs.video_owner_channel_title,
       vs.status
FROM playlist_snapshot_videos psv
JOIN video_states vs ON vs.id = psv.video_state_id
WHERE psv.observation_id = $1::uuid
ORDER BY psv.position`, snapshot.ObservationID)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	for rows.Next() {
		state, err := scanVideoState(rows)
		if err != nil {
			return nil, err
		}
		snapshot.Videos = append(snapshot.Videos, state)
	}
	if err := rows.Err(); err != nil {
		return nil, err
	}

	return &domain.PreviousObservation{
		ObservationID: snapshot.ObservationID,
		OccurredAt:    snapshot.OccurredAt,
		Playlist:      &snapshot,
	}, nil
}

func (s *Store) previousHTMLElementObservation(ctx context.Context, resourceID string) (*domain.PreviousObservation, error) {
	var (
		prev        domain.PreviousObservation
		innerHTML   *string
		outerHTML   *string
		textContent *string
	)

	err := s.pool.QueryRow(ctx, `
SELECT o.id::text, o.occured_at, hs.inner_html, hs.outer_html, hs.text_content
FROM observations o
JOIN html_element_snapshots hs ON hs.observation_id = o.id
WHERE o.tracked_resource_id = $1::uuid
ORDER BY o.occured_at DESC, o.id DESC
LIMIT 1`, resourceID).Scan(
		&prev.ObservationID,
		&prev.OccurredAt,
		&innerHTML,
		&outerHTML,
		&textContent,
	)
	if errors.Is(err, pgx.ErrNoRows) {
		return nil, nil
	}
	if err != nil {
		return nil, err
	}

	prev.HTMLElement = &domain.HTMLElementSnapshotRecord{}
	if innerHTML != nil && outerHTML != nil && textContent != nil {
		prev.HTMLElement.Content = &domain.HTMLElementContent{
			InnerHTML:   *innerHTML,
			OuterHTML:   *outerHTML,
			TextContent: *textContent,
		}
	}
	return &prev, nil
}

// LatestSavedVideoStates returns the latest available (not private) state of every
// requested video. States are global, so they are shared between users and playlists.
func (s *Store) LatestSavedVideoStates(ctx context.Context, videoIDs []string) (map[string]domain.VideoStateRecord, error) {
	result := make(map[string]domain.VideoStateRecord, len(videoIDs))
	if len(videoIDs) == 0 {
		return result, nil
	}

	rows, err := s.pool.Query(ctx, `
SELECT DISTINCT ON (video_id)
       id::text,
       saved_at,
       video_id,
       title,
       description,
       thumbnail_url,
       published_at,
       video_owner_channel_title,
       status
FROM video_states
WHERE video_id = ANY($1::text[])
  AND status NOT IN ('private', 'privacyStatusUnspecified')
ORDER BY video_id, saved_at DESC, id DESC`, videoIDs)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	for rows.Next() {
		state, err := scanVideoState(rows)
		if err != nil {
			return nil, err
		}
		result[state.VideoID] = state
	}
	if err := rows.Err(); err != nil {
		return nil, err
	}
	return result, nil
}

// scanVideoState reads one video state row in the column order used by playlist queries.
func scanVideoState(row pgx.Row) (domain.VideoStateRecord, error) {
	var state domain.VideoStateRecord
	var publishedAt *time.Time
	var ownerTitle *string
	err := row.Scan(
		&state.ID,
		&state.SavedAt,
		&state.VideoID,
		&state.Title,
		&state.Description,
		&state.ThumbnailURL,
		&publishedAt,
		&ownerTitle,
		&state.Status,
	)
	state.PublishedAt = publishedAt
	state.VideoOwnerChannelTitle = ownerTitle
	return state, err
}

// Complete persists an observation, its template-specific snapshot, an optional diff,
// and releases the lease. The whole result is committed in one short transaction.
func (s *Store) Complete(ctx context.Context, resource domain.Resource, lockID string, observation domain.ObservationToSave, nextRunAt time.Time) error {
	if observation.SnapshotSummary == nil {
		return fmt.Errorf("snapshot summary is nil")
	}

	snapshotJSON, err := json.Marshal(observation.SnapshotSummary)
	if err != nil {
		return fmt.Errorf("marshal snapshot summary: %w", err)
	}

	var diffSummary *string
	if observation.DiffSummary != nil {
		payload, err := json.Marshal(observation.DiffSummary)
		if err != nil {
			return fmt.Errorf("marshal diff summary: %w", err)
		}
		value := string(payload)
		diffSummary = &value
	}

	tx, err := s.pool.Begin(ctx)
	if err != nil {
		return err
	}
	defer func() { _ = tx.Rollback(ctx) }()

	tag, err := tx.Exec(ctx, `
UPDATE tracked_resources
SET lock_id = NULL,
    locked_until = NULL,
    last_observation_at = $3,
    last_change_at = CASE WHEN $4 THEN $3 ELSE last_change_at END,
    consecutive_failures = 0,
    next_run_at = $5
WHERE id = $1::uuid
  AND lock_id = $2
  AND is_deleted = false`,
		resource.ID,
		lockID,
		observation.OccurredAt,
		observation.Changed,
		nextRunAt,
	)
	if err != nil {
		return err
	}
	if tag.RowsAffected() == 0 {
		return ErrLockLost
	}

	if _, err := tx.Exec(ctx, `
INSERT INTO observations (id, tracked_resource_id, occured_at, snapshot_summary, diff_summary)
VALUES ($1::uuid, $2::uuid, $3, $4::jsonb, $5::jsonb)`,
		observation.ID,
		resource.ID,
		observation.OccurredAt,
		string(snapshotJSON),
		diffSummary,
	); err != nil {
		return err
	}

	if observation.FileSnapshot != nil {
		file := observation.FileSnapshot
		if _, err := tx.Exec(ctx, `
INSERT INTO file_snapshots (observation_id, etag, sha256sum, length, object_key)
VALUES ($1::uuid, $2, $3, $4, $5)`,
			observation.ID,
			file.Etag,
			file.Sha256Sum,
			file.Length,
			file.ObjectKey,
		); err != nil {
			return err
		}
	}

	if observation.Playlist != nil {
		if err := persistPlaylistObservation(ctx, tx, resource.ID, observation.ID, observation.Playlist); err != nil {
			return err
		}
	}

	if observation.HTMLElement != nil {
		var innerHTML, outerHTML, textContent *string
		if content := observation.HTMLElement.Content; content != nil {
			innerHTML, outerHTML, textContent = &content.InnerHTML, &content.OuterHTML, &content.TextContent
		}
		if _, err := tx.Exec(ctx, `
INSERT INTO html_element_snapshots (observation_id, inner_html, outer_html, text_content)
VALUES ($1::uuid, $2, $3, $4)`,
			observation.ID,
			innerHTML,
			outerHTML,
			textContent,
		); err != nil {
			return err
		}
	}

	if observation.Diff != nil {
		payload, err := json.Marshal(observation.Diff.Payload)
		if err != nil {
			return fmt.Errorf("marshal diff payload: %w", err)
		}
		if _, err := tx.Exec(ctx, `
INSERT INTO diffs (first_observation_id, second_observation_id, payload)
VALUES ($1::uuid, $2::uuid, $3::jsonb)`,
			observation.Diff.FirstObservationID,
			observation.Diff.SecondObservationID,
			string(payload),
		); err != nil {
			return err
		}
	}

	return tx.Commit(ctx)
}

// persistPlaylistObservation stores the current video states, the playlist snapshot
// and refreshes the list of unavailable videos of the tracked playlist.
func persistPlaylistObservation(ctx context.Context, tx pgx.Tx, resourceID, observationID string, playlist *domain.PlaylistObservation) error {
	if name := strings.TrimSpace(playlist.Name); name != "" {
		if _, err := tx.Exec(ctx, `
UPDATE tracked_resources
SET playlist_name = $2
WHERE id = $1::uuid`, resourceID, name); err != nil {
			return err
		}
	}

	videoIDs := make(map[string]struct{}, len(playlist.Videos))
	for _, video := range playlist.Videos {
		videoIDs[video.ID] = struct{}{}

		if _, err := tx.Exec(ctx, `
INSERT INTO video_states
    (id, saved_at, video_id, title, description, thumbnail_url, published_at, video_owner_channel_title, status)
VALUES
    ($1::uuid, $2, $3, $4, $5, $6, $7, $8, $9)`,
			video.ID,
			video.SavedAt,
			video.VideoID,
			video.Title,
			video.Description,
			video.ThumbnailURL,
			video.PublishedAt,
			video.VideoOwnerChannelTitle,
			video.Status,
		); err != nil {
			return err
		}
	}

	if _, err := tx.Exec(ctx, `
INSERT INTO playlist_snapshots (observation_id)
VALUES ($1::uuid)`, observationID); err != nil {
		return err
	}

	for position, video := range playlist.Videos {
		if _, err := tx.Exec(ctx, `
INSERT INTO playlist_snapshot_videos (observation_id, position, video_state_id)
VALUES ($1::uuid, $2, $3::uuid)`,
			observationID,
			position,
			video.ID,
		); err != nil {
			return err
		}
	}

	unavailableIDs := make([]string, 0, len(playlist.Unavailable))
	for _, unavailable := range playlist.Unavailable {
		if _, ok := videoIDs[unavailable.Current.ID]; !ok {
			return fmt.Errorf("unavailable video %s has no current state in snapshot", unavailable.VideoID)
		}
		unavailableIDs = append(unavailableIDs, unavailable.VideoID)
	}

	if _, err := tx.Exec(ctx, `
DELETE FROM playlist_unavailable_videos
WHERE tracked_resource_id = $1::uuid
  AND NOT (video_id = ANY($2::text[]))`,
		resourceID,
		unavailableIDs,
	); err != nil {
		return err
	}

	for _, unavailable := range playlist.Unavailable {
		var savedID *string
		if unavailable.Saved != nil {
			value := unavailable.Saved.ID
			savedID = &value
		}

		if _, err := tx.Exec(ctx, `
INSERT INTO playlist_unavailable_videos
    (id, tracked_resource_id, video_id, saved_video_state_id, current_video_state_id)
VALUES
    ($1::uuid, $2::uuid, $3, $4::uuid, $5::uuid)
ON CONFLICT (tracked_resource_id, video_id) DO UPDATE
SET saved_video_state_id = COALESCE(EXCLUDED.saved_video_state_id, playlist_unavailable_videos.saved_video_state_id),
    current_video_state_id = EXCLUDED.current_video_state_id`,
			uuid.NewString(),
			resourceID,
			unavailable.VideoID,
			savedID,
			unavailable.Current.ID,
		); err != nil {
			return err
		}
	}

	return nil
}

// Fail releases the lease and records a consecutive failure.
func (s *Store) Fail(ctx context.Context, resourceID, lockID string, nextRunAt time.Time) (bool, error) {
	tag, err := s.pool.Exec(ctx, `
UPDATE tracked_resources
SET lock_id = NULL,
    locked_until = NULL,
    consecutive_failures = consecutive_failures + 1,
    next_run_at = $3
WHERE id = $1::uuid
  AND lock_id = $2
  AND is_deleted = false`, resourceID, lockID, nextRunAt)
	if err != nil {
		return false, err
	}
	return tag.RowsAffected() > 0, nil
}

// Requeue releases the lease and schedules a retry without counting a failure.
// It is used for rate-limit deferrals.
func (s *Store) Requeue(ctx context.Context, resourceID, lockID string, nextRunAt time.Time) (bool, error) {
	tag, err := s.pool.Exec(ctx, `
UPDATE tracked_resources
SET lock_id = NULL,
    locked_until = NULL,
    next_run_at = $3
WHERE id = $1::uuid
  AND lock_id = $2
  AND is_deleted = false`, resourceID, lockID, nextRunAt)
	if err != nil {
		return false, err
	}
	return tag.RowsAffected() > 0, nil
}

// ExtendLease extends the lease if it is still owned by lockID.
func (s *Store) ExtendLease(ctx context.Context, resourceID, lockID string, lease time.Duration) (bool, error) {
	tag, err := s.pool.Exec(ctx, `
UPDATE tracked_resources
SET locked_until = now() + make_interval(secs => $3)
WHERE id = $1::uuid
  AND lock_id = $2
  AND is_deleted = false`, resourceID, lockID, lease.Seconds())
	if err != nil {
		return false, err
	}
	return tag.RowsAffected() > 0, nil
}
