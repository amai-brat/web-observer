package store

import (
	"context"
	"testing"
	"time"

	"github.com/google/uuid"

	"webobserver/collector/internal/domain"
)

func createPlaylistResource(t *testing.T, st *Store, userID string) string {
	t.Helper()
	ctx := context.Background()
	id := uuid.NewString()

	_, err := st.pool.Exec(ctx, `
INSERT INTO tracked_resources
  (id, user_id, template_id, started_at, cron_expression, save_to_storage, is_deleted, discriminator, playlist_url, next_run_at)
VALUES
  ($1::uuid, $2::uuid, 2, now(), '*/30 * * * *', NULL, false, 'youtube_playlist', $3, now() - interval '1 minute')`,
		id, userID, "https://www.youtube.com/playlist?list=PL-test-playlist")
	if err != nil {
		t.Fatalf("insert playlist resource: %v", err)
	}

	t.Cleanup(func() {
		ctx := context.Background()
		_, _ = st.pool.Exec(ctx, `DELETE FROM tracked_resources WHERE id = $1::uuid`, id)
	})
	return id
}

func createTestUser(t *testing.T, st *Store) string {
	t.Helper()
	ctx := context.Background()
	id := uuid.NewString()
	email := id + "@example.com"

	_, err := st.pool.Exec(ctx, `
INSERT INTO users (id, name, email, password)
VALUES ($1::uuid, 'Playlist Test', $2, 'hash')`, id, email)
	if err != nil {
		t.Fatalf("insert user: %v", err)
	}

	t.Cleanup(func() {
		ctx := context.Background()
		_, _ = st.pool.Exec(ctx, `DELETE FROM users WHERE id = $1::uuid`, id)
	})
	return id
}

func videoState(videoID, title, status string, at time.Time) domain.VideoStateRecord {
	owner := "Owner " + videoID
	return domain.VideoStateRecord{
		ID:                     uuid.NewString(),
		SavedAt:                at,
		VideoID:                videoID,
		Title:                  title,
		Description:            title + " description",
		ThumbnailURL:           "https://example.com/" + videoID + ".jpg",
		PublishedAt:            &at,
		VideoOwnerChannelTitle: &owner,
		Status:                 status,
	}
}

