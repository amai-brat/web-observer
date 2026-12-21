package htmlelement

import (
	"context"
	"errors"
	"io"
	"net/http"
	"net/http/httptest"
	"strings"
	"testing"
	"time"

	"webobserver/collector/internal/domain"
	"webobserver/collector/internal/fetch"
	"webobserver/collector/internal/observer"
)

const page = `<!DOCTYPE html><html><head><title>Shop</title></head><body>
<div id="item"><span class="price">100 <b>RUB</b></span><span class="price">200</span><a href="/buy">Buy</a></div>
<table><tr><td>cell</td></tr></table>
</body></html>`

func observe(t *testing.T, body, contentType, xpath string, prev *domain.PreviousObservation) (domain.ObservationToSave, error) {
	t.Helper()
	return observeWith(t, 1<<20, xpath, prev, func(w http.ResponseWriter, _ *http.Request) {
		w.Header().Set("Content-Type", contentType)
		_, _ = io.WriteString(w, body)
	})
}

func observeWith(t *testing.T, maxBytes int64, xpath string, prev *domain.PreviousObservation, handler http.HandlerFunc) (domain.ObservationToSave, error) {
	t.Helper()
	server := httptest.NewServer(handler)
	t.Cleanup(server.Close)

	client, err := fetch.NewWithOptions(5, "test-agent", fetch.Options{AllowPrivate: true})
	if err != nil {
		t.Fatalf("fetch.New: %v", err)
	}
	ctx, cancel := context.WithTimeout(context.Background(), 2*time.Second)
	t.Cleanup(cancel)
	return New(client, maxBytes).Observe(ctx, domain.Resource{PageURL: server.URL, XPath: xpath}, prev)
}

func previous(content *domain.HTMLElementContent) *domain.PreviousObservation {
	return &domain.PreviousObservation{
		ObservationID: "prev-obs",
		HTMLElement:   &domain.HTMLElementSnapshotRecord{Content: content},
	}
}

func priceContent(amount string) *domain.HTMLElementContent {
	return &domain.HTMLElementContent{
		InnerHTML:   amount + " <b>RUB</b>",
		OuterHTML:   `<span class="price">` + amount + ` <b>RUB</b></span>`,
		TextContent: amount + " RUB",
	}
}

func TestObserveFirstTime(t *testing.T) {
	result, err := observe(t, page, "text/html; charset=utf-8", "//span[@class='price']", nil)
	if err != nil {
		t.Fatalf("Observe: %v", err)
	}
	if !result.Changed || result.Diff != nil || result.DiffSummary != nil {
		t.Fatal("first observation must be marked changed and have no diff")
	}
	if result.HTMLElement.Content == nil || *result.HTMLElement.Content != *priceContent("100") {
		t.Fatalf("content = %+v, want the first matching element", result.HTMLElement.Content)
	}
	summary := result.SnapshotSummary.(domain.HTMLElementSnapshotSummary)
	if summary.Type != "html_element" || !summary.Found || *summary.TextPreview != "100 RUB" {
		t.Fatalf("unexpected snapshot summary %+v", summary)
	}
}

func TestObserveComparesWithPrevious(t *testing.T) {
	markupOnly := priceContent("100")
	markupOnly.OuterHTML = strings.Replace(markupOnly.OuterHTML, "price", "old-price", 1)

	tests := []struct {
		name     string
		xpath    string
		previous *domain.HTMLElementContent
		want     *domain.HTMLElementDiffSummary
	}{
		{"same content", "//span", priceContent("100"), nil},
		{"text changed", "//span", priceContent("90"), &domain.HTMLElementDiffSummary{Type: "html_element", TextChanged: true}},
		{"only markup changed", "//span", markupOnly, &domain.HTMLElementDiffSummary{Type: "html_element"}},
		{"element appeared", "//span", nil, &domain.HTMLElementDiffSummary{Type: "html_element", TextChanged: true, FoundChanged: true}},
		{"element disappeared", "//h1", priceContent("100"), &domain.HTMLElementDiffSummary{Type: "html_element", TextChanged: true, FoundChanged: true}},
		{"still missing", "//h1", nil, nil},
	}
	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			result, err := observe(t, page, "text/html", tt.xpath, previous(tt.previous))
			if err != nil {
				t.Fatalf("Observe: %v", err)
			}
			if tt.want == nil {
				if result.Changed || result.Diff != nil || result.DiffSummary != nil {
					t.Fatalf("expected no changes, got %+v", result.DiffSummary)
				}
				return
			}
			if !result.Changed || result.DiffSummary != *tt.want {
				t.Fatalf("diff summary = %+v, want %+v", result.DiffSummary, *tt.want)
			}
			payload := result.Diff.Payload.(domain.HTMLElementDiffPayload)
			if payload.Previous != tt.previous || payload.Current != result.HTMLElement.Content {
				t.Fatalf("unexpected diff payload %+v", payload)
			}
			if result.Diff.FirstObservationID != "prev-obs" || result.Diff.SecondObservationID != result.ID {
				t.Fatalf("unexpected diff observations %+v", result.Diff)
			}
		})
	}
}

