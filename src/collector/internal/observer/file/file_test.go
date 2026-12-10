package file

import (
	"context"
	"crypto/sha256"
	"encoding/hex"
	"io"
	"net/http"
	"net/http/httptest"
	"strings"
	"testing"
	"time"

	"webobserver/collector/internal/domain"
	"webobserver/collector/internal/fetch"
)

// mockStorage is a minimal in-memory Storage for observer tests.
type mockStorage struct {
	uploads      map[string][]byte
	deleted      []string
	contentTypes map[string]string
}

func newMockStorage() *mockStorage {
	return &mockStorage{
		uploads:      make(map[string][]byte),
		contentTypes: make(map[string]string),
	}
}

func (m *mockStorage) Upload(_ context.Context, key string, body io.Reader, contentType string) error {
	data, err := io.ReadAll(body)
	if err != nil {
		return err
	}
	m.uploads[key] = data
	m.contentTypes[key] = contentType
	return nil
}

func (m *mockStorage) Delete(_ context.Context, key string) error {
	m.deleted = append(m.deleted, key)
	delete(m.uploads, key)
	return nil
}

func sha256Of(s string) string {
	sum := sha256.Sum256([]byte(s))
	return hex.EncodeToString(sum[:])
}

func newObserver(t *testing.T, storage storageIface, max int64) *Observer {
	t.Helper()
	// AllowPrivate enables dialing the loopback httptest server. Production
	// code must keep the SSRF dial check enabled (no options).
	client, err := fetch.NewWithOptions(5, "test-agent", fetch.Options{AllowPrivate: true})
	if err != nil {
		t.Fatalf("fetch.New: %v", err)
	}
	return New(client, storage, max)
}

type storageIface interface {
	Upload(ctx context.Context, key string, body io.Reader, contentType string) error
	Delete(ctx context.Context, key string) error
}

func newTestServer(t *testing.T, body string, status int, etag string) *httptest.Server {
	t.Helper()
	return httptest.NewServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		if etag != "" && r.Header.Get("If-None-Match") == etag {
			w.WriteHeader(http.StatusNotModified)
			return
		}
		if status != 0 {
			w.WriteHeader(status)
			return
		}
		if etag != "" {
			w.Header().Set("ETag", etag)
		}
		w.Header().Set("Content-Type", "application/octet-stream")
		_, _ = io.WriteString(w, body)
	}))
}

func TestObserveFirstTime(t *testing.T) {
	body := "hello world"
	server := newTestServer(t, body, 0, "")
	defer server.Close()

	st := newMockStorage()
	obs := newObserver(t, st, 4096)

	res := domain.Resource{
		ID:            "res-1",
		Discriminator: "file",
		FileURL:       server.URL,
		SaveToStorage: boolPtr(true),
	}

	result, err := obs.Observe(context.Background(), res, nil)
	if err != nil {
		t.Fatalf("Observe error: %v", err)
	}

	if !result.Changed {
		t.Fatal("first observation must be marked changed")
	}
	if result.FileSnapshot.Sha256Sum != sha256Of(body) {
		t.Fatalf("sha256 = %s, want %s", result.FileSnapshot.Sha256Sum, sha256Of(body))
	}
	if result.FileSnapshot.Length != int64(len(body)) {
		t.Fatalf("length = %d, want %d", result.FileSnapshot.Length, len(body))
	}
	if result.FileSnapshot.ObjectKey == nil {
		t.Fatal("object key must be set when saving to storage")
	}
	if _, ok := st.uploads[*result.FileSnapshot.ObjectKey]; !ok {
		t.Fatal("body must have been uploaded to storage")
	}
	sum, _ := result.SnapshotSummary.(domain.FileSnapshotSummary)
	if sum.Type != "file" || sum.Sha256Sum != sha256Of(body) {
		t.Fatalf("unexpected snapshot summary")
	}
}

func TestObserveUnchangedContent(t *testing.T) {
	body := "same content"
	server := newTestServer(t, body, 0, `"abc"`)
	defer server.Close()

	st := newMockStorage()
	obs := newObserver(t, st, 4096)

	res := domain.Resource{
		ID:            "res-2",
		Discriminator: "file",
		FileURL:       server.URL,
		SaveToStorage: boolPtr(false),
	}

	prev := &domain.PreviousObservation{
		ObservationID: "prev-obs",
		OccurredAt:    mustTime(t),
		File: &domain.FileSnapshotRecord{
			Etag:      strPtr(`"abc"`),
			Sha256Sum: sha256Of(body),
			Length:    int64(len(body)),
		},
	}

	result, err := obs.Observe(context.Background(), res, prev)
	if err != nil {
		t.Fatalf("Observe error: %v", err)
	}
	if result.Changed {
		t.Fatal("unchanged content must not be marked changed")
	}
	if result.DiffSummary != nil {
		t.Fatalf("unchanged content should produce no diff summary, got %v", result.DiffSummary)
	}
	// save_to_storage=false, so nothing uploaded.
	if len(st.uploads) != 0 {
		t.Fatalf("no upload expected, got %d", len(st.uploads))
	}
}

