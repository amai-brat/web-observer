// Command target is a deterministic HTTP origin used by collector load tests.
package main

import (
	"crypto/sha256"
	"encoding/hex"
	"fmt"
	"log"
	"math/rand"
	"net/http"
	"os"
	"strconv"
	"strings"
	"sync/atomic"
	"time"
)

type config struct {
	addr           string
	latency        time.Duration
	jitter         time.Duration
	bodyBytes      int
	changeInterval time.Duration
}

var requestCounter atomic.Uint64

func main() {
	cfg := config{
		addr:           envString("TARGET_ADDR", ":8080"),
		latency:        envDuration("TARGET_LATENCY", 50*time.Millisecond),
		jitter:         envDuration("TARGET_JITTER", 0),
		bodyBytes:      envInt("TARGET_BODY_BYTES", 1024),
		changeInterval: envDuration("TARGET_CHANGE_INTERVAL", 0),
	}
	if cfg.bodyBytes < 1 {
		log.Fatalf("TARGET_BODY_BYTES must be at least 1")
	}

	mux := http.NewServeMux()
	mux.HandleFunc("/healthz", func(w http.ResponseWriter, _ *http.Request) {
		w.WriteHeader(http.StatusOK)
		_, _ = w.Write([]byte("ok\n"))
	})
	mux.HandleFunc("/file/", func(w http.ResponseWriter, r *http.Request) {
		if r.Method != http.MethodGet {
			http.Error(w, "method not allowed", http.StatusMethodNotAllowed)
			return
		}

		id := strings.TrimPrefix(r.URL.Path, "/file/")
		if id == "" || strings.Contains(id, "/") {
			http.Error(w, "missing file id", http.StatusBadRequest)
			return
		}

		if delay := cfg.delay(id); delay > 0 {
			timer := time.NewTimer(delay)
			defer timer.Stop()
			select {
			case <-timer.C:
			case <-r.Context().Done():
				return
			}
		}

		version := currentVersion(cfg.changeInterval)
		body := buildBody(id, version, cfg.bodyBytes)
		etag := buildETag(body)

		w.Header().Set("Content-Type", "application/octet-stream")
		w.Header().Set("ETag", etag)
		w.Header().Set("Content-Length", strconv.Itoa(len(body)))

		if matchesETag(r.Header.Get("If-None-Match"), etag) {
			w.WriteHeader(http.StatusNotModified)
			return
		}
		w.WriteHeader(http.StatusOK)
		if r.Method != http.MethodHead {
			_, _ = w.Write(body)
		}
	})

	srv := &http.Server{
		Addr:              cfg.addr,
		Handler:           mux,
		ReadHeaderTimeout: 5 * time.Second,
		IdleTimeout:       90 * time.Second,
	}
	log.Printf("load-test target listening on %s latency=%s jitter=%s body=%d change=%s",
		cfg.addr, cfg.latency, cfg.jitter, cfg.bodyBytes, cfg.changeInterval)
	if err := srv.ListenAndServe(); err != nil && err != http.ErrServerClosed {
		log.Fatal(err)
	}
}

func (c config) delay(id string) time.Duration {
	if c.latency == 0 && c.jitter == 0 {
		return 0
	}
	delay := c.latency
	if c.jitter > 0 {
		// Deterministic-enough per-request jitter without shared random state.
		n := requestCounter.Add(1)
		seed := int64(hashString(fmt.Sprintf("%s:%d", id, n)))
		r := rand.New(rand.NewSource(seed))
		delay += time.Duration(r.Int63n(int64(c.jitter)))
	}
	return delay
}

func currentVersion(interval time.Duration) int64 {
	if interval <= 0 {
		return 0
	}
	return time.Now().UnixNano() / int64(interval)
}

func buildBody(id string, version int64, size int) []byte {
	if size < 1 {
		size = 1
	}
	body := make([]byte, size)
	seed := []byte(fmt.Sprintf("webobserver-load-test:%s:v%d:", id, version))
	copy(body, seed)
	for i := len(seed); i < size; i++ {
		body[i] = seed[(i-len(seed))%len(seed)]
	}
	return body
}

func buildETag(body []byte) string {
	sum := sha256.Sum256(body)
	return `"` + hex.EncodeToString(sum[:8]) + `"`
}

func matchesETag(value, etag string) bool {
	for _, candidate := range strings.Split(value, ",") {
		if strings.TrimSpace(candidate) == etag || strings.TrimSpace(candidate) == "*" {
			return true
		}
	}
	return false
}

func hashString(value string) uint64 {
	var h uint64 = 14695981039346656037
	for i := 0; i < len(value); i++ {
		h ^= uint64(value[i])
		h *= 1099511628211
	}
	return h
}

func envString(name, def string) string {
	if v := strings.TrimSpace(os.Getenv(name)); v != "" {
		return v
	}
	return def
}

func envDuration(name string, def time.Duration) time.Duration {
	raw := strings.TrimSpace(os.Getenv(name))
	if raw == "" {
		return def
	}
	parsed, err := time.ParseDuration(raw)
	if err != nil {
		log.Fatalf("invalid %s=%q: %v", name, raw, err)
	}
	return parsed
}

func envInt(name string, def int) int {
	raw := strings.TrimSpace(os.Getenv(name))
	if raw == "" {
		return def
	}
	parsed, err := strconv.Atoi(raw)
	if err != nil {
		log.Fatalf("invalid %s=%q: %v", name, raw, err)
	}
	return parsed
}
