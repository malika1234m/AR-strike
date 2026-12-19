package match

import (
	"crypto/rand"
	"encoding/binary"
	"encoding/hex"
	"time"

	"github.com/google/uuid"
	"github.com/malika1234m/AR-strike/services/game-server-go/internal/player"
	pb "github.com/malika1234m/AR-strike/services/game-server-go/internal/wire"
)

const (
	Created   = "CREATED"
	Waiting   = "WAITING_FOR_PLAYERS"
	Ready     = "READY"
	Countdown = "COUNTDOWN"
	Playing   = "IN_PROGRESS"
	Completed = "COMPLETED"
	Closed    = "CLOSED"
)

type Room struct {
	ID                  string
	State               *pb.Snapshot
	Members             map[string]*player.Member
	Changed             time.Time
	Mode                Mode
	start, pause        time.Time
	paused              time.Duration
	roundEnd, actionEnd time.Duration
}

func Settings(in *pb.Settings) (*pb.Settings, bool) {
	c := &pb.Settings{Mode: in.GetMode(), Capacity: in.GetCapacity(), Seconds: in.GetSeconds(), Limit: in.GetLimit(), Protection: in.GetProtection(), FriendlyFire: in.GetFriendlyFire(), RespawnSeconds: in.GetRespawnSeconds()}
	if c.Mode == "" {
		c.Mode = "TDM"
	}
	if strategy(c.Mode) == nil || (c.FriendlyFire && (c.Mode == "MEDIC" || c.Mode == "SND" || solo(c.Mode))) {
		return nil, false
	}
	if c.Capacity == 0 {
		c.Capacity = 8
	}
	if c.Mode == "SND" {
		if c.RespawnSeconds != 0 || c.Limit > 7 || c.Seconds > 180 {
			return nil, false
		}
		if c.Limit == 0 {
			c.Limit = 4
		}
		if c.Seconds == 0 {
			c.Seconds = 90
		}
	} else {
		if c.RespawnSeconds == 0 {
			c.RespawnSeconds = 120
		}
		if c.RespawnSeconds < 10 || c.RespawnSeconds > 180 {
			return nil, false
		}
	}
	if c.Mode == "GUN" {
		if c.Limit != 0 && c.Limit != int32(len(ladder)) {
			return nil, false
		}
		c.Limit = int32(len(ladder))
	}
	if c.Seconds == 0 {
		c.Seconds = 600
	}
	if c.Limit == 0 {
		c.Limit = 30
	}
	if c.Protection == 0 {
		c.Protection = 3
	}
	return c, c.Capacity >= 2 && c.Capacity <= 16 && c.Seconds >= 30 && c.Seconds <= 1800 && c.Limit >= 1 && c.Limit <= 100 && c.Protection >= 1 && c.Protection <= 10
}
func New(code string, c *pb.Settings, now time.Time) *Room {
	return &Room{Mode: strategy(c.Mode), ID: uuid.NewString(), State: &pb.Snapshot{Code: code, Phase: Created, Settings: c}, Members: make(map[string]*player.Member), Changed: now}
}
func (r *Room) Lobby() bool {
	return r.State.Phase == Created || r.State.Phase == Waiting || r.State.Phase == Ready
}
func (r *Room) counts() (int, int) {
	red, blue := 0, 0
	for _, p := range r.State.Players {
		if p.Team == "RED" {
			red++
		} else {
			blue++
		}
	}
	return red, blue
}
func (r *Room) checkReady() {
	s := r.State
	s.Phase = Waiting
	red, blue := r.counts()
	if len(s.Players) < 2 || (!solo(s.Settings.Mode) && (red == 0 || blue == 0 || red-blue > 1 || blue-red > 1)) {
		return
	}
	for _, p := range s.Players {
		if p.State != player.Ready {
			return
		}
	}
	s.Phase = Ready
}
func (r *Room) Join(id, name string, reconnect bool, now time.Time) string {
	s := r.State
	if s.Phase == Closed || s.Phase == Completed {
		return "room_closed"
	}
	if m := r.Members[id]; m != nil {
		if m.State != player.Disconnected {
			return "already_connected"
		}
		if !reconnect || now.Sub(m.Offline) > 45*time.Second {
			return "reconnect_required_or_expired"
		}
		if r.Lobby() {
			m.Move(player.Waiting)
		} else {
			m.Move(m.Previous)
		}
	} else {
		if reconnect || !r.Lobby() {
			return "join_unavailable"
		}
		if len(r.Members) >= int(s.Settings.Capacity) {
			return "full"
		}
		team := "RED"
		if red, blue := r.counts(); red > blue {
			team = "BLUE"
		}
		if solo(s.Settings.Mode) {
			team = "SOLO"
		}
		var badge [8]byte
		// An ArUco Original alias occupies the low ten bits of the first
		// two bytes. Keep every physical badge distinct in this room.
		for {
			if _, err := rand.Read(badge[:]); err != nil {
				return "badge_unavailable"
			}
			unique := true
			for _, p := range s.Players {
				raw, _ := hex.DecodeString(p.Marker[:4])
				if binary.BigEndian.Uint16(raw)&1023 == binary.BigEndian.Uint16(badge[:])&1023 {
					unique = false
					break
				}
			}
			if unique {
				break
			}
		}
		m := &player.Member{Player: &pb.Player{Id: id, Name: name, Team: team, State: player.Connected, Marker: hex.EncodeToString(badge[:])}}
		m.Move(player.Waiting)
		r.Members[id] = m
		s.Players = append(s.Players, m.Player)
	}
	if s.Host == "" {
		s.Host = id
	}
	if r.Lobby() {
		r.checkReady()
	}
	r.Changed = now
	return ""
}
func (r *Room) remove(id string) {
	delete(r.Members, id)
	for i, p := range r.State.Players {
		if p.Id == id {
			r.State.Players = append(r.State.Players[:i], r.State.Players[i+1:]...)
			break
		}
	}
}
func (r *Room) Leave(id string, permanent bool, now time.Time) {
	m := r.Members[id]
	if m == nil {
		return
	}
	s := r.State
	if s.Phase == Completed || s.Phase == Closed {
		return
	}
	if s.OperatorId == id {
		r.cancelAction()
	}
	if s.Phase == Countdown {
		s.Phase = Waiting
		s.Remaining = 0
	}
	if permanent && r.Lobby() {
		r.remove(id)
	} else {
		m.Offline = now
		m.Move(player.Disconnected)
		if permanent {
			m.Offline = now.Add(-time.Minute)
		}
	}
	if s.Host == id {
		s.Host = ""
		for _, p := range s.Players {
			if p.State != player.Disconnected {
				s.Host = p.Id
				break
			}
		}
	}
	if r.Lobby() {
		r.checkReady()
	}
	r.Changed = now
}
func (r *Room) Tick(now time.Time) {
	if !r.Lobby() {
		r.advance(now)
		return
	}
	if r.State.Phase == Created && now.Sub(r.Changed) < 5*time.Second {
		return
	}
	if r.Lobby() {
		for id, m := range r.Members {
			if m.State == player.Disconnected && now.Sub(m.Offline) > 45*time.Second {
				r.remove(id)
			}
		}
		r.checkReady()
		if len(r.Members) == 0 || now.Sub(r.Changed) > 15*time.Minute {
			r.State.Phase = Closed
		}
	}
}
func (r *Room) Apply(id string, c *pb.Command, now time.Time) string {
	m := r.Members[id]
	s := r.State
	if m == nil || m.State == player.Disconnected || c.MatchId != r.ID {
		return "unauthorized"
	}
	if !m.Remember(c.EventId) {
		return "duplicate"
	}
	if s.Phase == Countdown && c.Type == pb.Kind_PLAYER_READY && !c.Ready {
		m.Move(player.Waiting)
		s.Remaining = 0
		r.checkReady()
		return ""
	}
	r.Tick(now)
	if !r.Lobby() {
		return r.play(m, c, now)
	}
	switch c.Type {
	case pb.Kind_MATCH_START:
		if s.Host != id {
			return "host_only"
		}
		if s.Phase != Ready {
			return "not_ready"
		}
		s.Phase = Countdown
		s.Remaining = 3
		r.start = now.Add(3 * time.Second)
		return ""
	case pb.Kind_PLAYER_READY:
		if c.Ready {
			if !c.Consent || !c.ArenaSafe {
				return "consent_required"
			}
			m.Move(player.Ready)
		} else {
			m.Move(player.Waiting)
		}
	case pb.Kind_SWITCH_TEAM:
		if solo(s.Settings.Mode) {
			return "no_teams"
		}
		if m.Team == "RED" {
			m.Team = "BLUE"
		} else {
			m.Team = "RED"
		}
		m.Move(player.Waiting)
	case pb.Kind_CONFIGURE:
		if s.Host != id {
			return "host_only"
		}
		v, ok := Settings(c.Settings)
		if !ok || int(v.Capacity) < len(r.Members) {
			return "invalid_settings"
		}
		wasSolo := solo(s.Settings.Mode)
		s.Settings = v
		r.Mode = strategy(v.Mode)
		for i, p := range s.Players {
			if solo(v.Mode) {
				p.Team = "SOLO"
			} else if wasSolo {
				p.Team = []string{"RED", "BLUE"}[i%2]
			}
			if p.State != player.Disconnected {
				r.Members[p.Id].Move(player.Waiting)
			}
		}
	default:
		return "invalid_command"
	}
	r.checkReady()
	r.Changed = now
	return ""
}
