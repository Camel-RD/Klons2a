package services

import (
	"log"
	"main/klonschat/db"
	"main/klonschat/dto"
	U "main/utils"
	"strings"
	"sync"
	"time"
)

type OpsContext struct {
	Db          *db.DbContext
	Config      Config
	VoteOpMutex sync.Mutex
	Signals     *SignalHub
}

// logDbError writes a database error to the server log; the client only gets a result code.
func logDbError(op string, err error) {
	log.Printf("%s: db error: %v", op, err)
}

func (ctx *OpsContext) Close() {
	ctx.Db.Close()
}

func (ctx *OpsContext) AddItem(reqdata *dto.AddItemRequest) *dto.AddItemsResult {
	ret := dto.AddItemsResult{}
	reqdata.UserGuid = strings.TrimSpace(reqdata.UserGuid)
	reqdata.Content = strings.TrimSpace(reqdata.Content)
	if reqdata == nil || reqdata.UserGuid == "" || reqdata.Content == "" {
		ret.Result = dto.EAddItemsResult_BadRequest
		return &ret
	}
	if len(reqdata.UserGuid) > 40 || len(reqdata.Content) > 2000 {
		ret.Result = dto.EAddItemsResult_TooLong
		return &ret
	}
	if reqdata.SupportGuid != "" && reqdata.SupportGuid != ctx.Config.AdminGuid {
		ret.Result = dto.EAddItemsResult_NotAuthorized
		return &ret
	}
	user, err := ctx.Db.GetUserByName(reqdata.UserGuid)
	if err != nil {
		logDbError("AddItem", err)
		ret.Result = dto.EAddItemsResult_Error
		return &ret
	}
	if user == nil {
		user = &db.User{
			Guid: reqdata.UserGuid,
		}
		err := ctx.Db.AddUser(user)
		if err != nil {
			logDbError("AddItem", err)
			ret.Result = dto.EAddItemsResult_Error
			return &ret
		}
		ret.Result = dto.EAddItemsResult_UserCreated
	} else {
		ret.Result = dto.EAddItemsResult_Ok
	}
	item := db.Item{
		UserId:      user.Id,
		Content:     reqdata.Content,
		Type:        db.EItemType_QuestionNew,
		DateCreated: U.DbTime(time.Now()),
	}
	if reqdata.SupportGuid != "" {
		item.Type = db.EItemType_Answer
	}
	err = ctx.Db.AddItem(&item)
	if err != nil {
		logDbError("AddItem", err)
		ret.Result = dto.EAddItemsResult_Error
		return &ret
	}
	ret.Item = MapToItemDto(&item)
	if item.Type == db.EItemType_QuestionNew && ctx.Signals != nil {
		ctx.Signals.Send("Chat updated")
	}
	return &ret
}

func (ctx *OpsContext) GetItems(userguid string, lastid int) *dto.GetItemsResult {
	ret := dto.GetItemsResult{}
	userguid = strings.TrimSpace(userguid)
	if userguid == "" {
		ret.Result = dto.EGetItemsResult_UserNotFound
		return &ret
	}
	user, err := ctx.Db.GetUserByName(userguid)
	if err != nil {
		logDbError("GetItems", err)
		ret.Result = dto.EGetItemsResult_None
		return &ret
	}
	if user == nil {
		ret.Result = dto.EGetItemsResult_UserNotFound
		return &ret
	}
	items, err := ctx.Db.GetItems(user.Id, lastid)
	if err != nil {
		logDbError("GetItems", err)
		ret.Result = dto.EGetItemsResult_None
		return &ret
	}
	ret.Result = dto.EGetItemsResult_Ok
	ret.Items = MapItemList(user, items)
	return &ret
}

func (ctx *OpsContext) GetUpdatedChats(userguid string) *dto.GetUpdatedChatsResult {
	ret := dto.GetUpdatedChatsResult{}
	userguid = strings.TrimSpace(userguid)
	if userguid == "" || len(userguid) < 20 || len(userguid) > 40 {
		ret.Result = dto.EGetUpdatedChatsResult_BadRequest
		return &ret
	}
	if userguid != ctx.Config.AdminGuid {
		ret.Result = dto.EGetUpdatedChatsResult_NotAuthorized
		return &ret
	}
	chats, err := ctx.Db.GetUpdatedChats()
	if err != nil {
		logDbError("GetUpdatedChats", err)
		ret.Result = dto.EGetUpdatedChatsResult_None
		return &ret
	}
	ret.Result = dto.EGetUpdatedChatsResult_Ok
	ret.UpdatedChatList = MapUpdatedChatList(chats)
	return &ret
}

func (ctx *OpsContext) ClearChat(userguid string) *dto.ClearChatResponse {
	ret := dto.ClearChatResponse{}
	userguid = strings.TrimSpace(userguid)
	if userguid == "" || len(userguid) < 20 || len(userguid) > 40 {
		ret.Result = dto.EClearChatResult_BadRequest
		return &ret
	}
	user, err := ctx.Db.GetUserByName(userguid)
	if err != nil {
		logDbError("ClearChat", err)
		ret.Result = dto.EClearChatResult_None
		return &ret
	}
	if user == nil {
		ret.Result = dto.EClearChatResult_UserNotFound
		return &ret
	}
	err = ctx.Db.ClearChat(user.Id)
	if err != nil {
		logDbError("ClearChat", err)
		ret.Result = dto.EClearChatResult_None
		return &ret
	}
	ret.Result = dto.EClearChatResult_Ok
	return &ret
}

func (ctx *OpsContext) MarkChatAnswered(req *dto.MarkChatAnsweredRequest) *dto.MarkChatAnsweredResponse {
	ret := dto.MarkChatAnsweredResponse{}
	req.UserGuid = strings.TrimSpace(req.UserGuid)
	req.SupportGuid = strings.TrimSpace(req.SupportGuid)
	if req.UserGuid == "" || len(req.UserGuid) < 20 || len(req.UserGuid) > 40 ||
		req.SupportGuid == "" || len(req.SupportGuid) < 20 || len(req.SupportGuid) > 40 {
		ret.Result = dto.EMarkChatAnsweredResult_BadRequest
		return &ret
	}
	if req.SupportGuid != ctx.Config.AdminGuid {
		ret.Result = dto.EMarkChatAnsweredResult_NotAuthorized
		return &ret
	}
	user, err := ctx.Db.GetUserByName(req.UserGuid)
	if err != nil {
		logDbError("MarkChatAnswered", err)
		ret.Result = dto.EMarkChatAnsweredResult_None
		return &ret
	}
	if user == nil {
		ret.Result = dto.EMarkChatAnsweredResult_UserNotFound
		return &ret
	}
	err = ctx.Db.MarkChatAnswered(user.Id)
	if err != nil {
		logDbError("MarkChatAnswered", err)
		ret.Result = dto.EMarkChatAnsweredResult_None
		return &ret
	}
	ret.Result = dto.EMarkChatAnsweredResult_Ok
	return &ret
}
