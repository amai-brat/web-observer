// Package schedule computes the next run time from cron expressions and failure backoff.
package schedule

import (
	"fmt"
	"hash/fnv"
	"time"

	"github.com/robfig/cron/v3"
)

var (
	standardParser = cron.NewParser(cron.Minute | cron.Hour | cron.Dom | cron.Month | cron.Dow)
	secondsParser  = cron.NewParser(cron.Second | cron.Minute | cron.Hour | cron.Dom | cron.Month | cron.Dow)
)

// Next computes the next occurrence after from. It accepts both standard 5-field
// expressions and 6-field expressions with seconds.
func Next(expression string, from time.Time) (time.Time, error) {
	s, err := parse(expression)
	if err != nil {
		return time.Time{}, err
	}
	return s.Next(from.UTC()), nil
}

// NextWithJitter computes the next occurrence and adds deterministic jitter for
// minute-or-longer schedules. Jitter prevents a thundering herd when many resources
// share the same cron expression; second-level schedules are left untouched.
func NextWithJitter(expression string, from time.Time, resourceID string, maxJitter time.Duration) (time.Time, error) {
	s, err := parse(expression)
	if err != nil {
		return time.Time{}, err
	}

	next := s.Next(from.UTC())
	if maxJitter <= 0 {
		return next, nil
	}
	if _, err := standardParser.Parse(expression); err != nil {
		// The expression contains seconds, so adding tens of seconds of jitter would distort it.
		return next, nil
	}

	window := int64(maxJitter / time.Second)
	if window <= 0 {
		return next, nil
	}
	h := fnv.New32a()
	_, _ = h.Write([]byte(resourceID))
	return next.Add(time.Duration(h.Sum32()%uint32(window+1)) * time.Second), nil
}

// Backoff returns exponential backoff for the given number of consecutive failures.
func Backoff(failures int, base, maximum time.Duration) time.Duration {
	if base <= 0 {
		base = time.Second
	}
	if maximum < base {
		maximum = base
	}
	if failures < 1 {
		failures = 1
	}

	d := base
	for i := 1; i < failures; i++ {
		if d >= maximum/2 {
			return maximum
		}
		d *= 2
	}
	if d > maximum {
		return maximum
	}
	return d
}

func parse(expression string) (cron.Schedule, error) {
	if s, err := standardParser.Parse(expression); err == nil {
		return s, nil
	}

	s, err := secondsParser.Parse(expression)
	if err != nil {
		return nil, fmt.Errorf("invalid cron expression %q: %w", expression, err)
	}
	return s, nil
}
