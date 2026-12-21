// Package pipeline implements the pull-based scheduler and worker pool.
package pipeline

import (
	"context"
	"errors"
	"log/slog"
	"sync"
	"sync/atomic"
	"time"

	"github.com/google/uuid"

	"webobserver/collector/internal/config"
	"webobserver/collector/internal/domain"
	"webobserver/collector/internal/fetch"
	"webobserver/collector/internal/notifications"
	"webobserver/collector/internal/observer"
	"webobserver/collector/internal/ratelimit"
	"webobserver/collector/internal/schedule"
	"webobserver/collector/internal/storage"
	"webobserver/collector/internal/store"
	"webobserver/collector/internal/trigger"
)

// Runner claims due resources with backpressure and processes them in a bounded worker pool.
type Runner struct {
	cfg        config.Config
	store      *store.Store
	registry   *observer.Registry
	triggers   *trigger.Registry
	publisher  notifications.Publisher
	limiter    *ratelimit.Registry
	storage    storage.Storage
	log        *slog.Logger
	instanceID string

	jobs     chan domain.Resource
	wake     chan struct{}
	inFlight atomic.Int64
}

// New creates a runner.
func New(
	cfg config.Config,
	st *store.Store,
	registry *observer.Registry,
	triggers *trigger.Registry,
	publisher notifications.Publisher,
	limiter *ratelimit.Registry,
	objectStorage storage.Storage,
	log *slog.Logger,
) *Runner {
	return &Runner{
		cfg:        cfg,
		store:      st,
		registry:   registry,
		triggers:   triggers,
		publisher:  publisher,
		limiter:    limiter,
		storage:    objectStorage,
		log:        log,
		instanceID: cfg.InstanceID,
		jobs:       make(chan domain.Resource, cfg.Workers),
		wake:       make(chan struct{}, 1),
	}
}

// Run starts workers and the claim loop. It stops claiming on ctx cancellation and
// then drains in-flight observations for up to ShutdownTimeout before aborting them.
func (r *Runner) Run(ctx context.Context) error {
	r.log.Info("collector started",
		"instance_id", r.instanceID,
		"workers", r.cfg.Workers,
		"claim_batch", r.cfg.ClaimBatch,
		"observers", r.registry.Names(),
		"triggers", r.triggers.Names(),
		"notifications_enabled", r.publisher != nil,
	)

	workCtx, cancelWork := context.WithCancel(context.Background())
	defer cancelWork()

	var wg sync.WaitGroup
	for i := 0; i < r.cfg.Workers; i++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			for resource := range r.jobs {
				r.process(workCtx, resource)
				r.inFlight.Add(-1)
				r.notify()
			}
		}()
	}

	r.claim(ctx)

	ticker := time.NewTicker(r.cfg.PollInterval)
	defer ticker.Stop()

	for {
		select {
		case <-ctx.Done():
			r.log.Info("collector shutting down, draining in-flight observations",
				"in_flight", r.inFlight.Load())
			close(r.jobs)

			done := make(chan struct{})
			go func() {
				wg.Wait()
				close(done)
			}()

			select {
			case <-done:
			case <-time.After(r.cfg.ShutdownTimeout):
				r.log.Warn("shutdown timeout exceeded, aborting in-flight observations")
				cancelWork()
				<-done
			}

			r.log.Info("collector stopped")
			return nil

		case <-ticker.C:
			r.claim(ctx)

		case <-r.wake:
			r.claim(ctx)
		}
	}
}

func (r *Runner) claim(ctx context.Context) {
	if err := ctx.Err(); err != nil {
		return
	}

	capacity := int64(r.cfg.Workers) - r.inFlight.Load()
	if capacity <= 0 {
		return
	}
	batch := capacity
	if batch > int64(r.cfg.ClaimBatch) {
		batch = int64(r.cfg.ClaimBatch)
	}

	dbCtx, cancel := context.WithTimeout(ctx, 15*time.Second)
	resources, err := r.store.Claim(dbCtx, r.instanceID, int(batch), r.cfg.LeaseDuration)
	cancel()
	if err != nil {
		if ctx.Err() == nil {
			r.log.Error("claim resources", "error", err)
		}
		return
	}
	if len(resources) == 0 {
		return
	}

	r.log.Debug("claimed resources", "count", len(resources))

	for i := range resources {
		r.inFlight.Add(1)
		select {
		case r.jobs <- resources[i]:
		case <-ctx.Done():
			// The claim transaction already committed, so release the rest immediately.
			for j := i; j < len(resources); j++ {
				r.inFlight.Add(-1)
				r.releaseUnprocessed(resources[j])
			}
			return
		}
	}
}

