package store

import (
	"context"
	"os"
	"testing"
	"time"

	"github.com/google/uuid"

	"webobserver/collector/internal/domain"
)

// defaultDatabaseURL points at the local development Postgres (see deploy/compose.yaml).
const defaultDatabaseURL = "postgres://appuser:app_password@localhost:5440/appuser?sslmode=disable"

func databaseURL() string {
	if value := os.Getenv("COLLECTOR_TEST_DATABASE_URL"); value != "" {
		return value
	}
	return defaultDatabaseURL
}

// testUserID and testTemplateID match the seeded dev data.
const (
	testUserID     = "01a25139-acc2-72e9-a800-a614f570a089"
	testTemplateID = 1
)

func newTestStore(t *testing.T) *Store {
	t.Helper()
	if os.Getenv("COLLECTOR_INTEGRATION") == "" {
		t.Skip("set COLLECTOR_INTEGRATION=1 to run store integration tests")
	}
	ctx := context.Background()
	st, err := New(ctx, databaseURL(), 8)
	if err != nil {
		t.Fatalf("New: %v", err)
	}
	t.Cleanup(st.Close)
	return st
}

// createResource inserts a due tracked resource owned by the test user.
func createResource(t *testing.T, st *Store, discriminator, fileURL string, saveToStorage *bool, nextRunAt *time.Time) string {
	t.Helper()
	ctx := context.Background()
	id := uuid.NewString()

	_, err := st.pool.Exec(ctx, `
INSERT INTO tracked_resources
  (id, user_id, template_id, started_at, cron_expression, save_to_storage, is_deleted, discriminator, file_url, next_run_at)
VALUES
  ($1::uuid, $2::uuid, $3, now(), '*/30 * * * *', $4, false, $5, $6, $7)`,
		id, testUserID, testTemplateID, saveToStorage, discriminator, fileURL, nextRunAt)
	if err != nil {
		t.Fatalf("insert resource: %v", err)
	}

	t.Cleanup(func() {
		ctx := context.Background()
		_, _ = st.pool.Exec(ctx, `
DELETE FROM tracked_resources WHERE id = $1::uuid`, id)
	})
	return id
}

func TestClaimPicksUpDueResource(t *testing.T) {
	st := newTestStore(t)
	ctx := context.Background()

	// A resource with next_run_at in the past must be claimed.
	id := createResource(t, st, "file", "https://example.com/f", boolPtr(true), timePtr(time.Now().Add(-time.Minute)))

	resources, err := st.Claim(ctx, "instance-1", 10, time.Minute)
	if err != nil {
		t.Fatalf("Claim: %v", err)
	}

	found := false
	for _, r := range resources {
		if r.ID == id {
			found = true
			break
		}
	}
	if !found {
		t.Fatalf("claimed set %v does not contain resource %s", ids(resources), id)
	}

	// After claiming, the row must be locked for instance-1.
	var lockID *string
	err = st.pool.QueryRow(ctx, `SELECT lock_id FROM tracked_resources WHERE id = $1::uuid`, id).Scan(&lockID)
	if err != nil {
		t.Fatalf("query lock: %v", err)
	}
	if lockID == nil || *lockID != "instance-1" {
		t.Fatalf("lock_id = %v, want instance-1", lockID)
	}
}

func TestClaimSkipsLockedResource(t *testing.T) {
	st := newTestStore(t)
	ctx := context.Background()

	// A resource locked by another instance with a future locked_until must be skipped.
	id := createResource(t, st, "file", "https://example.com/f2", boolPtr(true), timePtr(time.Now().Add(-time.Minute)))
	_, err := st.pool.Exec(ctx, `
UPDATE tracked_resources SET lock_id = $2, locked_until = now() + interval '5 minutes'
WHERE id = $1::uuid`, id, "other-instance")
	if err != nil {
		t.Fatalf("lock resource: %v", err)
	}

	resources, err := st.Claim(ctx, "instance-1", 10, time.Minute)
	if err != nil {
		t.Fatalf("Claim: %v", err)
	}
	for _, r := range resources {
		if r.ID == id {
			t.Fatalf("resource %s locked by another instance was claimed", id)
		}
	}
}

