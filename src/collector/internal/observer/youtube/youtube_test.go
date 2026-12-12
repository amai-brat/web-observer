package youtube

import (
	"testing"
	"time"

	"webobserver/collector/internal/domain"
)

func TestExtractPlaylistID(t *testing.T) {
	cases := map[string]string{
		"https://www.youtube.com/playlist?list=PL1234567890":  "PL1234567890",
		"https://youtube.com/playlist?list=PL1234567890&si=x": "PL1234567890",
		"www.youtube.com/playlist?list=PL1234567890":          "PL1234567890",
		"PL1234567890": "PL1234567890",
	}
	for raw, want := range cases {
		got, err := ExtractPlaylistID(raw)
		if err != nil {
			t.Fatalf("ExtractPlaylistID(%q) error: %v", raw, err)
		}
		if got != want {
			t.Fatalf("ExtractPlaylistID(%q) = %q, want %q", raw, got, want)
		}
	}

	for _, raw := range []string{"", "https://www.youtube.com/watch?v=abc", "not a playlist"} {
		if _, err := ExtractPlaylistID(raw); err == nil {
			t.Fatalf("ExtractPlaylistID(%q) expected error", raw)
		}
	}
}

func TestIsUnavailable(t *testing.T) {
	for _, status := range []string{statusPrivate, statusUnspecified} {
		if !isUnavailable(status) {
			t.Fatalf("%q must be unavailable", status)
		}
	}
	for _, status := range []string{"public", "unlisted", ""} {
		if isUnavailable(status) {
			t.Fatalf("%q must be available", status)
		}
	}
}

func TestBuildDiffClassifiesChanges(t *testing.T) {
	now := time.Now().UTC()

	previousA := testState("a", "A", "public", now)
	previousB := testState("b", "B", "public", now)
	previousC := testState("c", "C", "public", now)

	currentA := testState("a", "A changed", "public", now.Add(time.Minute))
	currentB := testState("b", "B", "private", now.Add(time.Minute))
	currentD := testState("d", "D", "public", now.Add(time.Minute))

	previous := map[string]domain.VideoStateRecord{
		previousA.VideoID: previousA,
		previousB.VideoID: previousB,
		previousC.VideoID: previousC,
	}
	current := map[string]domain.VideoStateRecord{
		currentA.VideoID: currentA,
		currentB.VideoID: currentB,
		currentD.VideoID: currentD,
	}
	unavailable := []domain.UnavailableVideoRecord{
		{VideoID: currentB.VideoID, Saved: &previousB, Current: currentB},
	}

	diff := buildDiff(previous, current, unavailable)

	if len(diff.added) != 1 || diff.added[0].VideoID != "d" {
		t.Fatalf("added = %+v, want [d]", diff.added)
	}
	if len(diff.removed) != 1 || diff.removed[0].VideoID != "c" {
		t.Fatalf("removed = %+v, want [c]", diff.removed)
	}
	if len(diff.changed) != 1 || diff.changed[0].Current.VideoID != "a" {
		t.Fatalf("changed = %+v, want [a]", diff.changed)
	}
	if len(diff.unavailable) != 1 || diff.unavailable[0].Current.VideoID != "b" {
		t.Fatalf("unavailable = %+v, want [b]", diff.unavailable)
	}
	if diff.unavailable[0].Saved == nil || diff.unavailable[0].Saved.ID != previousB.ID {
		t.Fatalf("unavailable saved state = %+v, want %q", diff.unavailable[0].Saved, previousB.ID)
	}
}

func TestBuildDiffIgnoresIdsAndSavedAt(t *testing.T) {
	now := time.Now().UTC()
	previous := testState("a", "A", "public", now)
	current := previous
	current.ID = "another-id"
	current.SavedAt = now.Add(time.Hour)

	diff := buildDiff(
		map[string]domain.VideoStateRecord{previous.VideoID: previous},
		map[string]domain.VideoStateRecord{current.VideoID: current},
		nil,
	)
	if !diff.isEmpty() {
		t.Fatalf("expected empty diff, got %+v", diff)
	}
}

func testState(videoID, title, status string, at time.Time) domain.VideoStateRecord {
	owner := "Owner"
	return domain.VideoStateRecord{
		ID:                     videoID + "-state",
		SavedAt:                at,
		VideoID:                videoID,
		Title:                  title,
		Description:            "description",
		ThumbnailURL:           "https://example.com/" + videoID + ".jpg",
		PublishedAt:            &at,
		VideoOwnerChannelTitle: &owner,
		Status:                 status,
	}
}
