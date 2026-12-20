package trigger

import (
	"strings"
	"testing"

	"webobserver/collector/internal/domain"
)

func TestRegistry_UnknownTriggerDoesNotFire(t *testing.T) {
	registry := RegisterDefault(nil)

	if _, fired := registry.Evaluate("unknown", domain.Resource{}, nil, domain.ObservationToSave{}); fired {
		t.Fatal("unknown trigger must not fire")
	}
}

func TestFileSHA256ChangedStrategy(t *testing.T) {
	registry := RegisterDefault(nil)
	resource := domain.Resource{Trigger: FileSHA256Changed}

	tests := []struct {
		name     string
		previous *domain.PreviousObservation
		obs      domain.ObservationToSave
		want     bool
	}{
		{
			name: "first observation",
			obs: domain.ObservationToSave{
				FileSnapshot: &domain.FileSnapshotRecord{Sha256Sum: "new"},
			},
			want: false,
		},
		{
			name: "same hash",
			previous: &domain.PreviousObservation{
				File: &domain.FileSnapshotRecord{Sha256Sum: "same"},
			},
			obs: domain.ObservationToSave{
				FileSnapshot: &domain.FileSnapshotRecord{Sha256Sum: "same"},
			},
			want: false,
		},
		{
			name: "changed hash",
			previous: &domain.PreviousObservation{
				File: &domain.FileSnapshotRecord{Sha256Sum: "old"},
			},
			obs: domain.ObservationToSave{
				FileSnapshot: &domain.FileSnapshotRecord{Sha256Sum: "new", Length: 42},
			},
			want: true,
		},
	}

	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			event, fired := registry.Evaluate(resource.Trigger, resource, tt.previous, tt.obs)
			if fired != tt.want {
				t.Fatalf("fired = %v, want %v", fired, tt.want)
			}
			if fired && len(event.Details) == 0 {
				t.Fatal("fired event must contain details")
			}
		})
	}
}

func TestYoutubeVideoUnavailableStrategy(t *testing.T) {
	registry := RegisterDefault(nil)
	resource := domain.Resource{Trigger: YoutubeVideoUnavailable}

	availableChange := domain.ObservationToSave{
		Diff: &domain.DiffRecord{
			Payload: domain.PlaylistDiffPayload{
				Type:        "youtube_playlist",
				Unavailable: nil,
			},
		},
	}
	if _, fired := registry.Evaluate(resource.Trigger, resource, nil, availableChange); fired {
		t.Fatal("playlist diff without unavailable videos must not fire")
	}

	unavailableChange := domain.ObservationToSave{
		Diff: &domain.DiffRecord{
			Payload: domain.PlaylistDiffPayload{
				Type: "youtube_playlist",
				Unavailable: []domain.PlaylistUnavailableChange{
					{
						Current: domain.VideoStateRecord{
							VideoID: "abc123",
							Title:   "Removed video",
							Status:  "private",
						},
					},
				},
			},
		},
	}

	event, fired := registry.Evaluate(resource.Trigger, resource, nil, unavailableChange)
	if !fired {
		t.Fatal("newly unavailable video must fire the trigger")
	}
	if !strings.Contains(event.Summary, "1") {
		t.Fatalf("summary = %q, want unavailable count", event.Summary)
	}
	if len(event.Details) == 0 || !strings.Contains(event.Details[0].Value, "abc123") {
		t.Fatalf("details = %#v, want unavailable video id", event.Details)
	}
}

func TestHTMLElementValueChangedStrategy(t *testing.T) {
	registry := RegisterDefault(nil)
	resource := domain.Resource{Trigger: HTMLElementValueChanged}

	markupOnlyChange := domain.ObservationToSave{
		Diff: &domain.DiffRecord{
			Payload: domain.HTMLElementDiffPayload{
				Type:        "html_element",
				TextChanged: false,
				Previous:    &domain.HTMLElementContent{TextContent: "same"},
				Current:     &domain.HTMLElementContent{TextContent: "same"},
			},
		},
	}
	if _, fired := registry.Evaluate(resource.Trigger, resource, nil, markupOnlyChange); fired {
		t.Fatal("markup-only change must not fire value trigger")
	}

	valueChange := domain.ObservationToSave{
		Diff: &domain.DiffRecord{
			Payload: domain.HTMLElementDiffPayload{
				Type:        "html_element",
				TextChanged: true,
				Previous:    &domain.HTMLElementContent{TextContent: "old value"},
				Current:     &domain.HTMLElementContent{TextContent: "new value"},
			},
		},
	}

	event, fired := registry.Evaluate(resource.Trigger, resource, nil, valueChange)
	if !fired {
		t.Fatal("changed element value must fire the trigger")
	}
	if len(event.Details) != 2 {
		t.Fatalf("details count = %d, want 2", len(event.Details))
	}
}
