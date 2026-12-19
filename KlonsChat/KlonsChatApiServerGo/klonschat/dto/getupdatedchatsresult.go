package dto

type EGetUpdatedChatsResult int

const (
	EGetUpdatedChatsResult_None EGetUpdatedChatsResult = iota
	EGetUpdatedChatsResult_Ok
	EGetUpdatedChatsResult_BadRequest
	EGetUpdatedChatsResult_NotAuthorized
	EGetUpdatedChatsResult_Error
)

type GetUpdatedChatsResult struct {
	Result          EGetUpdatedChatsResult
	UpdatedChatList []UpdatedChatData
}

type UpdatedChatData struct {
	UserGuid     string
	NewItemCount int
}
