// Package config loads collector configuration from environment variables.
package config

import (
	"fmt"
	"log/slog"
	"os"
	"strconv"
	"strings"
	"time"

	"github.com/google/uuid"
)

// S3Config contains the RustFS/S3 settings required for snapshot storage.
type S3Config struct {
	Endpoint       string
	Region         string
	AccessKey      string
	SecretKey      string
	Bucket         string
	ForcePathStyle bool
}

// RabbitMQConfig contains the notification queue settings.
type RabbitMQConfig struct {
	Enabled    bool
	URL        string
	Exchange   string
	Queue      string
	RoutingKey string
}

// Config contains all runtime settings of the collector.
type Config struct {
	DatabaseURL  string
	InstanceID   string
	Workers      int
	ClaimBatch   int
	PollInterval time.Duration

	LeaseDuration      time.Duration
	ObservationTimeout time.Duration
	SaveTimeout        time.Duration
	ShutdownTimeout    time.Duration

	MaxBodyBytes int64
	MaxHTMLBytes int64
	MaxRedirects int
	UserAgent    string
	MaxJitter    time.Duration

	AllowPrivateAddresses bool

	BackoffBase time.Duration
	BackoffMax  time.Duration

	PerHostRPS         float64
	PerHostBurst       int
	PerHostConcurrency int
	MaxLimiterDelay    time.Duration

	YouTubeAPIKey string

	Notifications RabbitMQConfig
	S3            S3Config
	LogLevel      slog.Level
}

// Load reads configuration from the environment, applying safe defaults.
func Load() (Config, error) {
	host, _ := os.Hostname()

	cfg := Config{
		DatabaseURL:  envString("COLLECTOR_DATABASE_URL", "postgres://appuser:app_password@localhost:5440/appuser?sslmode=disable"),
		InstanceID:   envString("COLLECTOR_INSTANCE_ID", fmt.Sprintf("%s-%d-%s", host, os.Getpid(), uuid.NewString()[:8])),
		Workers:      envInt("COLLECTOR_WORKERS", 8),
		ClaimBatch:   envInt("COLLECTOR_CLAIM_BATCH", 32),
		PollInterval: envDuration("COLLECTOR_POLL_INTERVAL", 2*time.Second),

		LeaseDuration:      envDuration("COLLECTOR_LEASE_DURATION", 5*time.Minute),
		ObservationTimeout: envDuration("COLLECTOR_OBSERVATION_TIMEOUT", 5*time.Minute),
		SaveTimeout:        envDuration("COLLECTOR_SAVE_TIMEOUT", 30*time.Second),
		ShutdownTimeout:    envDuration("COLLECTOR_SHUTDOWN_TIMEOUT", 30*time.Second),

		MaxBodyBytes: envInt64("COLLECTOR_MAX_BODY_BYTES", 512<<20),
		MaxHTMLBytes: envInt64("COLLECTOR_MAX_HTML_BYTES", 10<<20),
		MaxRedirects: envInt("COLLECTOR_MAX_REDIRECTS", 5),
		UserAgent:    envString("COLLECTOR_USER_AGENT", "WebObserver-Collector/1.0"),
		MaxJitter:    envDuration("COLLECTOR_MAX_JITTER", 15*time.Second),

		AllowPrivateAddresses: envBool("COLLECTOR_ALLOW_PRIVATE_ADDRESSES", false),

		BackoffBase: envDuration("COLLECTOR_BACKOFF_BASE", 30*time.Second),
		BackoffMax:  envDuration("COLLECTOR_BACKOFF_MAX", time.Hour),

		PerHostRPS:         envFloat("COLLECTOR_PER_HOST_RPS", 1),
		PerHostBurst:       envInt("COLLECTOR_PER_HOST_BURST", 2),
		PerHostConcurrency: envInt("COLLECTOR_PER_HOST_CONCURRENCY", 2),
		MaxLimiterDelay:    envDuration("COLLECTOR_MAX_LIMITER_DELAY", 2*time.Second),

		YouTubeAPIKey: envString("COLLECTOR_YOUTUBE_API_KEY", envString("YOUTUBE_API_KEY", "")),

		Notifications: RabbitMQConfig{
			Enabled:    envBool("COLLECTOR_NOTIFICATIONS_ENABLED", true),
			URL:        envString("COLLECTOR_RABBITMQ_URL", "amqp://webobserver:webobserver@localhost:5672/"),
			Exchange:   envString("COLLECTOR_RABBITMQ_EXCHANGE", "web-observer.notifications"),
			Queue:      envString("COLLECTOR_RABBITMQ_QUEUE", "web-observer.notifications.email"),
			RoutingKey: envString("COLLECTOR_RABBITMQ_ROUTING_KEY", "email"),
		},

		S3: S3Config{
			Endpoint:       envString("S3_ENDPOINT", "http://localhost:9000"),
			Region:         envString("S3_REGION", "us-east-1"),
			AccessKey:      envString("S3_ACCESS_KEY", "rustfsadmin"),
			SecretKey:      envString("S3_SECRET_KEY", "rustfsadmin"),
			Bucket:         envString("S3_BUCKET", "web-observer"),
			ForcePathStyle: envBool("S3_FORCE_PATH_STYLE", true),
		},
	}

	level, err := parseLevel(envString("COLLECTOR_LOG_LEVEL", "info"))
	if err != nil {
		return Config{}, err
	}
	cfg.LogLevel = level

	if cfg.Workers < 1 {
		return Config{}, fmt.Errorf("COLLECTOR_WORKERS must be at least 1")
	}
	if cfg.ClaimBatch < 1 {
		return Config{}, fmt.Errorf("COLLECTOR_CLAIM_BATCH must be at least 1")
	}
	if cfg.PerHostRPS <= 0 {
		return Config{}, fmt.Errorf("COLLECTOR_PER_HOST_RPS must be positive")
	}
	if cfg.PerHostBurst < 1 {
		return Config{}, fmt.Errorf("COLLECTOR_PER_HOST_BURST must be at least 1")
	}
	if cfg.PerHostConcurrency < 1 {
		return Config{}, fmt.Errorf("COLLECTOR_PER_HOST_CONCURRENCY must be at least 1")
	}
	if cfg.MaxBodyBytes < 1 {
		return Config{}, fmt.Errorf("COLLECTOR_MAX_BODY_BYTES must be positive")
	}
	if cfg.Notifications.Enabled {
		if strings.TrimSpace(cfg.Notifications.URL) == "" {
			return Config{}, fmt.Errorf("COLLECTOR_RABBITMQ_URL must not be empty")
		}
		if strings.TrimSpace(cfg.Notifications.Exchange) == "" ||
			strings.TrimSpace(cfg.Notifications.Queue) == "" ||
			strings.TrimSpace(cfg.Notifications.RoutingKey) == "" {
			return Config{}, fmt.Errorf("COLLECTOR_RABBITMQ_EXCHANGE, COLLECTOR_RABBITMQ_QUEUE and COLLECTOR_RABBITMQ_ROUTING_KEY must not be empty")
		}
	}

	return cfg, nil
}

