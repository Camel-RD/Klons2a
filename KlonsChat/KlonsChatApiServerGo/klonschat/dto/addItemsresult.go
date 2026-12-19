package dto

type EAddItemsResult int

const (
	EAddItemsResult_Ok EAddItemsResult = iota
	EAddItemsResult_UserCreated
	EAddItemsResult_BadRequest
	EAddItemsResult_TooLong
	EAddItemsResult_NotAuthorized
	EAddItemsResult_Error
)

type AddItemsResult struct {
	Result EAddItemsResult
	Item   *ItemDto
}