func (r *Runner) releaseUnprocessed(resource domain.Resource) {
	ctx, cancel := context.WithTimeout(context.Background(), r.cfg.SaveTimeout)
	defer cancel()

	ok, err := r.store.Requeue(ctx, resource.ID, r.instanceID, time.Now().UTC().Add(time.Second))
	if err != nil {
		r.log.Error("release unprocessed resource", "resource_id", resource.ID, "error", err)
		return
	}
	if !ok {
		r.log.Warn("could not release unprocessed resource, lease is gone", "resource_id", resource.ID)
	}
}

func (r *Runner) process(parent context.Context, resource domain.Resource) {
	log := r.log.With(
		"resource_id", resource.ID,
		"template", resource.Discriminator,
	)

	taskCtx, cancelTask := context.WithCancel(parent)
	defer cancelTask()
	go r.heartbeat(taskCtx, resource.ID, cancelTask, log)

	obs, ok := r.registry.Get(resource.Discriminator)
	if !ok {
		r.fail(resource, observer.Permanent(&observer.UnsupportedError{Discriminator: resource.Discriminator}), log)
		return
	}

	prev, err := r.store.PreviousObservation(taskCtx, resource)
	if err != nil {
		r.fail(resource, err, log)
		return
	}

	host, err := obs.Host(resource)
	if err != nil {
		r.fail(resource, err, log)
		return
	}

	release, err := r.limiter.Acquire(taskCtx, host)
	if err != nil {
		var throttled *ratelimit.ThrottledError
		if errors.As(err, &throttled) {
			log.Debug("host is throttled, requeueing",
				"host", host,
				"retry_after", throttled.RetryAfter)
			r.requeue(resource, throttled.RetryAfter, log)
			return
		}

		r.fail(resource, err, log)
		return
	}
	defer release()

	log.Debug("observing", "host", host, "has_previous", prev != nil)

	observeCtx, cancelObserve := context.WithTimeout(taskCtx, r.cfg.ObservationTimeout)
	result, err := obs.Observe(observeCtx, resource, prev)
	cancelObserve()
	if err != nil {
		r.fail(resource, err, log)
		return
	}

	// Stop the heartbeat before committing: once the lease is released there is
	// nothing left to extend, and a late heartbeat would log a false lease loss.
	cancelTask()

	next, err := schedule.NextWithJitter(resource.CronExpression, time.Now().UTC(), resource.ID, r.cfg.MaxJitter)
	if err != nil || next.IsZero() {
		log.Error("compute next run, using one hour fallback", "error", err, "cron", resource.CronExpression)
		next = time.Now().UTC().Add(time.Hour)
	}

	saveCtx, cancelSave := context.WithTimeout(context.Background(), r.cfg.SaveTimeout)
	err = r.store.Complete(saveCtx, resource, r.instanceID, result, next)
	cancelSave()
	if err != nil {
		if errors.Is(err, store.ErrLockLost) {
			log.Warn("lease was lost before result commit, discarding observation")
			r.discardStoredObject(result)
			return
		}
		log.Error("persist observation", "error", err)
		return
	}

	attrs := []any{
		"changed", result.Changed,
		"next_run_at", next,
	}
	if result.FileSnapshot != nil {
		attrs = append(attrs, "length", result.FileSnapshot.Length)
	}
	if result.Playlist != nil {
		attrs = append(attrs,
			"videos", len(result.Playlist.Videos),
			"unavailable", len(result.Playlist.Unavailable),
		)
	}
	if result.HTMLElement != nil {
		attrs = append(attrs, "found", result.HTMLElement.Content != nil)
	}
	log.Info("observation stored", attrs...)

	if event, fired := r.triggers.Evaluate(resource.Trigger, resource, prev, result); fired {
		r.publishNotification(resource, result, event, log)
	}
}

func (r *Runner) publishNotification(
	resource domain.Resource,
	observation domain.ObservationToSave,
	event trigger.Event,
	log *slog.Logger,
) {
	if r.publisher == nil {
		log.Debug("notification trigger fired but notifications are disabled",
			"trigger", resource.Trigger)
		return
	}
	if resource.UserEmail == "" {
		log.Warn("notification trigger fired but user email is empty",
			"trigger", resource.Trigger,
			"user_id", resource.UserID)
		return
	}

	details := make([]notifications.Detail, 0, len(event.Details))
	for _, detail := range event.Details {
		details = append(details, notifications.Detail{
			Label: detail.Label,
			Value: detail.Value,
		})
	}

	message := notifications.Message{
		EventID:            uuid.NewString(),
		OccurredAt:         observation.OccurredAt,
		TrackedResourceID:  resource.ID,
		UserID:             resource.UserID,
		TemplateID:         resource.TemplateID,
		TemplateName:       resource.TemplateName,
		Trigger:            resource.Trigger,
		TriggerDescription: resource.TriggerDescription,
		ResourceURL:        resource.TargetURL(),
		RecipientEmail:     resource.UserEmail,
		ObservationID:      observation.ID,
		Summary:            event.Summary,
		Details:            details,
	}

	ctx, cancel := context.WithTimeout(context.Background(), r.cfg.SaveTimeout)
	defer cancel()
	if err := r.publisher.Publish(ctx, message); err != nil {
		log.Error("publish notification",
			"error", err,
			"trigger", resource.Trigger,
			"event_id", message.EventID,
		)
		return
	}

	log.Info("notification published",
		"trigger", resource.Trigger,
		"event_id", message.EventID,
		"recipient", resource.UserEmail,
	)
}

