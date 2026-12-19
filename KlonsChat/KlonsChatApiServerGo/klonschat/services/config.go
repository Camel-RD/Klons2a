package services

import (
	"encoding/json"
	"io"
	"log"
	"os"
)

type Config struct {
	DebugMode       bool
	HostAddress     string
	RealHostAddress string
	AdminGuid       string
	Jwt             JwtConfig
	RateLimiter     RateLimiterConfig
	Cors            CorsConfig
	// TrustedProxies are the addresses (IPs or CIDRs) of reverse proxies, e.g. nginx on the same host
	// ("127.0.0.1"). Only for requests from them is the client IP taken from X-Forwarded-For / X-Real-IP;
	// empty means no proxy: the connection's own address is the client IP.
	TrustedProxies []string
}

// CorsConfig lists the browser origins allowed to call the API, e.g. "https://zbks.eu"; scheme, host and port
// must match. An empty list allows none. AllowedMethods defaults to GET, POST, PUT, DELETE.
type CorsConfig struct {
	AllowedOrigins []string
	AllowedMethods []string
}

func ReadConfig() Config {
	file, err := os.Open("config-chat.json")
	if err != nil {
		log.Fatal(err)
	}
	defer file.Close()
	data, err := io.ReadAll(file)
	if err != nil {
		log.Fatal(err)
	}
	var config Config
	err = json.Unmarshal(data, &config)
	if err != nil {
		log.Fatal(err)
	}
	return config
}
