package store

import (
	"context"
	"testing"
	"time"

	"github.com/google/uuid"

	"webobserver/collector/internal/domain"
)

func createHTMLElementResource(t *testing.T, st *Store, userID string) string {
	t.Helper()
	ctx := context.Background()
	id := uuid.NewString()

	_, err := st.pool.Exec(ctx, `
INSERT INTO tracked_resources
  (id, user_id, template_id, started_at, cron_expression, is_deleted, discriminator, page_url, xpath, next_run_at)
VALUES
  ($1::uuid, $2::uuid, 3, now(), '*/30 * * * *', false, 'html_element', 'https://example.com/', '//h1', now() - interval '1 minute')`,
		id, userID)
	if err != nil {
		t.Fatalf("insert HTML element resource: %v", err)
	}

	t.Cleanup(func() {
		ctx := context.Background()
		_, _ = st.pool.Exec(ctx, `DELETE FROM tracked_resources WHERE id = $1::uuid`, id)
	})
	return id
}

func claimByID(t *testing.T, st *Store, instanceID, resourceID string) domain.Resource {
	t.Helper()
	resources, err := st.Claim(context.Background(), instanceID, 100, time.Minute)
	if err != nil {
		t.Fatalf("Claim: %v", err)
	}
	for _, resource := range resources {
		if resource.ID == resourceID {
			return resource
		}
	}
	t.Fatalf("resource %s was not claimed", resourceID)
	return domain.Resource{}
}

func TestHTMLElementObservationPersistsFoundAndMissingElement(t *testing.T) {
	st := newTestStore(t)
	ctx := context.Background()
	const instanceID = "instance-html"

	resourceID := createHTMLElementResource(t, st, createTestUser(t, st))
	resource := claimByID(t, st, instanceID, resourceID)
	if resource.PageURL != "https://example.com/" || resource.XPath != "//h1" {
		t.Fatalf("claimed page_url = %q, xpath = %q", resource.PageURL, resource.XPath)
	}

	prev, err := st.PreviousObservation(ctx, resource)
	if err != nil || prev != nil {
		t.Fatalf("PreviousObservation = %v, %v; want nil", prev, err)
	}

	now := time.Now().UTC()
	content := &domain.HTMLElementContent{InnerHTML: "Hi", OuterHTML: "<h1>Hi</h1>", TextContent: "Hi"}
	first := domain.ObservationToSave{
		ID:              uuid.NewString(),
		OccurredAt:      now,
		SnapshotSummary: domain.HTMLElementSnapshotSummary{Type: "html_element", Found: true},
		HTMLElement:     &domain.HTMLElementSnapshotRecord{Content: content},
		Changed:         true,
	}
	if err := st.Complete(ctx, resource, instanceID, first, now.Add(-time.Second)); err != nil {
		t.Fatalf("Complete first observation: %v", err)
	}

	prev, err = st.PreviousObservation(ctx, resource)
	if err != nil {
		t.Fatalf("PreviousObservation: %v", err)
	}
	if prev == nil || prev.HTMLElement == nil || prev.HTMLElement.Content == nil || *prev.HTMLElement.Content != *content {
		t.Fatalf("unexpected previous observation %+v", prev)
	}

	resource = claimByID(t, st, instanceID, resourceID)
	second := domain.ObservationToSave{
		ID:              uuid.NewString(),
		OccurredAt:      now.Add(time.Minute),
		SnapshotSummary: domain.HTMLElementSnapshotSummary{Type: "html_element"},
		HTMLElement:     &domain.HTMLElementSnapshotRecord{},
		Changed:         true,
	}
	second.Diff = &domain.DiffRecord{
		FirstObservationID:  first.ID,
		SecondObservationID: second.ID,
		Payload:             domain.HTMLElementDiffPayload{Type: "html_element", TextChanged: true, Previous: content},
	}
	if err := st.Complete(ctx, resource, instanceID, second, now.Add(time.Hour)); err != nil {
		t.Fatalf("Complete second observation: %v", err)
	}

	prev, err = st.PreviousObservation(ctx, resource)
	if err != nil {
		t.Fatalf("PreviousObservation after second observation: %v", err)
	}
	if prev == nil || prev.ObservationID != second.ID || prev.HTMLElement == nil || prev.HTMLElement.Content != nil {
		t.Fatalf("expected a previous observation without content, got %+v", prev)
	}
}
