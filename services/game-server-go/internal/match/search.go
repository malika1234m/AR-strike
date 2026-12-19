package match

import (
	"time"

	"github.com/malika1234m/AR-strike/services/game-server-go/internal/player"
	pb "github.com/malika1234m/AR-strike/services/game-server-go/internal/wire"
)

// A and B are virtual lobby objectives. No location or camera data is sent.
func (r *Room) beginRound(t time.Duration) {
	s := r.State
	s.Round++
	s.Intermission = false
	s.Attackers = "RED"
	if s.Round%2 == 0 {
		s.Attackers = "BLUE"
	}
	s.RoundReason, s.RoundWinner, s.PlantedSite = "", "", ""
	r.cancelAction()
	r.roundEnd = t + time.Duration(s.Settings.Seconds)*time.Second
	s.Remaining = s.Settings.Seconds
	for _, m := range r.Members {
		switch m.State {
		case player.Spectating:
			continue
		case player.Disconnected:
			if m.Previous == player.Spectating {
				continue
			}
			m.Previous = player.Active
		case player.Eliminated:
			m.Move(player.Respawning)
			m.Move(player.Active)
		case player.Ready:
			m.Move(player.Active)
		}
		m.Health, m.Energy = 100, 10
		m.HealIn, m.NextHeal, m.NextAction = 0, 0, 0
		equip(m.Player, s.Settings.Mode)
	}
}

func (r *Room) cancelAction() {
	s := r.State
	s.OperatorId, s.ActionSite, s.ActionRemaining = "", "", 0
	r.actionEnd = 0
}

func (r *Room) interact(m *player.Member, c *pb.Command, t time.Duration) string {
	s := r.State
	if s.Settings.Mode != "SND" {
		return "wrong_mode"
	}
	if s.OperatorId != "" {
		return "objective_busy"
	}
	if c.Site != "A" && c.Site != "B" {
		return "invalid_site"
	}
	duration := 3 * time.Second
	if c.Type == pb.Kind_PLANT {
		if m.Team != s.Attackers || s.PlantedSite != "" {
			return "cannot_plant"
		}
	} else {
		if m.Team == s.Attackers || s.PlantedSite != c.Site {
			return "cannot_defuse"
		}
		duration = 4 * time.Second
	}
	if t+duration >= r.roundEnd {
		return "too_late"
	}
	s.OperatorId, s.ActionSite, s.ActionRemaining = m.Id, c.Site, left(duration)
	r.actionEnd = t + duration
	return ""
}

func defenders(attackers string) string {
	if attackers == "RED" {
		return "BLUE"
	}
	return "RED"
}

func (r *Room) award(team, reason string, t time.Duration, now time.Time) {
	s := r.State
	r.cancelAction()
	s.RoundWinner, s.RoundReason = team, reason
	if team == "RED" {
		s.Red++
	} else {
		s.Blue++
	}
	if max(s.Red, s.Blue) >= s.Settings.Limit {
		r.finish(now)
		return
	}
	s.Intermission = true
	r.roundEnd = t + 5*time.Second
	s.Remaining = 5
}

// Respect the reconnect grace period, but never revive an eliminated player
// on reconnect. After a plant the objective stays live even without attackers.
func (r *Room) checkSides(t time.Duration, now time.Time) {
	s := r.State
	attack, defend := false, false
	for _, m := range r.Members {
		if m.State != player.Active && !(m.State == player.Disconnected && m.Previous == player.Active && now.Sub(m.Offline) <= 45*time.Second) {
			continue
		}
		if m.Team == s.Attackers {
			attack = true
		} else {
			defend = true
		}
	}
	if !defend && (attack || s.PlantedSite != "") {
		r.award(s.Attackers, "Defenders out", t, now)
	} else if !attack && s.PlantedSite == "" && defend {
		r.award(defenders(s.Attackers), "Attackers out", t, now)
	}
}

func (r *Room) advanceRound(t time.Duration, now time.Time) {
	s := r.State
	if s.Paused {
		return
	}
	s.Remaining = left(r.roundEnd - t)
	if s.Intermission {
		if t < r.roundEnd {
			return
		}
		r.beginRound(t)
	}
	if s.OperatorId != "" {
		s.ActionRemaining = left(r.actionEnd - t)
		if t >= r.actionEnd {
			if s.PlantedSite != "" {
				r.award(defenders(s.Attackers), "Defused", t, now)
				return
			}
			s.PlantedSite = s.ActionSite
			r.roundEnd = r.actionEnd + 30*time.Second
			r.cancelAction()
			s.Remaining = left(r.roundEnd - t)
		}
	}
	if t >= r.roundEnd {
		if s.PlantedSite != "" {
			r.award(s.Attackers, "Site captured", t, now)
		} else {
			r.award(defenders(s.Attackers), "Time expired", t, now)
		}
		return
	}
	r.checkSides(t, now)
	if s.Intermission || s.Phase != Playing {
		return
	}
	for _, m := range r.Members {
		heal(m, t)
	}
}
