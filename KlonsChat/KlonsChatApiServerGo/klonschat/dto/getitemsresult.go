package dto

type EGetItemsResult int

const (
	EGetItemsResult_None EGetItemsResult = iota
	EGetItemsResult_Ok
	EGetItemsResult_UserNotFound
	EGetItemsResult_Error
)

type GetItemsResult struct {
	Result EGetItemsResult
	Items  []ItemDto
}
