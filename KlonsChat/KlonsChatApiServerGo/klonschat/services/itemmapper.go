package services

import (
	"log"
	"main/klonschat/db"
	"main/klonschat/dto"
	U "main/utils"
)

func MapToItemDto(item *db.Item) *dto.ItemDto {
	ret := dto.ItemDto{
		Id:          U.ToPInt(item.Id),
		UserId:      U.ToPInt(item.UserId),
		UserGuid:    item.User.Guid,
		Content:     item.Content,
		DateCreated: U.ToPTime2(item.DateCreated),
		Type:        MapItemType(item.Type),
	}
	return &ret
}

func MapToItem(item *dto.ItemDto) *db.Item {
	ret := db.Item{
		Id:          U.FromPInt(item.Id),
		UserId:      U.FromPInt(item.UserId),
		Content:     item.Content,
		DateCreated: U.FromPTime2(item.DateCreated),
		Type:        MapItemDtoType(item.Type),
	}
	return &ret
}

func MapItemList(user *db.User, list []db.Item) []dto.ItemDto {
	ret := make([]dto.ItemDto, len(list))
	for i := range list {
		list[i].User.Guid = user.Guid
		ret[i] = *MapToItemDto(&list[i])
	}
	return ret
}

func MapItemType(tp db.EItemType) dto.EItemDtoType {
	switch tp {
	case db.EItemType_Answer:
		return dto.EItemDtoType_Answer
	case db.EItemType_QuestionNew:
		return dto.EItemDtoType_QuestionNew
	case db.EItemType_QuestionAnswered:
		return dto.EItemDtoType_QuestionAnswered
	default:
		log.Fatal("bad MapItemType")
		return dto.EItemDtoType_None
	}
}

func MapItemDtoType(tp dto.EItemDtoType) db.EItemType {
	switch tp {
	case dto.EItemDtoType_Answer:
		return db.EItemType_Answer
	case dto.EItemDtoType_QuestionNew:
		return db.EItemType_QuestionNew
	case dto.EItemDtoType_QuestionAnswered:
		return db.EItemType_QuestionAnswered
	default:
		log.Fatal("bad MapItemDtoType")
		return db.EItemType_Answer
	}
}

func MapAddItemType(tp dto.EAddItemType) db.EItemType {
	if tp == dto.EAddItemType_Answer {
		return db.EItemType_Answer
	}
	return db.EItemType_QuestionNew
}

func MapUpdatedChatList(list []db.UpdatedChat) []dto.UpdatedChatData {
	ret := make([]dto.UpdatedChatData, len(list))
	for i := range list {
		ret[i].UserGuid = list[i].Guid
		ret[i].NewItemCount = list[i].CountNew
	}
	return ret
}