func (r *Runner) fail(resource domain.Resource, cause error, log *slog.Logger) {
	next := r.failureNextRun(resource, cause)

	ctx, cancel := context.WithTimeout(context.Background(), r.cfg.SaveTimeout)
	defer cancel()

	ok, err := r.store.Fail(ctx, resource.ID, r.instanceID, next)
	if err != nil {
		log.Error("release failed resource", "error", err)
		return
	}
	if !ok {
		log.Warn("failed to release resource, lease is gone")
		return
	}

	log.Warn("observation failed",
		"error", cause,
		"consecutive_failures", resource.ConsecutiveFailures+1,
		"next_run_at", next,
	)
}

func (r *Runner) requeue(resource domain.Resource, delay time.Duration, log *slog.Logger) {
	if delay < time.Second {
		delay = time.Second
	}
	next := time.Now().UTC().Add(delay)

	ctx, cancel := context.WithTimeout(context.Background(), r.cfg.SaveTimeout)
	defer cancel()

	ok, err := r.store.Requeue(ctx, resource.ID, r.instanceID, next)
	if err != nil {
		log.Error("requeue resource", "error", err)
		return
	}
	if !ok {
		log.Warn("failed to requeue resource, lease is gone")
		return
	}

	log.Debug("resource requeued", "next_run_at", next)
}

func (r *Runner) failureNextRun(resource domain.Resource, cause error) time.Time {
	now := time.Now().UTC()
	nextCron, err := schedule.NextWithJitter(resource.CronExpression, now, resource.ID, r.cfg.MaxJitter)
	if err != nil || nextCron.IsZero() {
		nextCron = now.Add(time.Hour)
	}

	var permanent *observer.PermanentError
	if errors.As(cause, &permanent) {
		return nextCron
	}

	var httpErr *fetch.HTTPError
	if errors.As(cause, &httpErr) && !httpErr.Retryable() {
		return nextCron
	}

	var tooLarge *fetch.TooLargeError
	if errors.As(cause, &tooLarge) {
		return nextCron
	}

	delay := schedule.Backoff(resource.ConsecutiveFailures+1, r.cfg.BackoffBase, r.cfg.BackoffMax)
	if errors.As(cause, &httpErr) && httpErr.RetryAfter > delay {
		delay = httpErr.RetryAfter
	}

	next := now.Add(delay)
	if next.Before(now) {
		next = now.Add(time.Second)
	}
	return next
}

func (r *Runner) heartbeat(ctx context.Context, resourceID string, cancel context.CancelFunc, log *slog.Logger) {
	interval := r.cfg.LeaseDuration / 3
	if interval < 5*time.Second {
		interval = 5 * time.Second
	}

	ticker := time.NewTicker(interval)
	defer ticker.Stop()

	for {
		select {
		case <-ctx.Done():
			return
		case <-ticker.C:
			dbCtx, dbCancel := context.WithTimeout(context.Background(), 5*time.Second)
			ok, err := r.store.ExtendLease(dbCtx, resourceID, r.instanceID, r.cfg.LeaseDuration)
			dbCancel()
			if err != nil {
				log.Warn("extend lease", "error", err)
				continue
			}
			if !ok {
				log.Warn("lease lost while observing, cancelling task")
				cancel()
				return
			}
		}
	}
}

func (r *Runner) discardStoredObject(result domain.ObservationToSave) {
	if !result.StoredNewObject || result.FileSnapshot == nil ||
		result.FileSnapshot.ObjectKey == nil || r.storage == nil {
		return
	}
	ctx, cancel := context.WithTimeout(context.Background(), 10*time.Second)
	defer cancel()
	if err := r.storage.Delete(ctx, *result.FileSnapshot.ObjectKey); err != nil {
		r.log.Warn("delete orphan snapshot", "object_key", *result.FileSnapshot.ObjectKey, "error", err)
	}
}

func (r *Runner) notify() {
	select {
	case r.wake <- struct{}{}:
	default:
	}
}
