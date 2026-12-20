// Package notifications publishes email notification events to RabbitMQ.
package notifications

import (
	"context"
	"encoding/json"
	"errors"
	"fmt"
	"log/slog"
	"net"
	"sync"
	"time"

	amqp "github.com/rabbitmq/amqp091-go"

	"webobserver/collector/internal/config"
)

const dialTimeout = 5 * time.Second

// Detail is one labelled detail shown in the notification email.
type Detail struct {
	Label string `json:"label"`
	Value string `json:"value"`
}

// Message is the notification event consumed by core-api.
type Message struct {
	EventID            string    `json:"eventId"`
	OccurredAt         time.Time `json:"occurredAt"`
	TrackedResourceID  string    `json:"trackedResourceId"`
	UserID             string    `json:"userId"`
	TemplateID         int32     `json:"templateId"`
	TemplateName       string    `json:"templateName"`
	Trigger            string    `json:"trigger"`
	TriggerDescription string    `json:"triggerDescription"`
	ResourceURL        string    `json:"resourceUrl"`
	RecipientEmail     string    `json:"recipientEmail"`
	ObservationID      string    `json:"observationId"`
	Summary            string    `json:"summary"`
	Details            []Detail  `json:"details,omitempty"`
}

// Publisher sends notification events to the queue.
type Publisher interface {
	Publish(ctx context.Context, message Message) error
	Close() error
}

// RabbitPublisher publishes persistent messages to a durable RabbitMQ queue.
// The connection is established lazily and re-established after failures.
type RabbitPublisher struct {
	cfg config.RabbitMQConfig
	log *slog.Logger

	mu   sync.Mutex
	conn *amqp.Connection
	ch   *amqp.Channel
}

// NewPublisher creates a RabbitMQ publisher or returns nil when notifications are disabled.
func NewPublisher(cfg config.RabbitMQConfig, log *slog.Logger) Publisher {
	if !cfg.Enabled {
		return nil
	}
	return &RabbitPublisher{cfg: cfg, log: log}
}

// Publish implements Publisher.
func (p *RabbitPublisher) Publish(ctx context.Context, message Message) error {
	body, err := json.Marshal(message)
	if err != nil {
		return fmt.Errorf("marshal notification: %w", err)
	}

	p.mu.Lock()
	defer p.mu.Unlock()

	if err := p.ensureChannel(ctx); err != nil {
		return err
	}

	err = p.publishLocked(ctx, message.EventID, body)
	if err == nil {
		return nil
	}
	if ctx.Err() != nil {
		return err
	}

	p.log.Warn("notification publish failed, reconnecting", "error", err)
	p.resetLocked()
	if err := p.ensureChannel(ctx); err != nil {
		return err
	}
	return p.publishLocked(ctx, message.EventID, body)
}

// Close implements Publisher.
func (p *RabbitPublisher) Close() error {
	p.mu.Lock()
	defer p.mu.Unlock()

	var closeErr error
	if p.ch != nil && !p.ch.IsClosed() {
		closeErr = p.ch.Close()
	}
	if p.conn != nil && !p.conn.IsClosed() {
		if err := p.conn.Close(); err != nil && closeErr == nil {
			closeErr = err
		}
	}
	p.ch = nil
	p.conn = nil
	return closeErr
}

func (p *RabbitPublisher) ensureChannel(ctx context.Context) error {
	if p.conn != nil && !p.conn.IsClosed() && p.ch != nil && !p.ch.IsClosed() {
		return nil
	}
	p.resetLocked()

	if err := ctx.Err(); err != nil {
		return err
	}

	conn, err := amqp.DialConfig(p.cfg.URL, amqp.Config{
		Dial: func(network, addr string) (net.Conn, error) {
			return net.DialTimeout(network, addr, dialTimeout)
		},
	})
	if err != nil {
		return fmt.Errorf("connect to rabbitmq: %w", err)
	}

	ch, err := conn.Channel()
	if err != nil {
		_ = conn.Close()
		return fmt.Errorf("open rabbitmq channel: %w", err)
	}

	if err := ch.ExchangeDeclare(p.cfg.Exchange, "direct", true, false, false, false, nil); err != nil {
		_ = ch.Close()
		_ = conn.Close()
		return fmt.Errorf("declare rabbitmq exchange: %w", err)
	}
	if _, err := ch.QueueDeclare(p.cfg.Queue, true, false, false, false, nil); err != nil {
		_ = ch.Close()
		_ = conn.Close()
		return fmt.Errorf("declare rabbitmq queue: %w", err)
	}
	if err := ch.QueueBind(p.cfg.Queue, p.cfg.RoutingKey, p.cfg.Exchange, false, nil); err != nil {
		_ = ch.Close()
		_ = conn.Close()
		return fmt.Errorf("bind rabbitmq queue: %w", err)
	}
	if err := ch.Confirm(false); err != nil {
		_ = ch.Close()
		_ = conn.Close()
		return fmt.Errorf("enable rabbitmq publisher confirms: %w", err)
	}

	p.conn = conn
	p.ch = ch
	p.log.Info("connected to rabbitmq",
		"exchange", p.cfg.Exchange,
		"queue", p.cfg.Queue,
		"routing_key", p.cfg.RoutingKey,
	)
	return nil
}

func (p *RabbitPublisher) publishLocked(ctx context.Context, eventID string, body []byte) error {
	confirmation, err := p.ch.PublishWithDeferredConfirmWithContext(
		ctx,
		p.cfg.Exchange,
		p.cfg.RoutingKey,
		false,
		false,
		amqp.Publishing{
			Headers:         amqp.Table{"x-event-id": eventID},
			ContentType:     "application/json",
			ContentEncoding: "utf-8",
			DeliveryMode:    amqp.Persistent,
			Timestamp:       time.Now().UTC(),
			Body:            body,
		},
	)
	if err != nil {
		return fmt.Errorf("publish notification: %w", err)
	}

	acked, err := confirmation.WaitContext(ctx)
	if err != nil {
		return fmt.Errorf("wait for rabbitmq confirmation: %w", err)
	}
	if !acked {
		return errors.New("rabbitmq did not confirm notification")
	}
	return nil
}

func (p *RabbitPublisher) resetLocked() {
	if p.ch != nil && !p.ch.IsClosed() {
		_ = p.ch.Close()
	}
	if p.conn != nil && !p.conn.IsClosed() {
		_ = p.conn.Close()
	}
	p.ch = nil
	p.conn = nil
}
