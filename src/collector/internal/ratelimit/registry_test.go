package ratelimit

import (
	"context"
	"testing"
	"time"
)

func TestAcquireReleases(t *testing.T) {
	r := New(10, 5, 2, time.Second)

	release, err := r.Acquire(context.Background(), "example.com")
	if err != nil {
		t.Fatalf("Acquire error: %v", err)
	}
	release()
}

func TestAcquireImmediateAfterRelease(t *testing.T) {
	r := New(100, 100, 1, time.Second)

	release, err := r.Acquire(context.Background(), "example.com")
	if err != nil {
		t.Fatalf("Acquire error: %v", err)
	}
	release()

	// Slot must be free again.
	if _, err := r.Acquire(context.Background(), "example.com"); err != nil {
		t.Fatalf("second acquire after release: %v", err)
	}
}

func TestPerHostConcurrencyLimit(t *testing.T) {
	// concurrency limit = 1.
	r := New(100, 100, 1, time.Second)

	release, err := r.Acquire(context.Background(), "example.com")
	if err != nil {
		t.Fatalf("Acquire error: %v", err)
	}
	defer release()

	// Second acquire for the same host with concurrency 1 must be throttled,
	// not block, because maxWait is a full second but the slot is simply busy.
	_, err = r.Acquire(context.Background(), "example.com")
	var throttled *ThrottledError
	if err == nil {
		t.Fatal("expected throttled error for busy host")
	}
	if !asThrottled(err, &throttled) {
		t.Fatalf("expected ThrottledError, got %T: %v", err, err)
	}
}

func TestDifferentHostsIndependent(t *testing.T) {
	r := New(100, 100, 1, time.Second)

	release, err := r.Acquire(context.Background(), "a.com")
	if err != nil {
		t.Fatalf("Acquire a.com error: %v", err)
	}
	defer release()

	// A different host must be able to acquire even though a.com is saturated.
	if _, err := r.Acquire(context.Background(), "b.com"); err != nil {
		t.Fatalf("Acquire b.com should not be blocked by a.com: %v", err)
	}
}

func TestTokenBucketThrottleWhenDelayTooLarge(t *testing.T) {
	// 0.1 RPS, burst 1 => after one consume, the next reservation needs ~10s.
	r := New(0.1, 1, 4, 2*time.Second)

	release, err := r.Acquire(context.Background(), "slow.example")
	if err != nil {
		t.Fatalf("Acquire error: %v", err)
	}
	defer release()

	time.Sleep(50 * time.Millisecond)

	_, err = r.Acquire(context.Background(), "slow.example")
	var throttled *ThrottledError
	if err == nil {
		t.Fatal("expected throttled error when token bucket delay exceeds maxWait")
	}
	if !asThrottled(err, &throttled) {
		t.Fatalf("expected ThrottledError, got %T: %v", err, err)
	}
	if throttled.RetryAfter <= 0 {
		t.Fatalf("expected positive RetryAfter, got %v", throttled.RetryAfter)
	}
}

func TestContextCancellation(t *testing.T) {
	r := New(100, 100, 4, 100*time.Millisecond)

	ctx, cancel := context.WithCancel(context.Background())
	cancel()

	_, err := r.Acquire(ctx, "example.com")
	if err == nil {
		t.Fatal("expected error when context is already cancelled")
	}
}

func TestAcquirePaysSmallDelay(t *testing.T) {
	// 100 RPS with burst 1: a second immediate reservation only needs 10ms.
	r := New(100, 1, 4, time.Second)

	release, err := r.Acquire(context.Background(), "example.com")
	if err != nil {
		t.Fatalf("Acquire error: %v", err)
	}
	defer release()

	start := time.Now()
	release2, err := r.Acquire(context.Background(), "example.com")
	if err != nil {
		t.Fatalf("Acquire should pay a small delay within maxWait: %v", err)
	}
	release2()
	if d := time.Since(start); d < 5*time.Millisecond {
		t.Fatalf("expected a short wait to respect the token bucket, got %v", d)
	}
}

func asThrottled(err error, target **ThrottledError) bool {
	if err == nil {
		return false
	}
	if t, ok := err.(*ThrottledError); ok {
		*target = t
		return true
	}
	return false
}
