package db

import (
	"database/sql"
	"fmt"
	"strings"
	"sync"

	"github.com/jmoiron/sqlx"
	_ "github.com/mattn/go-sqlite3"
)

type DbContext struct {
	Db *sqlx.DB
	mu sync.Mutex
}

func (ctx *DbContext) Open() error {
	if ctx.Db != nil {
		return fmt.Errorf("db already open")
	}
	dbfileName := "./db/klonsq.db"
	connstr := fmt.Sprintf("file:%s?_fk=true&_mutex=full", dbfileName)
	db, err := sqlx.Open("sqlite3", connstr)
	if err != nil {
		return fmt.Errorf("Error connecting: %s", err)
	}
	db.MapperFunc(func(s string) string {
		return s
	})
	ctx.Db = db
	return nil
}

func (ctx *DbContext) Close() error {
	ctx.mu.Lock()
	defer ctx.mu.Unlock()
	if ctx.Db == nil {
		return fmt.Errorf("db already closed")
	}
	err := ctx.Db.Close()
	ctx.Db = nil
	return err
}

func (ctx *DbContext) UpdateRow(sq string, row any) error {
	if ctx.Db == nil {
		return fmt.Errorf("db not opened")
	}
	res, err := ctx.Db.NamedExec(sq, row)
	if err != nil {
		return err
	}
	k, err := res.RowsAffected()
	if err != nil {
		return err
	}
	if k != 1 {
		return fmt.Errorf("UpdateRow failed, row not found")
	}
	return nil
}

func (ctx *DbContext) DeleteRow(tablename string, id int) error {
	if ctx.Db == nil {
		return fmt.Errorf("db not opened")
	}
	sq := fmt.Sprintf("delete from %s where Id=%d", tablename, id)
	_, err := ctx.Db.Exec(sq)
	return err
}

func (ctx *DbContext) GetUserByName(guid string) (*User, error) {
	if ctx.Db == nil {
		return nil, fmt.Errorf("db not opened")
	}
	if guid == "" {
		return nil, nil
	}
	guid = strings.ToLower(guid)
	var usr User
	sq := `select Id, Guid
from Users 
where lower(Guid)=$1`
	err := ctx.Db.Get(&usr, sq, guid)
	if err == sql.ErrNoRows {
		return nil, nil
	}
	if err != nil {
		return nil, err
	}
	return &usr, nil
}

func (ctx *DbContext) AddUser(user *User) error {
	if ctx.Db == nil {
		return fmt.Errorf("db not opened")
	}
	sq := `insert into Users (Guid) 
values (:Guid)`
	res, err := ctx.Db.NamedExec(sq, user)
	if err != nil {
		return err
	}
	id, err := res.LastInsertId()
	if err != nil {
		return err
	}
	user.Id = int(id)
	return nil
}

func (ctx *DbContext) AddItem(user *Item) error {
	if ctx.Db == nil {
		return fmt.Errorf("db not opened")
	}
	sq := `insert into Items (UserId, DateCreated, Content, Type) 
values (:UserId, :DateCreated, :Content, :Type)`
	res, err := ctx.Db.NamedExec(sq, user)
	if err != nil {
		return err
	}
	id, err := res.LastInsertId()
	if err != nil {
		return err
	}
	user.Id = int(id)
	return nil
}

func (ctx *DbContext) GetItems(userid, lastid int) ([]Item, error) {
	if ctx.Db == nil {
		return nil, fmt.Errorf("db not opened")
	}
	items := []Item{}
	sq := `select Id, UserId, DateCreated, Content, Type
from Items
where UserId=$1 and id>$2 and IsDeleted=0
order by Id`
	err := ctx.Db.Select(&items, sq, userid, lastid)
	if err != nil {
		return nil, err
	}
	return items, nil
}

func (ctx *DbContext) GetUpdatedChats() ([]UpdatedChat, error) {
	if ctx.Db == nil {
		return nil, fmt.Errorf("db not opened")
	}
	items := []UpdatedChat{}
	sq := `select Users.Guid as Guid, T1.Ct as CountNew
from Users join (
    select min(userid) as Id, count(id) as Ct
    from items
	where Type=$1
    group by userid) as T1 on T1.Id=Users.Id
where T1.Ct>0`
	err := ctx.Db.Select(&items, sq, EItemType_QuestionNew)
	if err != nil {
		return nil, err
	}
	return items, nil
}

func (ctx *DbContext) ClearChat(userid int) error {
	if ctx.Db == nil {
		return fmt.Errorf("db not opened")
	}
	sq := "delete from Items where UserId=$1"
	_, err := ctx.Db.Exec(sq, userid)
	return err
}

func (ctx *DbContext) MarkChatAnswered(userid int) error {
	if ctx.Db == nil {
		return fmt.Errorf("db not opened")
	}
	sq := "update Items set Type=$1 where UserId=$2 and Type=$3"
	_, err := ctx.Db.Exec(sq, EItemType_QuestionAnswered,
		userid, EItemType_QuestionNew)
	return err
}
