// Package observer defines the template plug-in contract and its registry.
package observer

import (
	"context"
	"fmt"
	"log/slog"
	"sort"
	"sync"

	"webobserver/collector/internal/domain"
)

// Observer implements observation logic for one tracked resource discriminator.
type Observer interface {
	// Discriminator returns the value stored in tracked_resources.discriminator.
	Discriminator() string
	// Host returns the rate-limit key (typically the target host).
	Host(res domain.Resource) (string, error)
	// Observe performs one observation. prev is nil when there is no previous observation.
	Observe(ctx context.Context, res domain.Resource, prev *domain.PreviousObservation) (domain.ObservationToSave, error)
}

// PermanentError marks an error that should not be retried with exponential backoff.
type PermanentError struct {
	Err error
}

func (e *PermanentError) Error() string { return e.Err.Error() }
func (e *PermanentError) Unwrap() error { return e.Err }

// Permanent wraps err so the scheduler falls back to the next cron occurrence instead of backoff.
func Permanent(err error) error {
	if err == nil {
		return nil
	}
	return &PermanentError{Err: err}
}

// Registry maps template discriminators to observers.
type Registry struct {
	mu        sync.RWMutex
	observers map[string]Observer
	log       *slog.Logger
}

// NewRegistry creates an empty observer registry.
func NewRegistry(log *slog.Logger) *Registry {
	return &Registry{
		observers: make(map[string]Observer),
		log:       log,
	}
}

// Register adds an observer. Duplicate registrations replace the previous one and are logged.
func (r *Registry) Register(o Observer) {
	r.mu.Lock()
	defer r.mu.Unlock()

	name := o.Discriminator()
	if _, exists := r.observers[name]; exists {
		r.log.Warn("observer replaced", "discriminator", name)
	}
	r.observers[name] = o
	r.log.Info("observer registered", "discriminator", name)
}

// Get returns the observer for a discriminator.
func (r *Registry) Get(discriminator string) (Observer, bool) {
	r.mu.RLock()
	defer r.mu.RUnlock()

	o, ok := r.observers[discriminator]
	return o, ok
}

// Names returns the registered discriminators, sorted for deterministic logging.
func (r *Registry) Names() []string {
	r.mu.RLock()
	defer r.mu.RUnlock()

	names := make([]string, 0, len(r.observers))
	for name := range r.observers {
		names = append(names, name)
	}
	sort.Strings(names)
	return names
}

// UnsupportedError is returned when no observer is registered for a discriminator.
type UnsupportedError struct {
	Discriminator string
}

func (e *UnsupportedError) Error() string {
	return fmt.Sprintf("no observer registered for discriminator %q", e.Discriminator)
}