func TestClaimDoesNotReturnFutureResource(t *testing.T) {
	st := newTestStore(t)
	ctx := context.Background()

	id := createResource(t, st, "file", "https://example.com/f3", boolPtr(true), timePtr(time.Now().Add(time.Hour)))

	resources, err := st.Claim(ctx, "instance-1", 10, time.Minute)
	if err != nil {
		t.Fatalf("Claim: %v", err)
	}
	for _, r := range resources {
		if r.ID == id {
			t.Fatalf("future resource %s was claimed", id)
		}
	}
}

func TestCompletePersistsAndReleases(t *testing.T) {
	st := newTestStore(t)
	ctx := context.Background()

	id := createResource(t, st, "file", "https://example.com/f4", boolPtr(true), timePtr(time.Now().Add(-time.Second)))

	resources, err := st.Claim(ctx, "instance-1", 10, time.Minute)
	if err != nil {
		t.Fatalf("Claim: %v", err)
	}
	if len(resources) == 0 {
		t.Fatal("no resources claimed")
	}

	// Seed a previous observation so the diff has a valid first_observation_id FK.
	prevObsID := uuid.NewString()
	if _, err := st.pool.Exec(ctx, `
INSERT INTO observations (id, tracked_resource_id, occured_at, snapshot_summary)
VALUES ($1::uuid, $2::uuid, now() - interval '1 hour', '{"$type":"file","sha256Sum":"old","length":3}'::jsonb)`,
		prevObsID, id); err != nil {
		t.Fatalf("seed previous observation: %v", err)
	}

	obsID := uuid.NewString()
	obs := domain.ObservationToSave{
		ID:         obsID,
		OccurredAt: time.Now().UTC(),
		SnapshotSummary: domain.FileSnapshotSummary{
			Type:      "file",
			Sha256Sum: "abc",
			Length:    3,
		},
		FileSnapshot: &domain.FileSnapshotRecord{
			Etag:      strPtr(`"abc"`),
			Sha256Sum: "abc",
			Length:    3,
			ObjectKey: strPtr("some/key"),
		},
		DiffSummary: domain.FileDiffSummary{Type: "file", ContentChanged: true},
		Diff: &domain.DiffRecord{
			FirstObservationID:  prevObsID,
			SecondObservationID: obsID,
			Payload:             domain.FileDiffPayload{Type: "file", ContentChanged: true},
		},
		Changed: true,
	}

	next := time.Now().UTC().Add(30 * time.Minute)
	if err := st.Complete(ctx, domain.Resource{ID: id}, "instance-1", obs, next); err != nil {
		t.Fatalf("Complete: %v", err)
	}

	// The lease must be released and next_run_at set.
	var lockID *string
	var gotNext *time.Time
	var lastChange *time.Time
	err = st.pool.QueryRow(ctx, `
SELECT lock_id, next_run_at, last_change_at FROM tracked_resources WHERE id = $1::uuid`, id).
		Scan(&lockID, &gotNext, &lastChange)
	if err != nil {
		t.Fatalf("query: %v", err)
	}
	if lockID != nil {
		t.Fatalf("lock_id not released, got %v", *lockID)
	}
	if gotNext == nil || !gotNext.Equal(next.Truncate(time.Microsecond)) {
		t.Fatalf("next_run_at = %v, want %v", gotNext, next)
	}
	if lastChange == nil {
		t.Fatal("last_change_at must be set for changed observation")
	}

	// The observation, file snapshot and diff rows must be persisted.
	var obsCount, snapshotCount, diffCount int
	err = st.pool.QueryRow(ctx, `
SELECT (SELECT count(*) FROM observations WHERE id = $1::uuid),
       (SELECT count(*) FROM file_snapshots WHERE observation_id = $1::uuid),
       (SELECT count(*) FROM diffs WHERE second_observation_id = $1::uuid)`, obsID).
		Scan(&obsCount, &snapshotCount, &diffCount)
	if err != nil {
		t.Fatalf("count query: %v", err)
	}
	if obsCount != 1 || snapshotCount != 1 || diffCount != 1 {
		t.Fatalf("expected 1 observation/1 snapshot/1 diff, got %d/%d/%d", obsCount, snapshotCount, diffCount)
	}
}

