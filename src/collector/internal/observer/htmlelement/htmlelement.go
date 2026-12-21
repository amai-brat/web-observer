// Package htmlelement implements the "html_element" tracked-resource observer.
package htmlelement

import (
	"bytes"
	"context"
	"errors"
	"fmt"
	"io"
	"net/http"
	"strings"
	"time"
	"unicode/utf8"

	"github.com/antchfx/htmlquery"
	"github.com/antchfx/xpath"
	"github.com/google/uuid"
	"golang.org/x/net/html"
	"golang.org/x/net/html/charset"

	"webobserver/collector/internal/domain"
	"webobserver/collector/internal/fetch"
	"webobserver/collector/internal/observer"
)

const (
	discriminator = "html_element"

	maxElementBytes  = 1 << 20
	textPreviewRunes = 200
)

// Observer downloads an HTML page and extracts one element selected by XPath.
// Scripts are not executed.
type Observer struct {
	client   *fetch.Client
	maxBytes int64
}

// New creates an HTML element observer.
func New(client *fetch.Client, maxBytes int64) *Observer {
	return &Observer{client: client, maxBytes: maxBytes}
}

// Discriminator implements observer.Observer.
func (o *Observer) Discriminator() string { return discriminator }

// Host implements observer.Observer.
func (o *Observer) Host(res domain.Resource) (string, error) {
	u, err := fetch.ValidateURL(res.PageURL)
	if err != nil {
		return "", observer.Permanent(fmt.Errorf("invalid page URL: %w", err))
	}
	return strings.ToLower(u.Hostname()), nil
}

// Observe implements observer.Observer.
func (o *Observer) Observe(ctx context.Context, res domain.Resource, prev *domain.PreviousObservation) (domain.ObservationToSave, error) {
	expr, err := xpath.Compile(res.XPath)
	if err != nil {
		return domain.ObservationToSave{}, observer.Permanent(fmt.Errorf("invalid XPath: %w", err))
	}

	doc, err := o.fetchPage(ctx, res.PageURL)
	if err != nil {
		return domain.ObservationToSave{}, err
	}

	element, err := findElement(ctx, doc, expr)
	if err != nil {
		return domain.ObservationToSave{}, err
	}

	var content *domain.HTMLElementContent
	if element != nil {
		content, err = extractContent(element)
		if err != nil {
			return domain.ObservationToSave{}, err
		}
	}
	return buildObservation(content, prev), nil
}

func (o *Observer) fetchPage(ctx context.Context, pageURL string) (*html.Node, error) {
	resp, err := o.client.Get(ctx, pageURL, "")
	if err != nil {
		return nil, fmt.Errorf("fetch page: %w", err)
	}
	if resp.StatusCode < http.StatusOK || resp.StatusCode >= http.StatusMultipleChoices {
		return nil, fetch.NewHTTPError(resp)
	}
	defer func() { _ = resp.Body.Close() }()

	// The client asks for an uncompressed body, but some servers ignore it.
	if encoding := resp.Header.Get("Content-Encoding"); encoding != "" && !strings.EqualFold(encoding, "identity") {
		return nil, observer.Permanent(fmt.Errorf("unsupported content encoding %q", encoding))
	}

	body, err := io.ReadAll(io.LimitReader(resp.Body, o.maxBytes+1))
	if err != nil {
		return nil, fmt.Errorf("read page: %w", err)
	}
	if int64(len(body)) > o.maxBytes {
		return nil, &fetch.TooLargeError{Limit: o.maxBytes}
	}

	text, err := decode(body, resp.Header.Get("Content-Type"))
	if err != nil {
		return nil, fmt.Errorf("decode page: %w", err)
	}
	doc, err := html.Parse(strings.NewReader(text))
	if err != nil {
		return nil, observer.Permanent(fmt.Errorf("parse page: %w", err))
	}
	return doc, nil
}

// decode converts the page to UTF-8 using the BOM, the Content-Type header or
// the meta tag. Without them, a valid UTF-8 body is left as is.
func decode(body []byte, contentType string) (string, error) {
	encoding, _, certain := charset.DetermineEncoding(body, contentType)
	if certain || !utf8.Valid(body) {
		decoded, err := encoding.NewDecoder().Bytes(body)
		if err != nil {
			return "", err
		}
		body = decoded
	}
	body = bytes.TrimPrefix(body, []byte("\ufeff"))

	// PostgreSQL accepts neither invalid UTF-8 nor NUL characters.
	text := strings.ToValidUTF8(string(body), "\ufffd")
	return strings.ReplaceAll(text, "\x00", ""), nil
}

