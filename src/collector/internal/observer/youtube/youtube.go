// Package youtube implements the "youtube_playlist" tracked-resource observer.
package youtube

import (
	"context"
	"errors"
	"fmt"
	"net/url"
	"regexp"
	"sort"
	"strings"
	"time"

	"github.com/google/uuid"
	"google.golang.org/api/googleapi"
	youtubeapi "google.golang.org/api/youtube/v3"

	"webobserver/collector/internal/domain"
	"webobserver/collector/internal/observer"
)

const (
	discriminator = "youtube_playlist"
	maxPageSize   = 50

	statusPrivate           = "private"
	statusUnspecified       = "privacyStatusUnspecified"
	playlistItemsParts      = "snippet,contentDetails,status"
	youtubePlaylistRateHost = "youtube.googleapis.com"
	playlistIDRegexpPattern = `^[A-Za-z0-9_-]{10,}$`
)

var playlistIDRegexp = regexp.MustCompile(playlistIDRegexpPattern)

// SavedVideoFinder returns globally saved (available) states of videos. Video
// states are not tied to a user, so a saved variant can be shared by playlists
// of different users.
type SavedVideoFinder interface {
	LatestSavedVideoStates(ctx context.Context, videoIDs []string) (map[string]domain.VideoStateRecord, error)
}

// Observer fetches a YouTube playlist with the official Google API client and
// compares it with the previous snapshot.
type Observer struct {
	service *youtubeapi.Service
	saved   SavedVideoFinder
}

// New creates a YouTube playlist observer.
func New(service *youtubeapi.Service, saved SavedVideoFinder) *Observer {
	return &Observer{service: service, saved: saved}
}

// Discriminator implements observer.Observer.
func (o *Observer) Discriminator() string { return discriminator }

// Host implements observer.Observer.
func (o *Observer) Host(res domain.Resource) (string, error) {
	if _, err := ExtractPlaylistID(res.PlaylistURL); err != nil {
		return "", observer.Permanent(err)
	}
	return youtubePlaylistRateHost, nil
}

// Observe implements observer.Observer.
func (o *Observer) Observe(ctx context.Context, res domain.Resource, prev *domain.PreviousObservation) (domain.ObservationToSave, error) {
	playlistID, err := ExtractPlaylistID(res.PlaylistURL)
	if err != nil {
		return domain.ObservationToSave{}, observer.Permanent(err)
	}

	now := time.Now().UTC()
	name, videos, err := o.fetchPlaylist(ctx, playlistID, now)
	if err != nil {
		return domain.ObservationToSave{}, err
	}

	currentByID := make(map[string]domain.VideoStateRecord, len(videos))
	for _, video := range videos {
		currentByID[video.VideoID] = video
	}

	var previousByID map[string]domain.VideoStateRecord
	if prev != nil && prev.Playlist != nil {
		previousByID = make(map[string]domain.VideoStateRecord, len(prev.Playlist.Videos))
		for _, video := range prev.Playlist.Videos {
			previousByID[video.VideoID] = video
		}
	}

	unavailable := o.resolveUnavailable(ctx, videos, previousByID)

	observation := domain.ObservationToSave{
		ID:         newID(),
		OccurredAt: now,
		SnapshotSummary: domain.PlaylistSnapshotSummary{
			Type:                  discriminator,
			VideoCount:            len(videos),
			UnavailableVideoCount: len(unavailable),
		},
		Playlist: &domain.PlaylistObservation{
			Name:        name,
			Videos:      videos,
			Unavailable: unavailable,
		},
	}

	if prev == nil || prev.Playlist == nil {
		observation.Changed = true
		return observation, nil
	}

	diff := buildDiff(previousByID, currentByID, unavailable)
	if diff.isEmpty() {
		observation.Changed = false
		return observation, nil
	}

	observation.Changed = true
	observation.DiffSummary = domain.PlaylistDiffSummary{
		Type:        discriminator,
		Added:       len(diff.added),
		Removed:     len(diff.removed),
		Changed:     len(diff.changed),
		Unavailable: len(diff.unavailable),
	}
	observation.Diff = &domain.DiffRecord{
		FirstObservationID:  prev.ObservationID,
		SecondObservationID: observation.ID,
		Payload: domain.PlaylistDiffPayload{
			Type:        discriminator,
			Added:       diff.added,
			Removed:     diff.removed,
			Changed:     diff.changed,
			Unavailable: diff.unavailable,
		},
	}
	return observation, nil
}

// ExtractPlaylistID accepts a playlist URL, a URL without a scheme, or a bare
// playlist identifier.
func ExtractPlaylistID(raw string) (string, error) {
	raw = strings.TrimSpace(raw)
	if raw == "" {
		return "", errors.New("playlist URL is empty")
	}

	probe := raw
	if !strings.Contains(probe, "://") {
		probe = "https://" + probe
	}
	if parsed, err := url.Parse(probe); err == nil {
		if list := strings.TrimSpace(parsed.Query().Get("list")); list != "" {
			return list, nil
		}
	}

	if playlistIDRegexp.MatchString(raw) {
		return raw, nil
	}
	return "", fmt.Errorf("cannot extract YouTube playlist id from %q", raw)
}

