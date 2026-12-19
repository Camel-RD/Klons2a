package dto

import (
	"time"
)

type EItemDtoType int
type EAddItemType int

const (
	EItemDtoType_None EItemDtoType = iota
	EItemDtoType_QuestionNew
	EItemDtoType_QuestionAnswered
	EItemDtoType_Answer
)

const (
	EAddItemType_None EAddItemType = iota
	EAddItemType_Question
	EAddItemType_Answer
)

type ItemDto struct {
	Id          *int
	UserId      *int
	UserGuid    string
	DateCreated *time.Time
	Content     string
	Type        EItemDtoType
}
