// Package trigger implements template trigger strategies.
package trigger

import (
	"fmt"
	"log/slog"
	"sort"
	"strings"

	"webobserver/collector/internal/domain"
)

// Trigger codes stored in templates.trigger.
const (
	FileSHA256Changed       = "file_sha256_changed"
	YoutubeVideoUnavailable = "youtube_video_unavailable"
	HTMLElementValueChanged = "html_element_value_changed"
)

const maxDetailRunes = 500

// Detail is one labelled trigger detail.
type Detail struct {
	Label string
	Value string
}

// Event describes why a trigger fired.
type Event struct {
	Summary string
	Details []Detail
}

// Strategy evaluates whether an observation fires a template trigger.
type Strategy interface {
	Trigger() string
	Evaluate(resource domain.Resource, previous *domain.PreviousObservation, observation domain.ObservationToSave) (Event, bool)
}

// Registry maps trigger codes to strategies.
type Registry struct {
	strategies map[string]Strategy
}

// NewRegistry creates a registry with the given strategies.
func NewRegistry(strategies ...Strategy) *Registry {
	registry := &Registry{strategies: make(map[string]Strategy, len(strategies))}
	for _, strategy := range strategies {
		registry.strategies[strategy.Trigger()] = strategy
	}
	return registry
}

// Evaluate runs the strategy registered for the template trigger.
func (r *Registry) Evaluate(
	trigger string,
	resource domain.Resource,
	previous *domain.PreviousObservation,
	observation domain.ObservationToSave,
) (Event, bool) {
	if r == nil {
		return Event{}, false
	}
	strategy, ok := r.strategies[strings.TrimSpace(trigger)]
	if !ok {
		return Event{}, false
	}
	return strategy.Evaluate(resource, previous, observation)
}

// Names returns the registered trigger codes in sorted order.
func (r *Registry) Names() []string {
	if r == nil {
		return nil
	}
	names := make([]string, 0, len(r.strategies))
	for name := range r.strategies {
		names = append(names, name)
	}
	sort.Strings(names)
	return names
}

// RegisterDefault registers all built-in trigger strategies.
func RegisterDefault(log *slog.Logger) *Registry {
	registry := NewRegistry(
		FileSHA256ChangedStrategy{},
		YoutubeVideoUnavailableStrategy{},
		HTMLElementValueChangedStrategy{},
	)
	if log != nil {
		log.Info("trigger strategies registered", "triggers", registry.Names())
	}
	return registry
}

// FileSHA256ChangedStrategy fires when the file SHA-256 differs from the previous snapshot.
type FileSHA256ChangedStrategy struct{}

// Trigger implements Strategy.
func (FileSHA256ChangedStrategy) Trigger() string { return FileSHA256Changed }

// Evaluate implements Strategy.
func (FileSHA256ChangedStrategy) Evaluate(
	_ domain.Resource,
	previous *domain.PreviousObservation,
	observation domain.ObservationToSave,
) (Event, bool) {
	if previous == nil || previous.File == nil || observation.FileSnapshot == nil {
		return Event{}, false
	}
	previousSum := strings.TrimSpace(previous.File.Sha256Sum)
	currentSum := strings.TrimSpace(observation.FileSnapshot.Sha256Sum)
	if previousSum == "" || previousSum == currentSum {
		return Event{}, false
	}

	return Event{
		Summary: "Изменился SHA-256 файла",
		Details: []Detail{
			{Label: "SHA-256 было", Value: previousSum},
			{Label: "SHA-256 стало", Value: currentSum},
			{Label: "Размер", Value: fmt.Sprintf("%d байт", observation.FileSnapshot.Length)},
		},
	}, true
}

// YoutubeVideoUnavailableStrategy fires when at least one playlist video became unavailable.
type YoutubeVideoUnavailableStrategy struct{}

// Trigger implements Strategy.
func (YoutubeVideoUnavailableStrategy) Trigger() string { return YoutubeVideoUnavailable }

// Evaluate implements Strategy.
func (YoutubeVideoUnavailableStrategy) Evaluate(
	_ domain.Resource,
	_ *domain.PreviousObservation,
	observation domain.ObservationToSave,
) (Event, bool) {
	payload, ok := playlistDiff(observation)
	if !ok || len(payload.Unavailable) == 0 {
		return Event{}, false
	}

	videos := make([]string, 0, len(payload.Unavailable))
	for _, change := range payload.Unavailable {
		title := strings.TrimSpace(change.Current.Title)
		if title == "" {
			title = change.Current.VideoID
		}
		videos = append(videos, fmt.Sprintf("%s (%s)", title, change.Current.VideoID))
	}

	return Event{
		Summary: fmt.Sprintf("Недоступно роликов: %d", len(payload.Unavailable)),
		Details: []Detail{
			{Label: "Стали недоступны", Value: strings.Join(videos, "; ")},
		},
	}, true
}

// HTMLElementValueChangedStrategy fires when the tracked HTML element value changed.
type HTMLElementValueChangedStrategy struct{}

// Trigger implements Strategy.
func (HTMLElementValueChangedStrategy) Trigger() string { return HTMLElementValueChanged }

// Evaluate implements Strategy.
func (HTMLElementValueChangedStrategy) Evaluate(
	_ domain.Resource,
	_ *domain.PreviousObservation,
	observation domain.ObservationToSave,
) (Event, bool) {
	payload, ok := htmlElementDiff(observation)
	if !ok || !payload.TextChanged {
		return Event{}, false
	}

	return Event{
		Summary: "Изменилось значение элемента HTML",
		Details: []Detail{
			{Label: "Значение было", Value: htmlValuePreview(payload.Previous)},
			{Label: "Значение стало", Value: htmlValuePreview(payload.Current)},
		},
	}, true
}

func playlistDiff(observation domain.ObservationToSave) (domain.PlaylistDiffPayload, bool) {
	if observation.Diff == nil {
		return domain.PlaylistDiffPayload{}, false
	}
	switch payload := observation.Diff.Payload.(type) {
	case domain.PlaylistDiffPayload:
		return payload, true
	case *domain.PlaylistDiffPayload:
		if payload == nil {
			return domain.PlaylistDiffPayload{}, false
		}
		return *payload, true
	default:
		return domain.PlaylistDiffPayload{}, false
	}
}

func htmlElementDiff(observation domain.ObservationToSave) (domain.HTMLElementDiffPayload, bool) {
	if observation.Diff == nil {
		return domain.HTMLElementDiffPayload{}, false
	}
	switch payload := observation.Diff.Payload.(type) {
	case domain.HTMLElementDiffPayload:
		return payload, true
	case *domain.HTMLElementDiffPayload:
		if payload == nil {
			return domain.HTMLElementDiffPayload{}, false
		}
		return *payload, true
	default:
		return domain.HTMLElementDiffPayload{}, false
	}
}

func htmlValuePreview(content *domain.HTMLElementContent) string {
	if content == nil {
		return "элемент не найден"
	}
	return truncate(strings.Join(strings.Fields(content.TextContent), " "))
}

func truncate(value string) string {
	runes := []rune(value)
	if len(runes) <= maxDetailRunes {
		return value
	}
	return string(runes[:maxDetailRunes]) + "…"
}