func (o *Observer) fetchPlaylist(
	ctx context.Context,
	playlistID string,
	savedAt time.Time,
) (string, []domain.VideoStateRecord, error) {
	name, err := o.fetchPlaylistName(ctx, playlistID)
	if err != nil {
		return "", nil, err
	}

	videos := make([]domain.VideoStateRecord, 0, maxPageSize)
	pageToken := ""

	for {
		call := o.service.PlaylistItems.
			List([]string{playlistItemsParts}).
			PlaylistId(playlistID).
			MaxResults(maxPageSize).
			Context(ctx)
		if pageToken != "" {
			call = call.PageToken(pageToken)
		}

		response, err := call.Do()
		if err != nil {
			return "", nil, classifyAPIError(err)
		}

		for _, item := range response.Items {
			videos = append(videos, toVideoState(item, savedAt))
		}

		if response.NextPageToken == "" {
			break
		}
		pageToken = response.NextPageToken
	}

	return name, videos, nil
}

// fetchPlaylistName returns the public title of the playlist. The title is
// stored on the tracked resource and shown in the UI.
func (o *Observer) fetchPlaylistName(ctx context.Context, playlistID string) (string, error) {
	response, err := o.service.Playlists.
		List([]string{"snippet"}).
		Id(playlistID).
		MaxResults(1).
		Context(ctx).
		Do()
	if err != nil {
		return "", classifyAPIError(err)
	}
	if len(response.Items) == 0 || response.Items[0].Snippet == nil {
		return "", nil
	}
	return strings.TrimSpace(response.Items[0].Snippet.Title), nil
}

func (o *Observer) resolveUnavailable(
	ctx context.Context,
	videos []domain.VideoStateRecord,
	previous map[string]domain.VideoStateRecord,
) []domain.UnavailableVideoRecord {
	unavailable := make([]domain.UnavailableVideoRecord, 0)
	var missingSaved []string

	for _, video := range videos {
		if !isUnavailable(video.Status) {
			continue
		}

		var saved *domain.VideoStateRecord
		if previousVideo, ok := previous[video.VideoID]; ok && !isUnavailable(previousVideo.Status) {
			previousCopy := previousVideo
			saved = &previousCopy
		}
		if saved == nil {
			missingSaved = append(missingSaved, video.VideoID)
		}

		unavailable = append(unavailable, domain.UnavailableVideoRecord{
			VideoID: video.VideoID,
			Saved:   saved,
			Current: video,
		})
	}

	if len(missingSaved) == 0 || o.saved == nil {
		return unavailable
	}

	savedStates, err := o.saved.LatestSavedVideoStates(ctx, missingSaved)
	if err != nil {
		// A missing saved variant is not critical for the current snapshot; the
		// state remains null and can be resolved by a later observation.
		return unavailable
	}

	for i := range unavailable {
		if unavailable[i].Saved != nil {
			continue
		}
		if savedState, ok := savedStates[unavailable[i].VideoID]; ok {
			value := savedState
			unavailable[i].Saved = &value
		}
	}
	return unavailable
}

type playlistDiff struct {
	added       []domain.VideoStateRecord
	removed     []domain.VideoStateRecord
	changed     []domain.PlaylistChangedVideo
	unavailable []domain.PlaylistUnavailableChange
}

func (d playlistDiff) isEmpty() bool {
	return len(d.added) == 0 && len(d.removed) == 0 && len(d.changed) == 0 && len(d.unavailable) == 0
}

func buildDiff(
	previous map[string]domain.VideoStateRecord,
	current map[string]domain.VideoStateRecord,
	unavailable []domain.UnavailableVideoRecord,
) playlistDiff {
	var diff playlistDiff

	unavailableByID := make(map[string]domain.UnavailableVideoRecord, len(unavailable))
	for _, video := range unavailable {
		unavailableByID[video.VideoID] = video
	}

	for id, video := range current {
		previousVideo, existed := previous[id]
		if !existed {
			diff.added = append(diff.added, video)
			continue
		}

		if isUnavailable(video.Status) && !isUnavailable(previousVideo.Status) {
			change := domain.PlaylistUnavailableChange{Current: video}
			if unavailableVideo, ok := unavailableByID[id]; ok && unavailableVideo.Saved != nil {
				saved := *unavailableVideo.Saved
				change.Saved = &saved
			} else {
				previousCopy := previousVideo
				change.Saved = &previousCopy
			}
			diff.unavailable = append(diff.unavailable, change)
			continue
		}

		if videoStateChanged(previousVideo, video) {
			diff.changed = append(diff.changed, domain.PlaylistChangedVideo{
				Previous: previousVideo,
				Current:  video,
			})
		}
	}

	for id, video := range previous {
		if _, exists := current[id]; !exists {
			diff.removed = append(diff.removed, video)
		}
	}

	sort.Slice(diff.added, func(i, j int) bool { return diff.added[i].VideoID < diff.added[j].VideoID })
	sort.Slice(diff.removed, func(i, j int) bool { return diff.removed[i].VideoID < diff.removed[j].VideoID })
	sort.Slice(diff.changed, func(i, j int) bool { return diff.changed[i].Current.VideoID < diff.changed[j].Current.VideoID })
	sort.Slice(diff.unavailable, func(i, j int) bool {
		return diff.unavailable[i].Current.VideoID < diff.unavailable[j].Current.VideoID
	})

	return diff
}