// extractContent returns the DOM-like innerHTML, outerHTML and textContent.
func extractContent(element *html.Node) (*domain.HTMLElementContent, error) {
	var outer, inner bytes.Buffer
	if err := html.Render(&outer, element); err != nil {
		return nil, observer.Permanent(fmt.Errorf("render element: %w", err))
	}
	if outer.Len() > maxElementBytes {
		return nil, observer.Permanent(fmt.Errorf("element exceeds %d bytes", maxElementBytes))
	}
	for child := element.FirstChild; child != nil; child = child.NextSibling {
		if err := html.Render(&inner, child); err != nil {
			return nil, observer.Permanent(fmt.Errorf("render element content: %w", err))
		}
	}
	return &domain.HTMLElementContent{
		InnerHTML:   inner.String(),
		OuterHTML:   outer.String(),
		TextContent: htmlquery.InnerText(element),
	}, nil
}

func buildObservation(content *domain.HTMLElementContent, prev *domain.PreviousObservation) domain.ObservationToSave {
	observation := domain.ObservationToSave{
		ID:         newID(),
		OccurredAt: time.Now().UTC(),
		SnapshotSummary: domain.HTMLElementSnapshotSummary{
			Type:        discriminator,
			Found:       content != nil,
			TextPreview: textPreview(content),
		},
		HTMLElement: &domain.HTMLElementSnapshotRecord{Content: content},
	}

	if prev == nil || prev.HTMLElement == nil {
		observation.Changed = true
		return observation
	}

	previous := prev.HTMLElement.Content
	foundChanged := (previous == nil) != (content == nil)
	if !foundChanged && (content == nil || previous.OuterHTML == content.OuterHTML) {
		return observation
	}
	textChanged := foundChanged || normalizeSpace(previous.TextContent) != normalizeSpace(content.TextContent)

	observation.Changed = true
	observation.DiffSummary = domain.HTMLElementDiffSummary{
		Type:         discriminator,
		TextChanged:  textChanged,
		FoundChanged: foundChanged,
	}
	observation.Diff = &domain.DiffRecord{
		FirstObservationID:  prev.ObservationID,
		SecondObservationID: observation.ID,
		Payload: domain.HTMLElementDiffPayload{
			Type:        discriminator,
			TextChanged: textChanged,
			Previous:    previous,
			Current:     content,
		},
	}
	return observation
}

func textPreview(content *domain.HTMLElementContent) *string {
	if content == nil {
		return nil
	}
	preview := normalizeSpace(content.TextContent)
	if runes := []rune(preview); len(runes) > textPreviewRunes {
		preview = string(runes[:textPreviewRunes]) + "…"
	}
	return &preview
}

func normalizeSpace(value string) string {
	return strings.Join(strings.Fields(value), " ")
}

// findElement returns the first element matched by expr or nil. XPath comes from
// the user, so the search honours ctx and a panic in the library is not fatal.
func findElement(ctx context.Context, doc *html.Node, expr *xpath.Expr) (element *html.Node, err error) {
	defer func() {
		switch reason := recover().(type) {
		case nil:
		case searchCancelled:
			element, err = nil, observer.Permanent(fmt.Errorf("evaluate XPath: %w", reason.err))
		default:
			element, err = nil, observer.Permanent(fmt.Errorf("evaluate XPath: %v", reason))
		}
	}()

	matches := expr.Select(&navigator{NodeNavigator: htmlquery.CreateXPathNavigator(doc), ctx: ctx})
	for matches.MoveNext() {
		current, ok := matches.Current().(*navigator)
		if !ok {
			return nil, observer.Permanent(errors.New("evaluate XPath: unexpected result"))
		}
		if current.NodeType() == xpath.ElementNode {
			return current.NodeNavigator.Current(), nil
		}
	}
	return nil, nil
}

func newID() string {
	id, err := uuid.NewV7()
	if err != nil {
		return uuid.NewString()
	}
	return id.String()
}
