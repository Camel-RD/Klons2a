package utils

import (
	"crypto/rand"
	"database/sql"
	"encoding/hex"
	"io"
	"strings"
	"time"
)

func ToPInt(v int) *int {
	ret := new(int)
	*ret = v
	return ret
}

func ToPTime(v time.Time) *time.Time {
	ret := new(time.Time)
	*ret = v
	return ret
}

func ToPTime2(v DbTime) *time.Time {
	ret := new(time.Time)
	*ret = time.Time(v)
	return ret
}

func FromPInt(v *int) int {
	if v == nil {
		return 0
	}
	return *v
}

func FromPTime2(v *time.Time) DbTime {
	if v == nil {
		return DbTime{}
	}
	return DbTime(*v)
}

func NullString(s string) sql.NullString {
	return sql.NullString{String: s, Valid: true}
}

func NullInt(val int) sql.NullInt64 {
	return sql.NullInt64{Int64: int64(val), Valid: true}
}

func MakeNullDbTime(t time.Time) NullDbTime {
	return NullDbTime{Time: t, Valid: true}
}

func MakeNullDbTime2(t DbTime) NullDbTime {
	return NullDbTime{Time: time.Time(t), Valid: true}
}

func IsWhiteSpace(s string) bool {
	return strings.TrimSpace(s) == ""
}

func StrIf(cond bool, s1, s2 string) string {
	if cond {
		return s1
	}
	return s2
}

func GenerateRandomKey(length int) string {
	b := make([]byte, length)
	if _, err := io.ReadFull(rand.Reader, b); err != nil {
		return ""
	}
	s := hex.EncodeToString(b)
	return s
}
