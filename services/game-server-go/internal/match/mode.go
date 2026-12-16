package match

import (
	"github.com/malika1234m/AR-strike/services/game-server-go/internal/player"
	pb "github.com/malika1234m/AR-strike/services/game-server-go/internal/wire"
	"math"
	"time"
)

// Mode decides team scoring. The room owns time, admission and the player FSM.
type Mode interface {
	Point(*pb.Snapshot, *pb.Player)
	Support(*pb.Player, *pb.Player) bool
	Collect(*pb.Snapshot, *pb.Player) bool
	Winner(*pb.Snapshot) string
}
type TeamDeathmatch struct{}

type Medic struct{ TeamDeathmatch }
type EnergyHunt struct{ TeamDeathmatch }

func strategy(name string) Mode {
	switch name {
	case "", "TDM":
		return TeamDeathmatch{}
	case "MEDIC":
		return Medic{}
	case "ENERGY":
		return EnergyHunt{}
	}
	return nil
}
func (TeamDeathmatch) Support(*pb.Player, *pb.Player) bool   { return false }
func (TeamDeathmatch) Collect(*pb.Snapshot, *pb.Player) bool { return false }
func (Medic) Support(actor, target *pb.Player) bool {
	if target.Health >= 100 {
		return false
	}
	target.Health = min(100, target.Health+25)
	actor.Assists++
	return true
}
func (EnergyHunt) Point(*pb.Snapshot, *pb.Player) {}
func (EnergyHunt) Collect(s *pb.Snapshot, p *pb.Player) bool {
	if !p.Boost {
		return false
	}
	p.Boost = false
	p.Energy = min(10, p.Energy+3)
	p.Tokens++
	if p.Team == "RED" {
		s.Red++
	} else {
		s.Blue++
	}
	return true
}
func (TeamDeathmatch) Point(s *pb.Snapshot, target *pb.Player) {
	if target.Team == "BLUE" {
		s.Red++
	} else {
		s.Blue++
	}
}
func (TeamDeathmatch) Winner(s *pb.Snapshot) string {
	if s.Red > s.Blue {
		return "RED"
	}
	if s.Blue > s.Red {
		return "BLUE"
	}
	return "DRAW"
}
func left(d time.Duration) int32 { return max(0, int32(math.Ceil(d.Seconds()))) }
func (r *Room) elapsed(now time.Time) time.Duration {
	if r.State.Paused {
		now = r.pause
	}
	return now.Sub(r.start) - r.paused
}
func (r *Room) finish(now time.Time) {
	s := r.State
	s.Winner = r.Mode.Winner(s)
	s.Phase = Completed
	s.Paused = false
	r.Changed = now
	best := -1
	for _, p := range s.Players {
		value := int(p.Eliminations+p.Tokens)*100000 + int(p.Tags+p.Assists)
		if s.Settings.Mode == "ENERGY" {
			value = int(p.Tokens)*100000 + int(p.Tags)
		}
		if value > best {
			best = value
			s.Mvp = p.Id
		}
		if p.State != player.Disconnected {
			r.Members[p.Id].Move(player.Spectating)
		}
	}
}
func (r *Room) advance(now time.Time) {
	s := r.State
	if s.Phase == Completed {
		if now.Sub(r.Changed) >= time.Minute {
			s.Phase = Closed
		}
		return
	}
	if s.Phase == Closed {
		return
	}
	if s.Host == "" && now.Sub(r.Changed) > 45*time.Second {
		s.Phase = Closed
		return
	}
	if s.Paused && now.Sub(r.pause) > 15*time.Minute {
		s.Phase = Closed
		return
	}
	t := r.elapsed(now)
	if s.Phase == Countdown {
		s.Remaining = left(-t)
		if t < 0 {
			return
		}
		s.Phase = Playing
		for _, m := range r.Members {
			m.Move(player.Active)
			m.Health = 100
			m.Energy = 10
		}
	}
	s.Remaining = left(time.Duration(s.Settings.Seconds)*time.Second - t)
	if s.Remaining == 0 {
		r.finish(now)
		return
	}
	for _, m := range r.Members {
		if m.State == player.Eliminated && m.Revive-t <= 9*time.Second {
			m.Move(player.Respawning)
		}
		if m.State == player.Respawning && t >= m.Revive {
			m.Move(player.Active)
			m.Health = 100
			m.Energy = 10
			m.Protected = t + time.Duration(s.Settings.Protection)*time.Second
		}
		if s.Settings.Mode == "ENERGY" && t >= m.NextToken && m.State == player.Active {
			m.Boost = true
		}
		m.Respawn = left(m.Revive - t)
		m.Shield = left(m.Protected - t)
	}
}
func (r *Room) play(m *player.Member, c *pb.Command, now time.Time) string {
	s := r.State
	if s.Phase != Playing {
		return "wrong_phase"
	}
	if c.Type == pb.Kind_PAUSE || c.Type == pb.Kind_RESUME {
		if m.Id != s.Host {
			return "host_only"
		}
		if c.Type == pb.Kind_PAUSE && !s.Paused {
			s.Paused = true
			r.pause = now
		}
		if c.Type == pb.Kind_RESUME && s.Paused {
			r.paused += now.Sub(r.pause)
			s.Paused = false
		}
		return ""
	}
	if s.Paused || m.State != player.Active {
		return "inactive"
	}
	if c.Type == pb.Kind_SPECTATE {
		m.Move(player.Spectating)
		return ""
	}
	t := r.elapsed(now)
	if t < m.NextAction {
		return "cooldown"
	}
	if c.Type == pb.Kind_COLLECT {
		if !r.Mode.Collect(s, m.Player) {
			return "token_unavailable"
		}
		m.NextToken = t + 10*time.Second
		if max(s.Red, s.Blue) >= s.Settings.Limit {
			r.finish(now)
		}
		return ""
	}
	if c.Type == pb.Kind_RECHARGE {
		m.Energy = 10
		m.NextAction = t + 1500*time.Millisecond
		return ""
	}
	if c.Type != pb.Kind_TAG_REQUEST {
		return "invalid_command"
	}
	if m.Energy == 0 {
		return "recharge_required"
	}
	m.Energy--
	m.Attempts++
	m.NextAction = t + 350*time.Millisecond
	var target *player.Member
	for _, p := range r.Members {
		if p.Marker == c.Marker {
			target = p
			break
		}
	}
	if target == nil || target == m || target.State != player.Active {
		return "invalid_marker"
	}
	if target.Team == m.Team && r.Mode.Support(m.Player, target.Player) {
		return ""
	}
	if target.Team == m.Team && !s.Settings.FriendlyFire {
		return "same_team"
	}
	if target.Protected > t {
		return "protected"
	}
	m.Tags++
	target.Health -= 25
	if target.Health == 0 {
		target.Move(player.Eliminated)
		target.Revive = t + 10*time.Second
		target.Respawn = 10
		r.Mode.Point(s, target.Player)
		if target.Team != m.Team {
			m.Eliminations++
		}
		if max(s.Red, s.Blue) >= s.Settings.Limit {
			r.finish(now)
		}
	}
	return ""
}
func (r *Room) Result() *pb.Result {
	s := r.State
	v := &pb.Result{Mode: s.Settings.Mode, MatchId: r.ID, Red: s.Red, Blue: s.Blue, Mvp: s.Mvp}
	for _, p := range s.Players {
		v.Players = append(v.Players, &pb.Participant{Assists: p.Assists, Tokens: p.Tokens, Id: p.Id, Team: p.Team, Attempts: p.Attempts, Tags: p.Tags, Eliminations: p.Eliminations})
	}
	return v
}
