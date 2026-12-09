// Package domain contains types shared by the collector's storage, observers and pipeline.
package domain

import "time"

// Resource is a claimed tracked resource together with the template flags required for observation.
type Resource struct {
	ID                  string
	UserID              string
	TemplateID          int32
	Discriminator       string
	FileURL             string
	CronExpression      string
	SaveToStorage       *bool
	SupportsStorage     bool
	NextRunAt           *time.Time
	ConsecutiveFailures int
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
}

// FileSnapshotRecord is the persisted metadata of one file snapshot.
type FileSnapshotRecord struct {
	Etag      *string
	Sha256Sum string
	Length    int64
	ObjectKey *string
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
	FileSnapshot    FileSnapshotRecord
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
