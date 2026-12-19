package services

import (
	"context"
	"sync"
	"time"
)

// RateLimiterConfig matches the C# server's RateLimiter section: per client IP, PermitLimit requests in a fixed
// window of Window seconds; up to QueueLimit more requests wait for the next window, the rest are rejected.
type RateLimiterConfig struct {
	Enabled     bool
	Window      int
	PermitLimit int
	QueueLimit  int
}

// RateLimiter is a fixed-window limiter keyed by client (IP). A key's window starts at its first request.
type RateLimiter struct {
	window     time.Duration
	permit     int
	queueLimit int

	mu        sync.Mutex
	clients   map[string]*rateClient
	lastSweep time.Time
	now       func() time.Time
}

type rateClient struct {
	start  time.Time
	count  int // requests let through in the current window
	queued int // requests waiting for a later window
}

func NewRateLimiter(cfg RateLimiterConfig) *RateLimiter {
	window := time.Duration(cfg.Window) * time.Second
	if window <= 0 {
		window = 10 * time.Second
	}
	permit := cfg.PermitLimit
	if permit <= 0 {
		permit = 1
	}
	queueLimit := max(cfg.QueueLimit, 0)
	return &RateLimiter{
		window:     window,
		permit:     permit,
		queueLimit: queueLimit,
		clients:    map[string]*rateClient{},
		now:        time.Now,
	}
}

// Acquire returns true when the request may go on, after waiting in the queue if needed. It returns false when
// the window and the queue are full, or when ctx ends while waiting.
func (r *RateLimiter) Acquire(ctx context.Context, key string) bool {
	queued := false
	for {
		r.mu.Lock()
		now := r.now()
		r.sweep(now)
		cl := r.clients[key]
		if cl == nil {
			cl = &rateClient{start: now}
			r.clients[key] = cl
		}
		if now.Sub(cl.start) >= r.window {
			cl.start = now
			cl.count = 0
		}
		if cl.count < r.permit {
			cl.count++
			if queued {
				cl.queued--
			}
			r.mu.Unlock()
			return true
		}
		if !queued {
			if cl.queued >= r.queueLimit {
				r.mu.Unlock()
				return false
			}
			cl.queued++
			queued = true
		}
		wait := cl.start.Add(r.window).Sub(now)
		r.mu.Unlock()

		t := time.NewTimer(wait)
		select {
		case <-ctx.Done():
			t.Stop()
			r.mu.Lock()
			cl.queued--
			r.mu.Unlock()
			return false
		case <-t.C:
		}
	}
}

// sweep drops clients whose window is over and that have nothing queued, at most once a minute.
func (r *RateLimiter) sweep(now time.Time) {
	if now.Sub(r.lastSweep) < max(r.window, time.Minute) {
		return
	}
	r.lastSweep = now
	for key, cl := range r.clients {
		if cl.queued == 0 && now.Sub(cl.start) >= r.window {
			delete(r.clients, key)
		}
	}
}
