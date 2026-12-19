package klonschat

import (
	"io"
	"net/http"
	"strings"
	"time"

	"github.com/gin-gonic/gin"
)

// Event names the support app (KlonsChatAdmin, SseSignalClient) expects.
const (
	signalEventMessage = "ReceiveMessage"
	signalEventPing    = "ping"
	signalPingInterval = 25 * time.Second // the client drops the stream after 60 s without an event
)

// login gives a token for the admin GUID only; the token is needed for /signalsse.
func login(c *gin.Context) {
	userguid := strings.TrimSpace(c.Param("userguid"))
	if userguid != opsctx.Config.AdminGuid {
		c.Status(http.StatusForbidden)
		return
	}
	token, err := opsctx.GenerateToken(userguid)
	if err != nil {
		c.JSON(http.StatusInternalServerError, gin.H{"Error": err.Error()})
		return
	}
	c.JSON(http.StatusOK, token)
}

// signalsse keeps a Server-Sent Events stream open for the support app: a "ReceiveMessage" event for every
// signal, and a "ping" event every signalPingInterval so the client can tell a live stream from a dead one.
// Only a valid admin token (Authorization: Bearer ...) is accepted.
func signalsse(c *gin.Context) {
	token, ok := strings.CutPrefix(c.GetHeader("Authorization"), "Bearer ")
	if !ok {
		c.Status(http.StatusUnauthorized)
		return
	}
	userguid, err := opsctx.ValidateToken(strings.TrimSpace(token))
	if err != nil || userguid != opsctx.Config.AdminGuid {
		c.Status(http.StatusUnauthorized)
		return
	}

	signals, unsubscribe := opsctx.Signals.Subscribe()
	defer unsubscribe()

	// No write deadline for this long-lived response, in case the server sets one.
	_ = http.NewResponseController(c.Writer).SetWriteDeadline(time.Time{})

	c.Header("Content-Type", "text/event-stream")
	c.Header("Cache-Control", "no-cache")
	c.Header("Connection", "keep-alive")
	c.Header("X-Accel-Buffering", "no") // no buffering in an nginx proxy
	c.Status(http.StatusOK)
	c.Writer.Flush() // send the headers now, the client waits for them before reading

	ping := time.NewTicker(signalPingInterval)
	defer ping.Stop()
	done := c.Request.Context().Done()

	c.Stream(func(w io.Writer) bool {
		select {
		case <-done:
			return false
		case msg := <-signals:
			c.SSEvent(signalEventMessage, msg)
		case <-ping.C:
			// data must not be empty: an event with no data is not dispatched by SSE parsers
			c.SSEvent(signalEventPing, "1")
		}
		return true
	})
}
