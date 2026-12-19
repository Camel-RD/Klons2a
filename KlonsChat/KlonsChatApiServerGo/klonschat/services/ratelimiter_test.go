package services

import (
	"context"
	"sync"
	"testing"
	"time"
)

func TestRateLimiterRejectsOverQueue(t *testing.T) {
	r := NewRateLimiter(RateLimiterConfig{Window: 1, PermitLimit: 3, QueueLimit: 0})
	for i := 0; i < 3; i++ {
		if !r.Acquire(context.Background(), "a") {
			t.Fatal("should pass", i)
		}
	}
	if r.Acquire(context.Background(), "a") {
		t.Fatal("4th should be rejected")
	}
	if !r.Acquire(context.Background(), "b") {
		t.Fatal("other key should pass")
	}
}

func TestRateLimiterQueueWaitsForNextWindow(t *testing.T) {
	r := NewRateLimiter(RateLimiterConfig{Window: 1, PermitLimit: 2, QueueLimit: 2})
	r.Acquire(context.Background(), "a")
	r.Acquire(context.Background(), "a")
	start := time.Now()
	var wg sync.WaitGroup
	res := make([]bool, 3)
	for i := 0; i < 3; i++ {
		wg.Add(1)
		go func(i int) { defer wg.Done(); res[i] = r.Acquire(context.Background(), "a") }(i)
	}
	wg.Wait()
	ok := 0
	for _, v := range res {
		if v {
			ok++
		}
	}
	if ok != 2 {
		t.Fatalf("2 queued should pass, got %d", ok)
	}
	if time.Since(start) < 900*time.Millisecond {
		t.Fatal("queued requests should wait for the next window")
	}
}

func TestRateLimiterCancelWhileQueued(t *testing.T) {
	r := NewRateLimiter(RateLimiterConfig{Window: 5, PermitLimit: 1, QueueLimit: 1})
	r.Acquire(context.Background(), "a")
	ctx, cancel := context.WithTimeout(context.Background(), 50*time.Millisecond)
	defer cancel()
	if r.Acquire(ctx, "a") {
		t.Fatal("should fail on cancel")
	}
	if r.clients["a"].queued != 0 {
		t.Fatal("queue slot not released")
	}
}

func TestRateLimiterSweep(t *testing.T) {
	r := NewRateLimiter(RateLimiterConfig{Window: 1, PermitLimit: 1})
	now := time.Now()
	r.now = func() time.Time { return now }
	r.Acquire(context.Background(), "a")
	now = now.Add(2 * time.Minute)
	r.Acquire(context.Background(), "b")
	if _, ok := r.clients["a"]; ok {
		t.Fatal("a should be swept")
	}
}
