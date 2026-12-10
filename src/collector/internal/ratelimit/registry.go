// Package ratelimit implements per-host rate limiting without head-of-line blocking.
package ratelimit

import (
	"context"
	"fmt"
	"sync"
	"time"

	"golang.org/x/time/rate"
)

// ThrottledError instructs the caller to release the resource and try again later.
type ThrottledError struct {
	Host       string
	RetryAfter time.Duration
}

func (e *ThrottledError) Error() string {
	return fmt.Sprintf("host %s is throttled, retry after %s", e.Host, e.RetryAfter)
}

type hostState struct {
	limiter  *rate.Limiter
	slots    chan struct{}
	lastUsed time.Time
}

// Registry keeps one token bucket and one concurrency limit per host.
type Registry struct {
	mu      sync.Mutex
	hosts   map[string]*hostState
	rps     rate.Limit
	burst   int
	maxConc int
	maxWait time.Duration

	idleTTL    time.Duration
	lastSweep  time.Time
	sweepEvery time.Duration
}

// New creates a per-host limiter registry.
func New(rps float64, burst, maxConcurrency int, maxWait time.Duration) *Registry {
	if maxConcurrency < 1 {
		maxConcurrency = 1
	}
	return &Registry{
		hosts:      make(map[string]*hostState),
		rps:        rate.Limit(rps),
		burst:      burst,
		maxConc:    maxConcurrency,
		maxWait:    maxWait,
		idleTTL:    10 * time.Minute,
		sweepEvery: 5 * time.Minute,
	}
}

// Acquire reserves a request slot for host. It never sleeps longer than maxWait:
// if the host is busy or its token bucket would delay the request too much, it
// returns *ThrottledError so the caller can requeue the resource in PostgreSQL
// and immediately free the worker for other hosts.
func (r *Registry) Acquire(ctx context.Context, host string) (release func(), err error) {
	if err := ctx.Err(); err != nil {
		return nil, err
	}

	state := r.state(host)

	select {
	case state.slots <- struct{}{}:
	case <-ctx.Done():
		return nil, ctx.Err()
	default:
		return nil, &ThrottledError{Host: host, RetryAfter: time.Second}
	}

	released := false
	releaseSlot := func() {
		if released {
			return
		}
		released = true
		<-state.slots
	}

	reservation := state.limiter.Reserve()
	if !reservation.OK() {
		releaseSlot()
		return nil, &ThrottledError{Host: host, RetryAfter: time.Second}
	}

	delay := reservation.Delay()
	if delay > r.maxWait {
		reservation.Cancel()
		releaseSlot()
		return nil, &ThrottledError{Host: host, RetryAfter: maxDuration(delay, time.Second)}
	}

	if delay > 0 {
		timer := time.NewTimer(delay)
		defer timer.Stop()

		select {
		case <-timer.C:
		case <-ctx.Done():
			reservation.Cancel()
			releaseSlot()
			return nil, ctx.Err()
		}
	}

	return releaseSlot, nil
}

func (r *Registry) state(host string) *hostState {
	r.mu.Lock()
	defer r.mu.Unlock()

	now := time.Now()
	if now.Sub(r.lastSweep) >= r.sweepEvery {
		r.sweepLocked(now)
		r.lastSweep = now
	}

	if state, ok := r.hosts[host]; ok {
		state.lastUsed = now
		return state
	}

	state := &hostState{
		limiter:  rate.NewLimiter(r.rps, r.burst),
		slots:    make(chan struct{}, r.maxConc),
		lastUsed: now,
	}
	r.hosts[host] = state
	return state
}

func (r *Registry) sweepLocked(now time.Time) {
	for host, state := range r.hosts {
		if len(state.slots) == 0 && now.Sub(state.lastUsed) > r.idleTTL {
			delete(r.hosts, host)
		}
	}
}

func maxDuration(a, b time.Duration) time.Duration {
	if a > b {
		return a
	}
	return b
}
