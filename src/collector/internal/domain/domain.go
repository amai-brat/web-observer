// Package domain contains types shared by the collector's storage, observers and pipeline.
package domain

import "time"

// Resource is a claimed tracked resource together with the template flags required for observation.
type Resource struct {
	ID                  string
	UserID              string
	UserEmail           string
	TemplateID          int32
	TemplateName        string
	Trigger             string
	TriggerDescription  string
	Discriminator       string
	FileURL             string
	PlaylistURL         string
	PageURL             string
	XPath               string
	CronExpression      string
	SaveToStorage       *bool
	SupportsStorage     bool
	NextRunAt           *time.Time
	ConsecutiveFailures int
}

// TargetURL returns the URL of the observed resource depending on its template.
func (r Resource) TargetURL() string {
	switch r.Discriminator {
	case "file":
		return r.FileURL
	case "youtube_playlist":
		return r.PlaylistURL
	case "html_element":
		return r.PageURL
	default:
		return ""
	}
}

// ShouldSaveToStorage resolves the nullable resource flag against the template default.
func (r Resource) ShouldSaveToStorage() bool {
	if r.SaveToStorage != nil {
		return *r.SaveToStorage
	}
	return r.SupportsStorage
}

// PreviousObservation is the state of the latest successful observation needed by observers.
type PreviousObservation struct {
	ObservationID string
	OccurredAt    time.Time
	File          *FileSnapshotRecord
	Playlist      *PlaylistSnapshotRecord
	HTMLElement   *HTMLElementSnapshotRecord
}

// FileSnapshotRecord is the persisted metadata of one file snapshot.
type FileSnapshotRecord struct {
	Etag      *string
	Sha256Sum string
	Length    int64
	ObjectKey *string
}

// HTMLElementSnapshotRecord is the persisted state of one HTML element snapshot.
// Content is nil when the element was not found on the page.
type HTMLElementSnapshotRecord struct {
	Content *HTMLElementContent
}

// HTMLElementContent is the saved content of an HTML element.
type HTMLElementContent struct {
	InnerHTML   string `json:"innerHtml"`
	OuterHTML   string `json:"outerHtml"`
	TextContent string `json:"textContent"`
}

// PlaylistSnapshotRecord is the persisted state of one playlist snapshot.
type PlaylistSnapshotRecord struct {
	ObservationID string
	OccurredAt    time.Time
	Videos        []VideoStateRecord
}

// VideoStateRecord is one saved state of a YouTube video.
type VideoStateRecord struct {
	ID                     string     `json:"id"`
	SavedAt                time.Time  `json:"savedAt"`
	VideoID                string     `json:"videoId"`
	Title                  string     `json:"title"`
	Description            string     `json:"description"`
	ThumbnailURL           string     `json:"thumbnailUrl"`
	PublishedAt            *time.Time `json:"publishedAt"`
	VideoOwnerChannelTitle *string    `json:"videoOwnerChannelTitle"`
	Status                 string     `json:"status"`
}

// PlaylistObservation is the playlist-specific part of an observation to save.
type PlaylistObservation struct {
	Name        string
	Videos      []VideoStateRecord
	Unavailable []UnavailableVideoRecord
}

// UnavailableVideoRecord is an unavailable video of a tracked playlist together
// with its saved (before unavailability) and current state.
type UnavailableVideoRecord struct {
	VideoID string
	Saved   *VideoStateRecord
	Current VideoStateRecord
}

// DiffRecord links two observations and stores the full diff payload.
type DiffRecord struct {
	FirstObservationID  string
	SecondObservationID string
	Payload             any
}

// ObservationToSave is a complete observation produced by an observer.
type ObservationToSave struct {
	ID              string
	OccurredAt      time.Time
	SnapshotSummary any
	DiffSummary     any
	FileSnapshot    *FileSnapshotRecord
	Playlist        *PlaylistObservation
	HTMLElement     *HTMLElementSnapshotRecord
	Diff            *DiffRecord
	Changed         bool
	StoredNewObject bool
}

// FileSnapshotSummary is the jsonb snapshot summary understood by core-api.
type FileSnapshotSummary struct {
	Type      string `json:"$type"`
	Sha256Sum string `json:"sha256Sum"`
	Length    int64  `json:"length"`
}

// FileDiffSummary is the jsonb diff summary understood by core-api.
type FileDiffSummary struct {
	Type           string `json:"$type"`
	ContentChanged bool   `json:"contentChanged"`
}

// FileDiffPayload is the jsonb diff payload understood by core-api.
type FileDiffPayload struct {
	Type              string  `json:"$type"`
	ContentChanged    bool    `json:"contentChanged"`
	EtagChangedFrom   *string `json:"etagChangedFrom"`
	EtagChangedTo     *string `json:"etagChangedTo"`
	Sha256ChangedFrom *string `json:"sha256ChangedFrom"`
	Sha256ChangedTo   *string `json:"sha256ChangedTo"`
}

// PlaylistSnapshotSummary is the jsonb snapshot summary understood by core-api.
type PlaylistSnapshotSummary struct {
	Type                  string `json:"$type"`
	VideoCount            int    `json:"videoCount"`
	UnavailableVideoCount int    `json:"unavailableVideoCount"`
}

// PlaylistDiffSummary is the jsonb diff summary understood by core-api.
type PlaylistDiffSummary struct {
	Type        string `json:"$type"`
	Added       int    `json:"added"`
	Removed     int    `json:"removed"`
	Changed     int    `json:"changed"`
	Unavailable int    `json:"unavailable"`
}

// PlaylistChangedVideo describes a changed video and its previous state.
type PlaylistChangedVideo struct {
	Previous VideoStateRecord `json:"previous"`
	Current  VideoStateRecord `json:"current"`
}

// PlaylistUnavailableChange describes a video that became unavailable.
type PlaylistUnavailableChange struct {
	Saved   *VideoStateRecord `json:"saved"`
	Current VideoStateRecord  `json:"current"`
}

// PlaylistDiffPayload is the jsonb diff payload understood by core-api.
type PlaylistDiffPayload struct {
	Type        string                      `json:"$type"`
	Added       []VideoStateRecord          `json:"added"`
	Removed     []VideoStateRecord          `json:"removed"`
	Changed     []PlaylistChangedVideo      `json:"changed"`
	Unavailable []PlaylistUnavailableChange `json:"unavailable"`
}

// HTMLElementSnapshotSummary is the jsonb snapshot summary understood by core-api.
type HTMLElementSnapshotSummary struct {
	Type        string  `json:"$type"`
	Found       bool    `json:"found"`
	TextPreview *string `json:"textPreview"`
}

// HTMLElementDiffSummary is the jsonb diff summary understood by core-api.
type HTMLElementDiffSummary struct {
	Type         string `json:"$type"`
	TextChanged  bool   `json:"textChanged"`
	FoundChanged bool   `json:"foundChanged"`
}

// HTMLElementDiffPayload is the jsonb diff payload understood by core-api.
type HTMLElementDiffPayload struct {
	Type        string              `json:"$type"`
	TextChanged bool                `json:"textChanged"`
	Previous    *HTMLElementContent `json:"previous"`
	Current     *HTMLElementContent `json:"current"`
}
