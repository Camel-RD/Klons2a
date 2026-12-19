package klonschat

import (
	"log"
	"main/klonschat/db"
	"main/klonschat/services"

	"github.com/gin-gonic/gin"
)

var opsctx services.OpsContext

func CloseContext() {
	opsctx.Close()
}

func InitContext(config *services.Config, router *gin.Engine) {
	db := db.DbContext{}
	err := db.Open()
	if err != nil {
		log.Fatal("no db")
	}
	opsctx = services.OpsContext{Db: &db, Signals: services.NewSignalHub()}
	opsctx.Config = *config
	if !config.DebugMode {
		gin.SetMode(gin.ReleaseMode)
	}
	// nil (no proxies) must be set explicitly: by default gin trusts every proxy, so anyone could set
	// the client IP with an X-Forwarded-For header
	var proxies []string
	if len(config.TrustedProxies) > 0 {
		proxies = config.TrustedProxies
	}
	if err := router.SetTrustedProxies(proxies); err != nil {
		log.Fatal("TrustedProxies: ", err)
	}
	// CORS first, so a browser preflight is answered without counting against the rate limit
	router.Use(corsMiddleware(config.Cors))
	if config.RateLimiter.Enabled {
		router.Use(rateLimitMiddleware(services.NewRateLimiter(config.RateLimiter)))
	}
	group := router.Group("/")
	group.GET("/items/:userguid/:lastid", items)
	group.POST("/item", item)
	group.GET("/updatedchats/:userguid", updatedchats)
	group.GET("/clearchat/:userguid", clearchat)
	group.POST("/markchatanswered", markchatanswered)
	group.GET("/klogin/:userguid", klogin)
	group.GET("/signalsse", signalsse)

}