func toVideoState(item *youtubeapi.PlaylistItem, savedAt time.Time) domain.VideoStateRecord {
	videoID := ""
	publishedAtRaw := ""
	title := ""
	description := ""
	thumbnailURL := ""
	ownerTitle := ""
	status := statusUnspecified

	if item.ContentDetails != nil {
		videoID = item.ContentDetails.VideoId
		publishedAtRaw = item.ContentDetails.VideoPublishedAt
	}
	if item.Snippet != nil {
		if videoID == "" && item.Snippet.ResourceId != nil {
			videoID = item.Snippet.ResourceId.VideoId
		}
		title = item.Snippet.Title
		description = item.Snippet.Description
		thumbnailURL = pickThumbnail(item.Snippet.Thumbnails)
		ownerTitle = item.Snippet.VideoOwnerChannelTitle
		if publishedAtRaw == "" {
			publishedAtRaw = item.Snippet.PublishedAt
		}
	}
	if item.Status != nil && strings.TrimSpace(item.Status.PrivacyStatus) != "" {
		status = item.Status.PrivacyStatus
	}

	return domain.VideoStateRecord{
		ID:                     newID(),
		SavedAt:                savedAt,
		VideoID:                videoID,
		Title:                  title,
		Description:            description,
		ThumbnailURL:           thumbnailURL,
		PublishedAt:            parseTime(publishedAtRaw),
		VideoOwnerChannelTitle: nonEmpty(ownerTitle),
		Status:                 status,
	}
}

func pickThumbnail(thumbnails *youtubeapi.ThumbnailDetails) string {
	if thumbnails == nil {
		return ""
	}

	candidates := []*youtubeapi.Thumbnail{
		thumbnails.Maxres,
		thumbnails.Standard,
		thumbnails.High,
		thumbnails.Medium,
		thumbnails.Default,
	}
	for _, thumbnail := range candidates {
		if thumbnail != nil && strings.TrimSpace(thumbnail.Url) != "" {
			return thumbnail.Url
		}
	}
	return ""
}

func parseTime(value string) *time.Time {
	if strings.TrimSpace(value) == "" {
		return nil
	}
	parsed, err := time.Parse(time.RFC3339, value)
	if err != nil {
		return nil
	}
	utc := parsed.UTC()
	return &utc
}

func nonEmpty(value string) *string {
	if strings.TrimSpace(value) == "" {
		return nil
	}
	return &value
}

func videoStateChanged(previous, current domain.VideoStateRecord) bool {
	return previous.VideoID != current.VideoID ||
		previous.Title != current.Title ||
		previous.Description != current.Description ||
		previous.ThumbnailURL != current.ThumbnailURL ||
		!sameTime(previous.PublishedAt, current.PublishedAt) ||
		!sameString(previous.VideoOwnerChannelTitle, current.VideoOwnerChannelTitle) ||
		previous.Status != current.Status
}

func sameTime(a, b *time.Time) bool {
	if a == nil || b == nil {
		return a == nil && b == nil
	}
	return a.Equal(*b)
}

func sameString(a, b *string) bool {
	if a == nil || b == nil {
		return a == nil && b == nil
	}
	return *a == *b
}

// isUnavailable reports whether the YouTube privacy status means the video is
// not available to viewers.
func isUnavailable(status string) bool {
	switch status {
	case statusPrivate, statusUnspecified:
		return true
	default:
		return false
	}
}

func classifyAPIError(err error) error {
	var apiErr *googleapi.Error
	if !errors.As(err, &apiErr) {
		return fmt.Errorf("fetch YouTube playlist: %w", err)
	}

	wrapped := fmt.Errorf("fetch YouTube playlist: %w", err)
	switch apiErr.Code {
	case 400, 401, 404:
		return observer.Permanent(wrapped)
	case 403:
		for _, detail := range apiErr.Errors {
			switch detail.Reason {
			case "quotaExceeded", "rateLimitExceeded", "userRateLimitExceeded":
				return wrapped
			}
		}
		return observer.Permanent(wrapped)
	case 408, 425, 429, 500, 502, 503, 504:
		return wrapped
	default:
		if apiErr.Code >= 500 {
			return wrapped
		}
		return observer.Permanent(wrapped)
	}
}

func newID() string {
	id, err := uuid.NewV7()
	if err != nil {
		return uuid.NewString()
	}
	return id.String()
}
