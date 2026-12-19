package main

import (
	chat "main/klonschat"
	"main/klonschat/services"
	chat_serv "main/klonschat/services"

	"github.com/gin-gonic/gin"
)

var opsctx services.OpsContext

func CreateServer(opts ...gin.OptionFunc) *gin.Engine {
	engine := gin.New()
	engine.Use(gin.ErrorLogger(), gin.Recovery())
	return engine.With(opts...)
}

func Run() error {
	config_chat := chat_serv.ReadConfig()
	router := gin.Default()
	//router := CreateServer()
	chat.InitContext(&config_chat, router)
	defer chat.CloseContext()
	serverurl := config_chat.HostAddress
	return router.Run(serverurl)
}
