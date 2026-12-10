package fetch

import (
	"net/http"
	"net/netip"
	"testing"
	"time"
)

func TestValidateURL(t *testing.T) {
	valid := []string{
		"https://example.com/file.bin",
		"http://example.com",
		"https://sub.example.com:8443/path?q=1",
	}
	for _, raw := range valid {
		if _, err := ValidateURL(raw); err != nil {
			t.Fatalf("ValidateURL(%q) error: %v", raw, err)
		}
	}

	invalid := []string{
		"ftp://example.com/file",
		"file:///etc/passwd",
		"//example.com",
		"",
		"example.com/no-scheme",
		"http://",
	}
	for _, raw := range invalid {
		if _, err := ValidateURL(raw); err == nil {
			t.Fatalf("ValidateURL(%q) expected error", raw)
		}
	}
}

func TestParseRetryAfterSeconds(t *testing.T) {
	now := time.Date(2026, 1, 1, 12, 0, 0, 0, time.UTC)
	if got := ParseRetryAfter("42", now); got != 42*time.Second {
		t.Fatalf("ParseRetryAfter(42) = %v, want 42s", got)
	}
}

func TestParseRetryAfterHTTPDate(t *testing.T) {
	now := time.Date(2026, 1, 1, 12, 0, 0, 0, time.UTC)
	future := now.Add(90 * time.Second)
	// Retry-After HTTP dates are expressed in GMT (http.ParseTime uses GMT zone).
	if got := ParseRetryAfter(future.UTC().Format(http.TimeFormat), now); got != 90*time.Second {
		t.Fatalf("ParseRetryAfter(http-date) = %v, want 90s", got)
	}
}

func TestParseRetryAfterEmpty(t *testing.T) {
	if got := ParseRetryAfter("", time.Now()); got != 0 {
		t.Fatalf("ParseRetryAfter('') = %v, want 0", got)
	}
}

func TestParseRetryAfterInvalid(t *testing.T) {
	if got := ParseRetryAfter("garbage", time.Now()); got != 0 {
		t.Fatalf("ParseRetryAfter(garbage) = %v, want 0", got)
	}
}

func TestParseRetryAfterPastDate(t *testing.T) {
	now := time.Date(2026, 1, 1, 12, 0, 0, 0, time.UTC)
	past := now.Add(-time.Minute)
	if got := ParseRetryAfter(past.UTC().Format(http.TimeFormat), now); got != 0 {
		t.Fatalf("ParseRetryAfter(past) = %v, want 0", got)
	}
}

func TestHTTPErrorRetryable(t *testing.T) {
	retryable := []int{408, 425, 429, 500, 502, 503, 504}
	for _, code := range retryable {
		if !(&HTTPError{StatusCode: code}).Retryable() {
			t.Fatalf("status %d should be retryable", code)
		}
	}

	nonRetryable := []int{200, 301, 400, 401, 403, 404, 410, 422, 501}
	for _, code := range nonRetryable {
		if (&HTTPError{StatusCode: code}).Retryable() {
			t.Fatalf("status %d should not be retryable", code)
		}
	}
}

func TestIsBlockedAddr(t *testing.T) {
	blocked := []string{
		"127.0.0.1",
		"10.0.0.5",
		"192.168.1.1",
		"169.254.169.254", // cloud metadata
		"172.16.0.1",
		"0.0.0.0",
		"::1",
		"fe80::1",
		"fc00::1",
	}
	for _, addr := range blocked {
		if !isBlockedAddr(mustAddr(addr)) {
			t.Fatalf("%s should be blocked", addr)
		}
	}

	allowed := []string{
		"8.8.8.8",
		"1.1.1.1",
		"93.184.216.34",
		"2606:4700:4700::1111",
	}
	for _, addr := range allowed {
		if isBlockedAddr(mustAddr(addr)) {
			t.Fatalf("%s should be allowed", addr)
		}
	}
}

func TestTooLargeError(t *testing.T) {
	err := &TooLargeError{Limit: 100}
	if err.Error() == "" {
		t.Fatal("TooLargeError should have a non-empty message")
	}
}

func mustAddr(s string) netip.Addr {
	a, err := netip.ParseAddr(s)
	if err != nil {
		panic(err)
	}
	return a
}
