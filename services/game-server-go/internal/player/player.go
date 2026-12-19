package player

import (
	pb "github.com/malika1234m/AR-strike/services/game-server-go/internal/wire"
	"slices"
	"time"
)

const (
	Connected    = "CONNECTED"
	Waiting      = "WAITING"
	Ready        = "READY"
	Active       = "ACTIVE"
	Eliminated   = "ELIMINATED"
	Respawning   = "RESPAWNING"
	Disconnected = "DISCONNECTED"
	Spectating   = "SPECTATING"
)

var next = map[string][]string{
	Connected: {Waiting}, Waiting: {Ready, Disconnected}, Ready: {Waiting, Active, Disconnected},
	Active: {Eliminated, Spectating, Disconnected}, Eliminated: {Respawning, Spectating, Disconnected},
	Respawning: {Active, Spectating, Disconnected}, Disconnected: {Waiting, Active, Eliminated, Respawning, Spectating},
	Spectating: {Disconnected},
}

type Member struct {
	*pb.Player
	NextToken, NextAction, Revive, Protected, NextHeal time.Duration
	Previous                                           string
	Offline                                            time.Time
	seen                                               [256]string
	cursor                                             int
}

func (m *Member) Move(state string) bool {
	if !slices.Contains(next[m.State], state) {
		return false
	}
	m.Previous, m.State = m.State, state
	return true
}
func (m *Member) Remember(key string) bool {
	if slices.Contains(m.seen[:], key) {
		return false
	}
	m.seen[m.cursor] = key
	m.cursor = (m.cursor + 1) % len(m.seen)
	return true
}
