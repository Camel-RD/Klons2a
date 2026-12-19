package klonschat

import (
	"main/klonschat/services"
	"net/http"
	"strings"

	"github.com/gin-gonic/gin"
)

// corsMiddleware works like the C# server's "Restricted" CORS policy: only the listed origins (scheme, host and
// port must match), any header, GET/POST/PUT/DELETE, credentials allowed. A preflight (OPTIONS with
// Access-Control-Request-Method) is answered here with 204. Only browsers apply CORS; the WinForms clients
// are not affected.
func corsMiddleware(cfg services.CorsConfig) gin.HandlerFunc {
	allowed := map[string]bool{}
	for _, o := range cfg.AllowedOrigins {
		allowed[strings.ToLower(strings.TrimRight(o, "/"))] = true
	}
	methods := "GET, POST, PUT, DELETE"
	if len(cfg.AllowedMethods) > 0 {
		methods = strings.Join(cfg.AllowedMethods, ", ")
	}
	return func(c *gin.Context) {
		origin := c.GetHeader("Origin")
		preflight := c.Request.Method == http.MethodOptions && c.GetHeader("Access-Control-Request-Method") != ""
		h := c.Writer.Header()
		if origin != "" {
			h.Add("Vary", "Origin")
		}
		if origin != "" && allowed[strings.ToLower(origin)] {
			h.Set("Access-Control-Allow-Origin", origin)
			h.Set("Access-Control-Allow-Credentials", "true")
			if preflight {
				h.Set("Access-Control-Allow-Methods", methods)
				if reqHeaders := c.GetHeader("Access-Control-Request-Headers"); reqHeaders != "" {
					h.Set("Access-Control-Allow-Headers", reqHeaders)
				}
				h.Set("Access-Control-Max-Age", "600")
			}
		}
		if preflight {
			c.AbortWithStatus(http.StatusNoContent)
			return
		}
		c.Next()
	}
}

// rateLimitMiddleware limits requests per client IP (see services.RateLimiter). Behind nginx the client IP
// comes from X-Forwarded-For / X-Real-IP, but only when the request comes from one of the configured
// TrustedProxies; otherwise it is the connection's address, so a client cannot dodge the limit with a forged
// header.
func rateLimitMiddleware(rl *services.RateLimiter) gin.HandlerFunc {
	return func(c *gin.Context) {
		if !rl.Acquire(c.Request.Context(), c.ClientIP()) {
			c.String(http.StatusTooManyRequests, "Too many requests. Please try again later.")
			c.Abort()
			return
		}
		c.Next()
	}
}