func TestCompleteRejectsLostLease(t *testing.T) {
	st := newTestStore(t)
	ctx := context.Background()

	id := createResource(t, st, "file", "https://example.com/f5", boolPtr(true), timePtr(time.Now().Add(-time.Second)))
	// No claim: Complete with the wrong lock id must fail with ErrLockLost.
	obs := domain.ObservationToSave{
		ID:         uuid.NewString(),
		OccurredAt: time.Now().UTC(),
		SnapshotSummary: domain.FileSnapshotSummary{
			Type:      "file",
			Sha256Sum: "x",
			Length:    1,
		},
		FileSnapshot: &domain.FileSnapshotRecord{Sha256Sum: "x", Length: 1},
		Changed:      false,
	}
	err := st.Complete(ctx, domain.Resource{ID: id}, "wrong-instance", obs, time.Now().UTC().Add(time.Hour))
	if err != ErrLockLost {
		t.Fatalf("Complete err = %v, want ErrLockLost", err)
	}
}

func TestFailIncrementsConsecutiveFailures(t *testing.T) {
	st := newTestStore(t)
	ctx := context.Background()

	id := createResource(t, st, "file", "https://example.com/f6", boolPtr(true), timePtr(time.Now().Add(-time.Second)))
	if _, err := st.Claim(ctx, "instance-1", 10, time.Minute); err != nil {
		t.Fatalf("Claim: %v", err)
	}

	next := time.Now().UTC().Add(time.Hour)
	ok, err := st.Fail(ctx, id, "instance-1", next)
	if err != nil {
		t.Fatalf("Fail: %v", err)
	}
	if !ok {
		t.Fatal("Fail returned false")
	}

	var failures int
	var lockID *string
	err = st.pool.QueryRow(ctx, `SELECT consecutive_failures, lock_id FROM tracked_resources WHERE id = $1::uuid`, id).
		Scan(&failures, &lockID)
	if err != nil {
		t.Fatalf("query: %v", err)
	}
	if failures != 1 {
		t.Fatalf("consecutive_failures = %d, want 1", failures)
	}
	if lockID != nil {
		t.Fatalf("lock_id not released after Fail")
	}
}

func TestRequeueAndExtendLease(t *testing.T) {
	st := newTestStore(t)
	ctx := context.Background()

	id := createResource(t, st, "file", "https://example.com/f7", boolPtr(true), timePtr(time.Now().Add(-time.Second)))
	if _, err := st.Claim(ctx, "instance-1", 10, time.Minute); err != nil {
		t.Fatalf("Claim: %v", err)
	}

	ok, err := st.ExtendLease(ctx, id, "instance-1", 10*time.Minute)
	if err != nil {
		t.Fatalf("ExtendLease: %v", err)
	}
	if !ok {
		t.Fatal("ExtendLease returned false")
	}

	next := time.Now().UTC().Add(5 * time.Second)
	ok, err = st.Requeue(ctx, id, "instance-1", next)
	if err != nil {
		t.Fatalf("Requeue: %v", err)
	}
	if !ok {
		t.Fatal("Requeue returned false")
	}
}

func TestPreviousObservation(t *testing.T) {
	st := newTestStore(t)
	if os.Getenv("COLLECTOR_INTEGRATION") == "" {
		t.Skip("set COLLECTOR_INTEGRATION=1 to run store integration tests")
	}
	ctx := context.Background()

	id := createResource(t, st, "file", "https://example.com/f8", boolPtr(true), timePtr(time.Now().Add(-time.Second)))
	if _, err := st.Claim(ctx, "instance-1", 10, time.Minute); err != nil {
		t.Fatalf("Claim: %v", err)
	}

	prev, err := st.PreviousObservation(ctx, domain.Resource{ID: id, Discriminator: "file"})
	if err != nil {
		t.Fatalf("PreviousObservation: %v", err)
	}
	if prev != nil {
		t.Fatalf("expect no previous observation, got %+v", prev)
	}
}

func ids(resources []domain.Resource) []string {
	out := make([]string, len(resources))
	for i, r := range resources {
		out[i] = r.ID
	}
	return out
}

func boolPtr(b bool) *bool { return &b }

func timePtr(t time.Time) *time.Time { return &t }

func strPtr(s string) *string { return &s }
