package services

import "sync"

// SignalHub passes signals to the open Server-Sent Events streams of the support app (/signalsse). Each stream
// subscribes a buffered channel; Send never blocks, so a stream that is not reading loses the signal rather
// than holding up the request that sent it.
type SignalHub struct {
	mu   sync.Mutex
	subs map[chan string]struct{}
}

func NewSignalHub() *SignalHub {
	return &SignalHub{subs: map[chan string]struct{}{}}
}

// Subscribe registers a stream; call the returned function when the stream ends.
func (h *SignalHub) Subscribe() (<-chan string, func()) {
	ch := make(chan string, 16)
	h.mu.Lock()
	h.subs[ch] = struct{}{}
	h.mu.Unlock()
	return ch, func() {
		h.mu.Lock()
		delete(h.subs, ch)
		h.mu.Unlock()
	}
}

// Send passes msg to every subscribed stream.
func (h *SignalHub) Send(msg string) {
	h.mu.Lock()
	defer h.mu.Unlock()
	for ch := range h.subs {
		select {
		case ch <- msg:
		default: // stream not reading, skip
		}
	}
}

// Count returns the number of open streams.
func (h *SignalHub) Count() int {
	h.mu.Lock()
	defer h.mu.Unlock()
	return len(h.subs)
}