func TestObserveXPath(t *testing.T) {
	tests := []struct {
		xpath string
		want  string
	}{
		{"/html/body/table/tbody/tr/td", "<td>cell</td>"}, // Browsers add tbody to a copied XPath.
		{"//a[text()='Buy']", `<a href="/buy">Buy</a>`},
		{"//h1", ""},
		{"//a/@href", ""}, // Only elements can be tracked.
		{"//a/text()", ""},
	}
	for _, tt := range tests {
		t.Run(tt.xpath, func(t *testing.T) {
			result, err := observe(t, page, "text/html", tt.xpath, nil)
			if err != nil {
				t.Fatalf("Observe: %v", err)
			}
			got := ""
			if result.HTMLElement.Content != nil {
				got = result.HTMLElement.Content.OuterHTML
			}
			if got != tt.want {
				t.Fatalf("outerHTML = %q, want %q", got, tt.want)
			}
		})
	}
}

func TestObserveDecodesPage(t *testing.T) {
	const cp1251 = "\xd6\xe5\xed\xe0" // "Цена" in windows-1251.
	padding := strings.Repeat(" ", 2000)
	tests := []struct {
		name, body, contentType, want string
	}{
		{"charset in header", "<p>" + cp1251 + "</p>", "text/html; charset=windows-1251", "Цена"},
		{"charset in meta", `<meta charset="windows-1251"><p>` + cp1251 + "</p>", "text/html", "Цена"},
		{"utf-8 after an ASCII prefix", "<!DOCTYPE html>" + padding + "<p>Цена</p>", "text/html", "Цена"},
		{"utf-8 BOM", "\ufeff<p>Цена</p>", "text/html", "Цена"},
		{"invalid utf-8 and NUL", "<p>a\xff\x00b</p>", "text/html; charset=utf-8", "a\ufffdb"},
	}
	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			result, err := observe(t, tt.body, tt.contentType, "//p", nil)
			if err != nil {
				t.Fatalf("Observe: %v", err)
			}
			if result.HTMLElement.Content == nil || result.HTMLElement.Content.TextContent != tt.want {
				t.Fatalf("content = %+v, want text %q", result.HTMLElement.Content, tt.want)
			}
		})
	}
}

func TestObserveTruncatesPreview(t *testing.T) {
	result, err := observe(t, "<p>"+strings.Repeat("я ", 500)+"</p>", "text/html; charset=utf-8", "//p", nil)
	if err != nil {
		t.Fatalf("Observe: %v", err)
	}
	preview := *result.SnapshotSummary.(domain.HTMLElementSnapshotSummary).TextPreview
	if got := len([]rune(preview)); got != textPreviewRunes+1 {
		t.Fatalf("preview has %d runes, want %d", got, textPreviewRunes+1)
	}
}

func TestObserveHTTPError(t *testing.T) {
	_, err := observeWith(t, 1024, "//p", nil, func(w http.ResponseWriter, _ *http.Request) {
		w.WriteHeader(http.StatusForbidden)
	})
	var httpErr *fetch.HTTPError
	if !errors.As(err, &httpErr) || httpErr.StatusCode != http.StatusForbidden {
		t.Fatalf("error = %v, want HTTP 403", err)
	}
}

func TestObservePageTooLarge(t *testing.T) {
	_, err := observeWith(t, 100, "//p", nil, func(w http.ResponseWriter, _ *http.Request) {
		_, _ = io.WriteString(w, strings.Repeat("x", 101))
	})
	var tooLarge *fetch.TooLargeError
	if !errors.As(err, &tooLarge) {
		t.Fatalf("error = %v, want TooLargeError", err)
	}
}

func TestObservePermanentErrors(t *testing.T) {
	heavyPage := strings.Repeat("<p></p>", 2000)
	tests := []struct {
		name, body, xpath string
	}{
		{"invalid XPath", page, "//span["},
		{"element too large", "<p>" + strings.Repeat("x", maxElementBytes) + "</p>", "//p"},
		{"endless XPath", heavyPage, "//p[count(//p[count(//p[count(//p) > 1]) > 1]) < 0]"},
	}
	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			started := time.Now()
			_, err := observeWith(t, 10<<20, tt.xpath, nil, func(w http.ResponseWriter, _ *http.Request) {
				_, _ = io.WriteString(w, tt.body)
			})
			var permanent *observer.PermanentError
			if !errors.As(err, &permanent) {
				t.Fatalf("error = %v, want PermanentError", err)
			}
			if elapsed := time.Since(started); elapsed > 5*time.Second {
				t.Fatalf("observation took %s despite a 2s timeout", elapsed)
			}
		})
	}
}

func TestHost(t *testing.T) {
	obs := New(nil, 0)
	host, err := obs.Host(domain.Resource{PageURL: "https://Sub.Example.com:8443/path"})
	if err != nil || host != "sub.example.com" {
		t.Fatalf("Host = %q, %v; want sub.example.com", host, err)
	}
	if _, err := obs.Host(domain.Resource{PageURL: "ftp://example.com"}); err == nil {
		t.Fatal("expected an error for a non-HTTP URL")
	}
}
