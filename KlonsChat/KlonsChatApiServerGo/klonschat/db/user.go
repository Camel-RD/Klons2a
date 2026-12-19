package db

type User struct {
	Id    int
	Guid  string
	Items []Item
}

type UpdatedChat struct {
	Guid     string
	CountNew int
}