func envString(name, def string) string {
	if v, ok := os.LookupEnv(name); ok && strings.TrimSpace(v) != "" {
		return v
	}
	return def
}

func envInt(name string, def int) int {
	v, ok := os.LookupEnv(name)
	if !ok || strings.TrimSpace(v) == "" {
		return def
	}
	parsed, err := strconv.Atoi(v)
	if err != nil {
		slog.Warn("invalid integer environment variable, using default", "name", name, "value", v, "default", def)
		return def
	}
	return parsed
}

func envInt64(name string, def int64) int64 {
	v, ok := os.LookupEnv(name)
	if !ok || strings.TrimSpace(v) == "" {
		return def
	}
	parsed, err := strconv.ParseInt(v, 10, 64)
	if err != nil {
		slog.Warn("invalid integer environment variable, using default", "name", name, "value", v, "default", def)
		return def
	}
	return parsed
}

func envFloat(name string, def float64) float64 {
	v, ok := os.LookupEnv(name)
	if !ok || strings.TrimSpace(v) == "" {
		return def
	}
	parsed, err := strconv.ParseFloat(v, 64)
	if err != nil {
		slog.Warn("invalid float environment variable, using default", "name", name, "value", v, "default", def)
		return def
	}
	return parsed
}

func envDuration(name string, def time.Duration) time.Duration {
	v, ok := os.LookupEnv(name)
	if !ok || strings.TrimSpace(v) == "" {
		return def
	}
	parsed, err := time.ParseDuration(v)
	if err != nil {
		slog.Warn("invalid duration environment variable, using default", "name", name, "value", v, "default", def)
		return def
	}
	return parsed
}

func envBool(name string, def bool) bool {
	v, ok := os.LookupEnv(name)
	if !ok || strings.TrimSpace(v) == "" {
		return def
	}
	parsed, err := strconv.ParseBool(v)
	if err != nil {
		slog.Warn("invalid boolean environment variable, using default", "name", name, "value", v, "default", def)
		return def
	}
	return parsed
}

func parseLevel(value string) (slog.Level, error) {
	var level slog.Level
	if err := level.UnmarshalText([]byte(strings.ToLower(value))); err != nil {
		return slog.LevelInfo, fmt.Errorf("invalid COLLECTOR_LOG_LEVEL %q: %w", value, err)
	}
	return level, nil
}
