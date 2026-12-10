package schedule

import (
	"testing"
	"time"
)

func TestNextStandard(t *testing.T) {
	// 5-field expression: every minute at second 0.
	from := time.Date(2026, 1, 1, 12, 0, 30, 0, time.UTC)
	got, err := Next("*/5 * * * *", from)
	if err != nil {
		t.Fatalf("Next error: %v", err)
	}
	want := time.Date(2026, 1, 1, 12, 5, 0, 0, time.UTC)
	if !got.Equal(want) {
		t.Fatalf("got %v, want %v", got, want)
	}
}

func TestNextWithSeconds(t *testing.T) {
	// 6-field expression with seconds.
	from := time.Date(2026, 1, 1, 12, 0, 10, 0, time.UTC)
	got, err := Next("*/15 * * * * *", from)
	if err != nil {
		t.Fatalf("Next error: %v", err)
	}
	want := time.Date(2026, 1, 1, 12, 0, 15, 0, time.UTC)
	if !got.Equal(want) {
		t.Fatalf("got %v, want %v", got, want)
	}
}

func TestNextInvalidExpression(t *testing.T) {
	if _, err := Next("not a cron", time.Now()); err == nil {
		t.Fatal("expected error for invalid cron expression")
	}
}

func TestNextReturnsAfterFrom(t *testing.T) {
	from := time.Date(2026, 1, 1, 12, 0, 0, 0, time.UTC)
	got, err := Next("0 * * * *", from)
	if err != nil {
		t.Fatalf("Next error: %v", err)
	}
	// Must be strictly after "from".
	if !got.After(from) {
		t.Fatalf("next %v should be after from %v", got, from)
	}
}

func TestNextWithJitterDeterministic(t *testing.T) {
	from := time.Date(2026, 1, 1, 12, 0, 0, 0, time.UTC)
	maxJitter := 30 * time.Second

	got1, err := NextWithJitter("0 * * * *", from, "resource-a", maxJitter)
	if err != nil {
		t.Fatalf("NextWithJitter error: %v", err)
	}
	got2, err := NextWithJitter("0 * * * *", from, "resource-a", maxJitter)
	if err != nil {
		t.Fatalf("NextWithJitter error: %v", err)
	}
	if !got1.Equal(got2) {
		t.Fatalf("jitter must be deterministic for the same resource, got %v and %v", got1, got2)
	}

	// Jitter must stay within [next, next+maxJitter].
	base, _ := Next("0 * * * *", from)
	if got1.Before(base) {
		t.Fatalf("jittered time %v before base %v", got1, base)
	}
	if got1.After(base.Add(maxJitter)) {
		t.Fatalf("jittered time %v beyond base+maxJitter %v", got1, base.Add(maxJitter))
	}
}

func TestNextWithJitterDifferentResources(t *testing.T) {
	from := time.Date(2026, 1, 1, 12, 0, 0, 0, time.UTC)
	maxJitter := 60 * time.Second

	a, _ := NextWithJitter("0 * * * *", from, "resource-a", maxJitter)
	b, _ := NextWithJitter("0 * * * *", from, "resource-b", maxJitter)
	// The same cron + different resource IDs should spread the herd; it is
	// overwhelmingly unlikely that two distinct IDs hash to the same offset.
	if a.Equal(b) {
		t.Fatalf("expected different resources to get different jitter, both got %v", a)
	}
}

func TestNextWithJitterSkipsSecondsSchedule(t *testing.T) {
	from := time.Date(2026, 1, 1, 12, 0, 0, 0, time.UTC)
	maxJitter := 30 * time.Second

	base, err := Next("*/10 * * * * *", from)
	if err != nil {
		t.Fatalf("Next error: %v", err)
	}
	got, err := NextWithJitter("*/10 * * * * *", from, "resource-a", maxJitter)
	if err != nil {
		t.Fatalf("NextWithJitter error: %v", err)
	}
	// Second-level schedules are left untouched by jitter.
	if !got.Equal(base) {
		t.Fatalf("second-level schedule must not be jittered: got %v, want base %v", got, base)
	}
}

func TestBackoffExponential(t *testing.T) {
	base := 30 * time.Second
	max := time.Hour

	cases := []struct {
		failures int
		want     time.Duration
	}{
		{1, 30 * time.Second},
		{2, 60 * time.Second},
		{3, 120 * time.Second},
		{4, 240 * time.Second},
	}

	for _, c := range cases {
		got := Backoff(c.failures, base, max)
		if got != c.want {
			t.Fatalf("Backoff(%d) = %v, want %v", c.failures, got, c.want)
		}
	}
}

func TestBackoffCapsAtMax(t *testing.T) {
	max := time.Hour
	for failures := 1; failures < 30; failures++ {
		got := Backoff(failures, 30*time.Second, max)
		if got > max {
			t.Fatalf("Backoff(%d) = %v exceeds max %v", failures, got, max)
		}
	}
}

func TestBackoffClampsToBase(t *testing.T) {
	if got := Backoff(0, 0, 0); got != time.Second {
		t.Fatalf("Backoff(0,0,0) = %v, want 1s", got)
	}
}
