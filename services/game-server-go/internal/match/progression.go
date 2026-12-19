package match

import (
	"time"

	"github.com/malika1234m/AR-strike/services/game-server-go/internal/player"
	pb "github.com/malika1234m/AR-strike/services/game-server-go/internal/wire"
)

type FreeForAll struct{ TeamDeathmatch }
type GunGame struct{ FreeForAll }
type SearchDestroy struct{ TeamDeathmatch }

func solo(mode string) bool                          { return mode == "FFA" || mode == "GUN" }
func (FreeForAll) Point(*pb.Snapshot, *pb.Player)    {}
func (SearchDestroy) Point(*pb.Snapshot, *pb.Player) {}
func (FreeForAll) Winner(s *pb.Snapshot) string {
	best, winner := int32(-1), "DRAW"
	for _, p := range s.Players {
		if p.Eliminations > best {
			best, winner = p.Eliminations, p.Id
		} else if p.Eliminations == best {
			winner = "DRAW"
		}
	}
	return winner
}

// Five arcade emitters. Advance once for each elimination, including the final stage.
type emitter struct {
	name               string
	damage, recoveryMS int32
}

var ladder = [...]emitter{
	{"Pulse", 25, 350},
	{"Ripple", 20, 230},
	{"Prism", 34, 500},
	{"Nova", 50, 850},
	{"Spark", 15, 190},
}

func equip(p *pb.Player, mode string) {
	item := ladder[0]
	if mode == "GUN" {
		item = ladder[min(int(p.Eliminations), len(ladder)-1)]
	}
	p.Blaster, p.Damage, p.RecoveryMs = item.name, item.damage, item.recoveryMS
}

// Time is match time. Pauses don't heal and tick cadence doesn't change the rate.
func heal(m *player.Member, t time.Duration) {
	m.HealIn = 0
	if m.State != player.Active || m.Health <= 0 || m.Health >= 100 || m.NextHeal == 0 {
		return
	}
	if t >= m.NextHeal {
		steps := 1 + (t-m.NextHeal)/time.Second
		m.Health = min(100, m.Health+int32(steps)*10)
		m.NextHeal += steps * time.Second
	}
	if m.Health < 100 {
		m.HealIn = left(m.NextHeal - t)
	}
}

func (r *Room) damage(m, target *player.Member, t time.Duration, now time.Time) {
	s := r.State
	if s.OperatorId == target.Id {
		r.cancelAction()
	}
	m.Tags++
	target.Health = max(0, target.Health-m.Damage)
	if target.Health > 0 {
		target.NextHeal = t + 5*time.Second
		target.HealIn = 5
		return
	}
	target.Move(player.Eliminated)
	target.NextHeal, target.HealIn, target.Boost = 0, 0, false
	if s.Settings.Mode != "SND" {
		target.Respawn = s.Settings.RespawnSeconds
		target.Revive = t + time.Duration(target.Respawn)*time.Second
	}
	if solo(s.Settings.Mode) || target.Team != m.Team {
		m.Eliminations++
	}
	r.Mode.Point(s, target.Player)
	switch s.Settings.Mode {
	case "SND":
		r.checkSides(t, now)
	case "FFA", "GUN":
		if m.Eliminations >= s.Settings.Limit {
			r.finish(now)
			return
		}
		if s.Settings.Mode == "GUN" {
			equip(m.Player, "GUN")
			m.Energy = 10
		}
	default:
		if max(s.Red, s.Blue) >= s.Settings.Limit {
			r.finish(now)
		}
	}
}