func TestPlaylistObservationPersistsSnapshotAndUnavailableVideos(t *testing.T) {
	st := newTestStore(t)
	ctx := context.Background()

	userID := createTestUser(t, st)
	resourceID := createPlaylistResource(t, st, userID)

	resources, err := st.Claim(ctx, "instance-playlist", 10, time.Minute)
	if err != nil {
		t.Fatalf("Claim: %v", err)
	}
	found := false
	for _, resource := range resources {
		if resource.ID == resourceID {
			found = true
		}
	}
	if !found {
		t.Fatal("playlist resource was not claimed")
	}

	now := time.Now().UTC()
	videoA := "video-a-" + uuid.NewString()
	videoB := "video-b-" + uuid.NewString()
	videoC := "video-c-" + uuid.NewString()
	available := videoState(videoA, "Video A", "public", now)
	unavailable := videoState(videoB, "Video B", "private", now)

	first := domain.ObservationToSave{
		ID:         uuid.NewString(),
		OccurredAt: now,
		SnapshotSummary: domain.PlaylistSnapshotSummary{
			Type:                  "youtube_playlist",
			VideoCount:            2,
			UnavailableVideoCount: 1,
		},
		Playlist: &domain.PlaylistObservation{
			Name:   "Test playlist",
			Videos: []domain.VideoStateRecord{available, unavailable},
			Unavailable: []domain.UnavailableVideoRecord{
				{VideoID: unavailable.VideoID, Current: unavailable},
			},
		},
		Changed: true,
	}

	if err := st.Complete(ctx, domain.Resource{ID: resourceID}, "instance-playlist", first, now.Add(-time.Second)); err != nil {
		t.Fatalf("Complete first observation: %v", err)
	}

	var playlistName *string
	if err := st.pool.QueryRow(ctx, `
SELECT playlist_name
FROM tracked_resources
WHERE id = $1::uuid`, resourceID).Scan(&playlistName); err != nil {
		t.Fatalf("query playlist name: %v", err)
	}
	if playlistName == nil || *playlistName != "Test playlist" {
		t.Fatalf("playlist_name = %v, want %q", playlistName, "Test playlist")
	}

	prev, err := st.PreviousObservation(ctx, domain.Resource{
		ID:            resourceID,
		Discriminator: "youtube_playlist",
	})
	if err != nil {
		t.Fatalf("PreviousObservation: %v", err)
	}
	if prev == nil || prev.Playlist == nil {
		t.Fatal("expected previous playlist snapshot")
	}
	if len(prev.Playlist.Videos) != 2 {
		t.Fatalf("previous snapshot videos = %d, want 2", len(prev.Playlist.Videos))
	}

	saved, err := st.LatestSavedVideoStates(ctx, []string{available.VideoID})
	if err != nil {
		t.Fatalf("LatestSavedVideoStates: %v", err)
	}
	if saved[available.VideoID].ID != available.ID {
		t.Fatalf("latest saved state = %q, want %q", saved[available.VideoID].ID, available.ID)
	}

	resources, err = st.Claim(ctx, "instance-playlist", 10, time.Minute)
	if err != nil {
		t.Fatalf("Claim second time: %v", err)
	}
	found = false
	for _, resource := range resources {
		if resource.ID == resourceID {
			found = true
		}
	}
	if !found {
		t.Fatal("playlist resource was not claimed the second time")
	}

	availableNowUnavailable := videoState(videoA, "Video A", "privacyStatusUnspecified", now.Add(time.Minute))
	added := videoState(videoC, "Video C", "public", now.Add(time.Minute))

	second := domain.ObservationToSave{
		ID:         uuid.NewString(),
		OccurredAt: now.Add(time.Minute),
		SnapshotSummary: domain.PlaylistSnapshotSummary{
			Type:                  "youtube_playlist",
			VideoCount:            2,
			UnavailableVideoCount: 1,
		},
		Playlist: &domain.PlaylistObservation{
			Videos: []domain.VideoStateRecord{availableNowUnavailable, added},
			Unavailable: []domain.UnavailableVideoRecord{
				{VideoID: availableNowUnavailable.VideoID, Saved: &available, Current: availableNowUnavailable},
			},
		},
		DiffSummary: domain.PlaylistDiffSummary{
			Type:        "youtube_playlist",
			Added:       1,
			Removed:     1,
			Unavailable: 1,
		},
		Diff: &domain.DiffRecord{
			FirstObservationID:  prev.ObservationID,
			SecondObservationID: "",
			Payload: domain.PlaylistDiffPayload{
				Type:        "youtube_playlist",
				Added:       []domain.VideoStateRecord{added},
				Removed:     []domain.VideoStateRecord{unavailable},
				Unavailable: []domain.PlaylistUnavailableChange{{Saved: &available, Current: availableNowUnavailable}},
			},
		},
		Changed: true,
	}
	second.Diff.SecondObservationID = second.ID

	if err := st.Complete(ctx, domain.Resource{ID: resourceID}, "instance-playlist", second, now.Add(-time.Second)); err != nil {
		t.Fatalf("Complete second observation: %v", err)
	}

	var videoID string
	var savedID, currentID *string
	err = st.pool.QueryRow(ctx, `
SELECT video_id, saved_video_state_id::text, current_video_state_id::text
FROM playlist_unavailable_videos
WHERE tracked_resource_id = $1::uuid`, resourceID).Scan(&videoID, &savedID, &currentID)
	if err != nil {
		t.Fatalf("query unavailable video: %v", err)
	}
	if videoID != availableNowUnavailable.VideoID {
		t.Fatalf("unavailable video_id = %q, want %q", videoID, availableNowUnavailable.VideoID)
	}
	if savedID == nil || *savedID != available.ID {
		t.Fatalf("saved_video_state_id = %v, want %q", savedID, available.ID)
	}
	if currentID == nil || *currentID != availableNowUnavailable.ID {
		t.Fatalf("current_video_state_id = %v, want %q", currentID, availableNowUnavailable.ID)
	}

	prev, err = st.PreviousObservation(ctx, domain.Resource{
		ID:            resourceID,
		Discriminator: "youtube_playlist",
	})
	if err != nil {
		t.Fatalf("PreviousObservation after second observation: %v", err)
	}
	if len(prev.Playlist.Videos) != 2 {
		t.Fatalf("second snapshot videos = %d, want 2", len(prev.Playlist.Videos))
	}

	saved, err = st.LatestSavedVideoStates(ctx, []string{availableNowUnavailable.VideoID})
	if err != nil {
		t.Fatalf("LatestSavedVideoStates after unavailability: %v", err)
	}
	if saved[availableNowUnavailable.VideoID].ID != available.ID {
		t.Fatalf("saved state after unavailability = %q, want %q", saved[availableNowUnavailable.VideoID].ID, available.ID)
	}
}