func TestObserveChangedContent(t *testing.T) {
	server := newTestServer(t, "new content", 0, `"new-etag"`)
	defer server.Close()

	st := newMockStorage()
	obs := newObserver(t, st, 4096)

	res := domain.Resource{
		ID:            "res-3",
		Discriminator: "file",
		FileURL:       server.URL,
		SaveToStorage: boolPtr(true),
	}

	prev := &domain.PreviousObservation{
		ObservationID: "prev-obs",
		OccurredAt:    mustTime(t),
		File: &domain.FileSnapshotRecord{
			Etag:      strPtr(`"old-etag"`),
			Sha256Sum: sha256Of("old content"),
			Length:    11,
		},
	}

	result, err := obs.Observe(context.Background(), res, prev)
	if err != nil {
		t.Fatalf("Observe error: %v", err)
	}
	if !result.Changed {
		t.Fatal("changed content must be marked changed")
	}
	if result.Diff == nil {
		t.Fatal("expected a diff record for changed content")
	}
	if result.Diff.FirstObservationID != "prev-obs" {
		t.Fatalf("first observation id = %s, want prev-obs", result.Diff.FirstObservationID)
	}
	payload, ok := result.Diff.Payload.(domain.FileDiffPayload)
	if !ok {
		t.Fatalf("unexpected diff payload type %T", result.Diff.Payload)
	}
	if !payload.ContentChanged {
		t.Fatal("diff payload must mark content changed")
	}
	if payload.EtagChangedFrom == nil || *payload.EtagChangedFrom != `"old-etag"` {
		t.Fatalf("etag changed from = %v, want old-etag", payload.EtagChangedFrom)
	}
}

func TestObserveNotModified(t *testing.T) {
	server := newTestServer(t, "", 0, `"same"`)
	defer server.Close()

	st := newMockStorage()
	obs := newObserver(t, st, 4096)

	res := domain.Resource{
		ID:            "res-4",
		Discriminator: "file",
		FileURL:       server.URL,
		SaveToStorage: boolPtr(false),
	}

	prev := &domain.PreviousObservation{
		ObservationID: "prev-obs",
		OccurredAt:    mustTime(t),
		File: &domain.FileSnapshotRecord{
			Etag:      strPtr(`"same"`),
			Sha256Sum: sha256Of("something"),
			Length:    9,
		},
	}

	// Server returns 304 because If-None-Match matches.
	result, err := obs.Observe(context.Background(), res, prev)
	if err != nil {
		t.Fatalf("Observe error: %v", err)
	}
	if result.Changed {
		t.Fatal("304 must not be marked changed")
	}
	if result.FileSnapshot.Sha256Sum != prev.File.Sha256Sum {
		t.Fatalf("304 should reuse previous snapshot hash, got %s", result.FileSnapshot.Sha256Sum)
	}
}

func TestObserveHTTPError(t *testing.T) {
	server := newTestServer(t, "not found", http.StatusNotFound, "")
	defer server.Close()

	obs := newObserver(t, newMockStorage(), 4096)

	res := domain.Resource{
		ID:            "res-5",
		Discriminator: "file",
		FileURL:       server.URL,
		SaveToStorage: boolPtr(false),
	}

	_, err := obs.Observe(context.Background(), res, nil)
	if err == nil {
		t.Fatal("expected error for 404")
	}
	var httpErr *fetch.HTTPError
	if !asHTTPError(err, &httpErr) {
		t.Fatalf("expected HTTPError, got %T: %v", err, err)
	}
	if httpErr.StatusCode != http.StatusNotFound {
		t.Fatalf("status = %d, want 404", httpErr.StatusCode)
	}
}

func TestObserveTooLarge(t *testing.T) {
	server := newTestServer(t, strings.Repeat("x", 1000), 0, "")
	defer server.Close()

	st := newMockStorage()
	obs := newObserver(t, st, 100)

	res := domain.Resource{
		ID:            "res-6",
		Discriminator: "file",
		FileURL:       server.URL,
		SaveToStorage: boolPtr(true),
	}

	_, err := obs.Observe(context.Background(), res, nil)
	var tooLarge *fetch.TooLargeError
	if !asTooLarge(err, &tooLarge) {
		t.Fatalf("expected TooLargeError, got %T: %v", err, err)
	}
	// Uploaded object must be cleaned up on failure.
	if len(st.uploads) != 0 {
		t.Fatalf("expected upload to be cleaned up, got %d objects", len(st.uploads))
	}
}

func TestHost(t *testing.T) {
	obs := newObserver(t, newMockStorage(), 4096)
	res := domain.Resource{FileURL: "https://Sub.Example.com:8443/path"}
	host, err := obs.Host(res)
	if err != nil {
		t.Fatalf("Host error: %v", err)
	}
	if host != "sub.example.com" {
		t.Fatalf("host = %s, want sub.example.com", host)
	}
}

func boolPtr(b bool) *bool    { return &b }
func strPtr(s string) *string { return &s }

func mustTime(t *testing.T) time.Time {
	t.Helper()
	return time.Date(2026, 1, 1, 12, 0, 0, 0, time.UTC)
}

func asHTTPError(err error, target **fetch.HTTPError) bool {
	if e, ok := err.(*fetch.HTTPError); ok {
		*target = e
		return true
	}
	return false
}

func asTooLarge(err error, target **fetch.TooLargeError) bool {
	if e, ok := err.(*fetch.TooLargeError); ok {
		*target = e
		return true
	}
	return false
}
