// Command collector observes tracked resources on a cron schedule.
package main

import (
	"context"
	"fmt"
	"log/slog"
	"os"
	"os/signal"
	"syscall"

	"google.golang.org/api/option"
	youtubeapi "google.golang.org/api/youtube/v3"

	"webobserver/collector/internal/config"
	"webobserver/collector/internal/fetch"
	"webobserver/collector/internal/notifications"
	"webobserver/collector/internal/observer"
	"webobserver/collector/internal/observer/file"
	"webobserver/collector/internal/observer/htmlelement"
	youtubeobserver "webobserver/collector/internal/observer/youtube"
	"webobserver/collector/internal/pipeline"
	"webobserver/collector/internal/ratelimit"
	"webobserver/collector/internal/storage"
	"webobserver/collector/internal/store"
	"webobserver/collector/internal/trigger"
)

func main() {
	if err := run(); err != nil {
		slog.Error("collector stopped with error", "error", err)
		os.Exit(1)
	}
}

func run() error {
	cfg, err := config.Load()
	if err != nil {
		return err
	}

	log := slog.New(slog.NewJSONHandler(os.Stdout, &slog.HandlerOptions{Level: cfg.LogLevel}))
	slog.SetDefault(log)

	ctx, stop := signal.NotifyContext(context.Background(), syscall.SIGINT, syscall.SIGTERM)
	defer stop()

	maxConns := int32(cfg.Workers + 4)
	if maxConns < 4 {
		maxConns = 4
	}
	st, err := store.New(ctx, cfg.DatabaseURL, maxConns)
	if err != nil {
		return fmt.Errorf("open store: %w", err)
	}
	defer st.Close()

	objectStorage, err := storage.NewS3(ctx, cfg.S3)
	if err != nil {
		return fmt.Errorf("create S3 storage: %w", err)
	}

	if cfg.AllowPrivateAddresses {
		log.Warn("SSRF private-address protection is disabled; use only for local load testing")
	}
	httpClient, err := fetch.NewWithOptions(cfg.MaxRedirects, cfg.UserAgent, fetch.Options{
		AllowPrivate: cfg.AllowPrivateAddresses,
	})
	if err != nil {
		return fmt.Errorf("create HTTP client: %w", err)
	}

	registry := observer.NewRegistry(log)
	registry.Register(file.New(httpClient, objectStorage, cfg.MaxBodyBytes))
	registry.Register(htmlelement.New(httpClient, cfg.MaxHTMLBytes))

	if cfg.YouTubeAPIKey == "" {
		log.Warn("YOUTUBE_API_KEY is not set; youtube_playlist resources will not be observed")
	} else {
		youtubeService, err := youtubeapi.NewService(ctx, option.WithAPIKey(cfg.YouTubeAPIKey))
		if err != nil {
			return fmt.Errorf("create YouTube client: %w", err)
		}
		registry.Register(youtubeobserver.New(youtubeService, st))
	}

	limiter := ratelimit.New(cfg.PerHostRPS, cfg.PerHostBurst, cfg.PerHostConcurrency, cfg.MaxLimiterDelay)
	triggers := trigger.RegisterDefault(log)
	publisher := notifications.NewPublisher(cfg.Notifications, log)
	if publisher != nil {
		defer func() {
			if err := publisher.Close(); err != nil {
				log.Warn("close notification publisher", "error", err)
			}
		}()
	} else {
		log.Info("email notifications are disabled")
	}

	runner := pipeline.New(cfg, st, registry, triggers, publisher, limiter, objectStorage, log)
	return runner.Run(ctx)
}
