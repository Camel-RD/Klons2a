package klonschat

import (
	"main/klonschat/dto"
	"net/http"
	"strconv"

	"github.com/gin-gonic/gin"
)

func items(c *gin.Context) {
	userguid := c.Param("userguid")
	slastid := c.Param("lastid")
	lastid, err := strconv.Atoi(slastid)
	if err != nil {
		c.JSON(http.StatusBadRequest, gin.H{"Error": "lastid param not found"})
		return
	}
	ret := opsctx.GetItems(userguid, lastid)
	c.JSON(http.StatusOK, ret)
}

func item(c *gin.Context) {
	model := dto.AddItemRequest{}
	err := c.ShouldBind(&model)
	if err != nil {
		c.JSON(http.StatusBadRequest, gin.H{"Error": "request data not found"})
		return
	}
	ret := opsctx.AddItem(&model)
	c.JSON(http.StatusOK, ret)
}

func updatedchats(c *gin.Context) {
	userguid := c.Param("userguid")
	ret := opsctx.GetUpdatedChats(userguid)
	c.JSON(http.StatusOK, ret)
}

func clearchat(c *gin.Context) {
	userguid := c.Param("userguid")
	ret := opsctx.ClearChat(userguid)
	c.JSON(http.StatusOK, ret)
}

func markchatanswered(c *gin.Context) {
	model := dto.MarkChatAnsweredRequest{}
	err := c.ShouldBind(&model)
	if err != nil {
		c.JSON(http.StatusBadRequest, gin.H{"Error": "request data not found"})
		return
	}
	ret := opsctx.MarkChatAnswered(&model)
	c.JSON(http.StatusOK, ret)
}
