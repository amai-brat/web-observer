// Package file implements the "file" tracked-resource observer.
package file

import (
	"context"
	"crypto/sha256"
	"encoding/hex"
	"errors"
	"fmt"
	"io"
	"net/http"
	"strings"
	"time"

	"github.com/google/uuid"

	"webobserver/collector/internal/domain"
	"webobserver/collector/internal/fetch"
	"webobserver/collector/internal/observer"
	"webobserver/collector/internal/storage"
)

// Observer downloads a remote file, hashes it on the fly and optionally stores the body in S3.
type Observer struct {
	client   *fetch.Client
	storage  storage.Storage
	maxBytes int64
}

// New creates a file observer.
func New(client *fetch.Client, storage storage.Storage, maxBytes int64) *Observer {
	return &Observer{
		client:   client,
		storage:  storage,
		maxBytes: maxBytes,
	}
}

// Discriminator implements observer.Observer.
func (o *Observer) Discriminator() string { return "file" }

// Host implements observer.Observer.
func (o *Observer) Host(res domain.Resource) (string, error) {
	u, err := fetch.ValidateURL(res.FileURL)
	if err != nil {
		return "", observer.Permanent(fmt.Errorf("invalid file URL: %w", err))
	}
	host := strings.ToLower(u.Hostname())
	if host == "" {
		host = strings.ToLower(u.Host)
	}
	return host, nil
}

// Observe implements observer.Observer.
func (o *Observer) Observe(ctx context.Context, res domain.Resource, prev *domain.PreviousObservation) (domain.ObservationToSave, error) {
	if strings.TrimSpace(res.FileURL) == "" {
		return domain.ObservationToSave{}, observer.Permanent(errors.New("file URL is empty"))
	}

	var etag string
	if prev != nil && prev.File != nil && prev.File.Etag != nil {
		etag = *prev.File.Etag
	}

	resp, err := o.client.Get(ctx, res.FileURL, etag)
	if err != nil {
		return domain.ObservationToSave{}, fmt.Errorf("fetch file: %w", err)
	}

	if resp.StatusCode == http.StatusNotModified {
		_ = resp.Body.Close()
		if prev == nil || prev.File == nil {
			return domain.ObservationToSave{}, observer.Permanent(errors.New("received 304 without a previous snapshot"))
		}
		return unchanged(prev), nil
	}

	if resp.StatusCode < http.StatusOK || resp.StatusCode >= http.StatusMultipleChoices {
		return domain.ObservationToSave{}, fetch.NewHTTPError(resp)
	}
	defer func() { _ = resp.Body.Close() }()

	if resp.ContentLength > o.maxBytes {
		return domain.ObservationToSave{}, &fetch.TooLargeError{Limit: o.maxBytes}
	}

	observationID := newObservationID()
	save := res.ShouldSaveToStorage()
	objectKey := fmt.Sprintf("tracked-resources/%s/observations/%s", res.ID, observationID)
	contentType := resp.Header.Get("Content-Type")
	if contentType == "" {
		contentType = "application/octet-stream"
	}

	sha256Sum, length, storedKey, err := o.consumeBody(ctx, resp.Body, save, objectKey, contentType)
	if err != nil {
		return domain.ObservationToSave{}, err
	}

	etagPtr := nonEmpty(resp.Header.Get("ETag"))
	now := time.Now().UTC()

	observation := domain.ObservationToSave{
		ID:         observationID,
		OccurredAt: now,
		SnapshotSummary: domain.FileSnapshotSummary{
			Type:      "file",
			Sha256Sum: sha256Sum,
			Length:    length,
		},
		FileSnapshot: domain.FileSnapshotRecord{
			Etag:      etagPtr,
			Sha256Sum: sha256Sum,
			Length:    length,
			ObjectKey: storedKey,
		},
		StoredNewObject: storedKey != nil,
	}

	if prev == nil || prev.File == nil {
		observation.Changed = true
		return observation, nil
	}

	contentChanged := prev.File.Sha256Sum != sha256Sum || prev.File.Length != length
	observation.Changed = contentChanged

	if contentChanged {
		observation.DiffSummary = domain.FileDiffSummary{
			Type:           "file",
			ContentChanged: true,
		}
		observation.Diff = &domain.DiffRecord{
			FirstObservationID:  prev.ObservationID,
			SecondObservationID: observationID,
			Payload: domain.FileDiffPayload{
				Type:              "file",
				ContentChanged:    true,
				EtagChangedFrom:   prev.File.Etag,
				EtagChangedTo:     etagPtr,
				Sha256ChangedFrom: &prev.File.Sha256Sum,
				Sha256ChangedTo:   &sha256Sum,
			},
		}
	}

	return observation, nil
}

// unchanged builds the result for a 304 Not Modified response: the content has
// not changed, so no diff summary or diff payload is produced.
func unchanged(prev *domain.PreviousObservation) domain.ObservationToSave {
	return domain.ObservationToSave{
		ID:         newObservationID(),
		OccurredAt: time.Now().UTC(),
		SnapshotSummary: domain.FileSnapshotSummary{
			Type:      "file",
			Sha256Sum: prev.File.Sha256Sum,
			Length:    prev.File.Length,
		},
		FileSnapshot: *prev.File,
		Changed:      false,
	}
}

func (o *Observer) consumeBody(ctx context.Context, body io.Reader, save bool, objectKey, contentType string) (string, int64, *string, error) {
	hasher := sha256.New()
	limited := io.LimitReader(body, o.maxBytes+1)
	tee := io.TeeReader(limited, hasher)
	counted := &countingReader{r: tee}

	if save {
		if o.storage == nil {
			return "", 0, nil, observer.Permanent(errors.New("storage is not configured but save_to_storage is enabled"))
		}
		if err := o.storage.Upload(ctx, objectKey, counted, contentType); err != nil {
			return "", 0, nil, fmt.Errorf("upload snapshot: %w", err)
		}
	} else if _, err := io.Copy(io.Discard, counted); err != nil {
		return "", 0, nil, fmt.Errorf("read response body: %w", err)
	}

	if counted.n > o.maxBytes {
		if save && o.storage != nil {
			cleanupCtx, cancel := context.WithTimeout(context.Background(), 10*time.Second)
			_ = o.storage.Delete(cleanupCtx, objectKey)
			cancel()
		}
		return "", 0, nil, &fetch.TooLargeError{Limit: o.maxBytes}
	}

	sum := hex.EncodeToString(hasher.Sum(nil))
	var key *string
	if save {
		key = &objectKey
	}
	return sum, counted.n, key, nil
}

type countingReader struct {
	r io.Reader
	n int64
}

func (c *countingReader) Read(p []byte) (int, error) {
	n, err := c.r.Read(p)
	c.n += int64(n)
	return n, err
}

func nonEmpty(value string) *string {
	if strings.TrimSpace(value) == "" {
		return nil
	}
	return &value
}

func newObservationID() string {
	id, err := uuid.NewV7()
	if err != nil {
		return uuid.NewString()
	}
	return id.String()
}
