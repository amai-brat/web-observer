package pipeline

import (
	"errors"
	"net/http"
	"testing"
	"time"

	"webobserver/collector/internal/config"
	"webobserver/collector/internal/domain"
	"webobserver/collector/internal/fetch"
	"webobserver/collector/internal/observer"
)

func newTestRunner() *Runner {
	return &Runner{cfg: config.Config{
		BackoffBase: 30 * time.Second,
		BackoffMax:  time.Hour,
		MaxJitter:   0,
	}}
}

func TestFailureNextRun_UsesBackoffForTransientError(t *testing.T) {
	r := newTestRunner()
	resource := domain.Resource{ID: "res-1", CronExpression: "*/5 * * * *"}
	before := time.Now().UTC()

	next := r.failureNextRun(resource, errors.New("dial timeout"))

	if next.Before(before.Add(29*time.Second)) || next.After(before.Add(31*time.Second)) {
		t.Fatalf("next run = %s, want about now + 30s", next)
	}
}

func TestFailureNextRun_HonorsRetryAfter(t *testing.T) {
	r := newTestRunner()
	resource := domain.Resource{ID: "res-1", CronExpression: "*/5 * * * *"}
	before := time.Now().UTC()

	next := r.failureNextRun(resource, &fetch.HTTPError{
		StatusCode: http.StatusTooManyRequests,
		RetryAfter: 2 * time.Minute,
	})

	if next.Before(before.Add(119*time.Second)) || next.After(before.Add(121*time.Second)) {
		t.Fatalf("next run = %s, want about now + 2m", next)
	}
}

func TestFailureNextRun_PermanentErrorUsesCron(t *testing.T) {
	r := newTestRunner()
	resource := domain.Resource{ID: "res-1", CronExpression: "*/5 * * * *"}
	before := time.Now().UTC()

	next := r.failureNextRun(resource, observer.Permanent(errors.New("bad URL")))

	if !next.After(before) {
		t.Fatalf("next run = %s, want a future cron occurrence", next)
	}
	if next.After(before.Add(6 * time.Minute)) {
		t.Fatalf("next run = %s, want no later than the next 5-minute slot", next)
	}
}
