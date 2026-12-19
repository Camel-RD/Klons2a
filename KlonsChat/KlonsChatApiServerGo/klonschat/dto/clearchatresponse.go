package dto

type EClearChatResult int

const (
	EClearChatResult_None EClearChatResult = iota
	EClearChatResult_Ok
	EClearChatResult_BadRequest
	EClearChatResult_UserNotFound
	EClearChatResult_Error
)

type ClearChatResponse struct {
	Result EClearChatResult
}
