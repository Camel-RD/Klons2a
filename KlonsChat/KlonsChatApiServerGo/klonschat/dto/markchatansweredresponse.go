package dto

type EMarkChatAnsweredResult int

const (
	EMarkChatAnsweredResult_None EMarkChatAnsweredResult = iota
	EMarkChatAnsweredResult_Ok
	EMarkChatAnsweredResult_BadRequest
	EMarkChatAnsweredResult_NotAuthorized
	EMarkChatAnsweredResult_UserNotFound
	EMarkChatAnsweredResult_Error
)

type MarkChatAnsweredResponse struct {
	Result EMarkChatAnsweredResult
}
