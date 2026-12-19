package db

import "main/utils"

type EItemType int

const (
	EItemType_QuestionNew EItemType = iota
	EItemType_QuestionAnswered
	EItemType_Answer
)

type Item struct {
	Id          int
	UserId      int
	DateCreated utils.DbTime
	Content     string
	Type        EItemType
	IsDeleted   bool
	User        User
}
