package config

import (
	"os"
	"strconv"
	"strings"
	"time"
)

func Value(name, fallback string) string {
	if value := os.Getenv(name); value != "" {
		return value
	}
	return fallback
}
func Secret(name, file string) string {
	s := os.Getenv(name)
	if s == "" {
		raw, err := os.ReadFile(file)
		if err != nil {
			panic(err)
		}
		s = strings.TrimSpace(string(raw))
	}
	if len(s) < 32 {
		panic("missing or weak " + name)
	}
	return s
}
func Interval() time.Duration {
	n, err := strconv.Atoi(Value("SNAPSHOT_MS", "250"))
	if err != nil || n < 100 || n > 2000 {
		panic("SNAPSHOT_MS must be 100..2000")
	}
	return time.Duration(n) * time.Millisecond
}
