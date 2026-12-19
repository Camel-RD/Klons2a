package services

import (
	"errors"
	"time"

	"github.com/golang-jwt/jwt/v5"
)

// JwtConfig holds the settings of the token the support app gets at /login and sends to /signalsse.
type JwtConfig struct {
	Secret   string
	Issuer   string
	Audience string
}

const tokenLifetime = 24 * time.Hour

// GenerateToken returns a signed HS256 token for userguid, valid one day.
func (ctx *OpsContext) GenerateToken(userguid string) (string, error) {
	cfg := ctx.Config.Jwt
	if cfg.Secret == "" || cfg.Issuer == "" || cfg.Audience == "" {
		return "", errors.New("Jwt is not set in the configuration")
	}
	now := time.Now()
	claims := jwt.RegisteredClaims{
		Subject:   userguid,
		Issuer:    cfg.Issuer,
		Audience:  jwt.ClaimStrings{cfg.Audience},
		IssuedAt:  jwt.NewNumericDate(now),
		NotBefore: jwt.NewNumericDate(now),
		ExpiresAt: jwt.NewNumericDate(now.Add(tokenLifetime)),
	}
	return jwt.NewWithClaims(jwt.SigningMethodHS256, claims).SignedString([]byte(cfg.Secret))
}

// ValidateToken checks the signature, issuer, audience and expiry of a token and returns its user GUID.
func (ctx *OpsContext) ValidateToken(token string) (string, error) {
	cfg := ctx.Config.Jwt
	if cfg.Secret == "" {
		return "", errors.New("Jwt is not set in the configuration")
	}
	claims := jwt.RegisteredClaims{}
	_, err := jwt.ParseWithClaims(token, &claims,
		func(t *jwt.Token) (any, error) { return []byte(cfg.Secret), nil },
		jwt.WithValidMethods([]string{jwt.SigningMethodHS256.Alg()}),
		jwt.WithIssuer(cfg.Issuer),
		jwt.WithAudience(cfg.Audience),
		jwt.WithExpirationRequired())
	if err != nil {
		return "", err
	}
	return claims.Subject, nil
}
