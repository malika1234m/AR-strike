package match

import (
	"testing"
	"time"

	"github.com/google/uuid"
	"github.com/malika1234m/AR-strike/services/game-server-go/internal/player"
	pb "github.com/malika1234m/AR-strike/services/game-server-go/internal/wire"
)

func matchWith(t *testing.T, cfg *pb.Settings, ids ...string) *Room {
	t.Helper()
	settings, ok := Settings(cfg)
	if !ok {
		t.Fatal("settings rejected", cfg)
	}
	r := New("game", settings, base)
	for _, id := range ids {
		if err := r.Join(id, id, false, base); err != "" {
			t.Fatal(err)
		}
		run(t, r, id, pb.Kind_PLAYER_READY, 0, "", "")
	}
	run(t, r, ids[0], pb.Kind_MATCH_START, 0, "", "")
	r.Tick(r.start)
	return r
}

// Times below are seconds from the first playable frame.
func command(t *testing.T, r *Room, at int, id string, c *pb.Command, want string) {
	t.Helper()
	c.EventId = uuid.NewString()
	c.MatchId = r.ID
	if got := r.Apply(id, c, r.start.Add(time.Duration(at)*time.Second)); got != want {
		t.Fatalf("%ds %s %s got %q want %q", at, id, c.Type, got, want)
	}
}
func hit(t *testing.T, r *Room, at int, from, to string) {
	t.Helper()
	command(t, r, at, from, &pb.Command{Type: pb.Kind_TAG_REQUEST, Round: r.State.Round, Marker: r.Members[to].Marker}, "")
}
func tick(r *Room, at int) { r.Tick(r.start.Add(time.Duration(at) * time.Second)) }

func TestRecoveryAndCameraDowntime(t *testing.T) {
	r := matchWith(t, nil, "a", "b")
	b := r.Members["b"]
	hit(t, r, 0, "a", "b")
	tick(r, 4)
	if b.Health != 75 || b.HealIn != 1 {
		t.Fatal(b)
	}
	hit(t, r, 4, "a", "b")
	command(t, r, 6, "a", &pb.Command{Type: pb.Kind_PAUSE}, "")
	tick(r, 16)
	if b.Health != 50 || b.HealIn != 3 {
		t.Fatal(b)
	}
	command(t, r, 16, "a", &pb.Command{Type: pb.Kind_RESUME}, "")
	tick(r, 19)
	if b.Health != 60 {
		t.Fatal(b)
	}
	tick(r, 22)
	if b.Health != 90 {
		t.Fatal(b)
	}
	hit(t, r, 22, "a", "b")
	hit(t, r, 23, "a", "b")
	hit(t, r, 24, "a", "b")
	hit(t, r, 25, "a", "b")
	if b.Health != 0 || b.State != player.Eliminated || b.Respawn != 120 || b.HealIn != 0 {
		t.Fatal(b)
	}
	tick(r, 144)
	if b.State != player.Respawning || b.Health != 0 || b.Respawn != 1 {
		t.Fatal(b)
	}
	command(t, r, 144, "b", &pb.Command{Type: pb.Kind_RECHARGE}, "inactive")
	tick(r, 145)
	if b.State != player.Active || b.Health != 100 || b.Shield != 3 {
		t.Fatal(b)
	}
}

func TestSearchEliminationAndReconnect(t *testing.T) {
	r := matchWith(t, &pb.Settings{Mode: "SND", Seconds: 60, Limit: 2}, "a", "b", "c", "d")
	b := r.Members["b"]
	for i := 0; i < 4; i++ {
		hit(t, r, i, "a", "b")
	}
	r.Leave("b", false, r.start.Add(4*time.Second))
	if problem := r.Join("b", "b", true, r.start.Add(7*time.Second)); problem != "" {
		t.Fatal(problem)
	}
	tick(r, 40)
	if b.Health != 0 || b.State != player.Eliminated || b.Respawn != 0 || r.State.Red != 0 {
		t.Fatal(r.State)
	}
	command(t, r, 40, "b", &pb.Command{Type: pb.Kind_TAG_REQUEST, Round: 1}, "inactive")
	for i := 40; i < 44; i++ {
		hit(t, r, i, "c", "d")
	}
	if !r.State.Intermission || r.State.Red != 1 {
		t.Fatal(r.State)
	}
	command(t, r, 44, "a", &pb.Command{Type: pb.Kind_PLANT, Round: 1, Site: "A"}, "inactive")
	tick(r, 48)
	if r.State.Attackers != "BLUE" || b.State != player.Active || b.Health != 100 || r.State.Round != 2 {
		t.Fatal(r.State)
	}
	command(t, r, 48, "b", &pb.Command{Type: pb.Kind_PLANT, Round: 1, Site: "B"}, "wrong_round")
	tick(r, 108)
	if r.State.Winner != "RED" || r.State.RoundReason != "Time expired" || r.State.Phase != Completed {
		t.Fatal(r.State)
	}
}

func TestSearchObjectiveAndInterruptions(t *testing.T) {
	r := matchWith(t, &pb.Settings{Mode: "SND", Limit: 1}, "a", "b")
	s := r.State
	plant := &pb.Command{Type: pb.Kind_PLANT, Round: 1, Site: "A"}
	defuse := &pb.Command{Type: pb.Kind_DEFUSE, Round: 1, Site: "A"}
	command(t, r, 0, "b", plant, "cannot_plant")
	command(t, r, 0, "a", plant, "")
	command(t, r, 1, "a", &pb.Command{Type: pb.Kind_RECHARGE, Round: 1}, "channeling")
	hit(t, r, 1, "b", "a")
	if s.OperatorId != "" {
		t.Fatal("hit did not interrupt plant")
	}
	command(t, r, 2, "a", plant, "")
	command(t, r, 3, "a", &pb.Command{Type: pb.Kind_CANCEL_OBJECTIVE, Round: 1}, "")
	command(t, r, 4, "a", plant, "")
	command(t, r, 5, "a", &pb.Command{Type: pb.Kind_PAUSE}, "")
	tick(r, 15)
	if s.PlantedSite != "" || s.ActionRemaining != 2 {
		t.Fatal(s)
	}
	command(t, r, 15, "a", &pb.Command{Type: pb.Kind_RESUME}, "")
	tick(r, 17)
	if s.PlantedSite != "A" || s.Remaining != 30 {
		t.Fatal(s)
	}
	command(t, r, 17, "b", &pb.Command{Type: pb.Kind_DEFUSE, Round: 1, Site: "B"}, "cannot_defuse")
	command(t, r, 17, "b", defuse, "")
	hit(t, r, 18, "a", "b")
	if s.OperatorId != "" {
		t.Fatal("hit did not interrupt defuse")
	}
	for i := 19; i <= 22; i++ {
		hit(t, r, i, "b", "a")
	}
	if s.Phase != Playing || s.Intermission {
		t.Fatal("plant should remain active")
	}
	command(t, r, 43, "b", defuse, "too_late")
	tick(r, 47)
	if s.Winner != "RED" || s.RoundReason != "Site captured" {
		t.Fatal(s)
	}
}

func TestSearchDefuseAtDeadline(t *testing.T) {
	r := matchWith(t, &pb.Settings{Mode: "SND", Limit: 1, Seconds: 30}, "a", "b")
	command(t, r, 26, "a", &pb.Command{Type: pb.Kind_PLANT, Round: 1, Site: "B"}, "")
	command(t, r, 54, "b", &pb.Command{Type: pb.Kind_DEFUSE, Round: 1, Site: "B"}, "")
	tick(r, 60) // the first tick after the defuse also falls after the site deadline
	if r.State.Winner != "BLUE" || r.State.RoundReason != "Defused" {
		t.Fatal(r.State)
	}
}

func TestSoloScoringAndProgression(t *testing.T) {
	r := matchWith(t, &pb.Settings{Mode: "FFA", Limit: 2, Seconds: 30}, "a", "b", "c", "d")
	for i := 0; i < 4; i++ {
		hit(t, r, i, "a", "b")
		hit(t, r, i, "c", "d")
	}
	if r.State.Red != 0 || r.State.Blue != 0 || r.State.Phase != Playing {
		t.Fatal(r.State)
	}
	tick(r, 30)
	if r.State.Winner != "DRAW" {
		t.Fatal(r.State)
	}
	r = matchWith(t, &pb.Settings{Mode: "GUN"}, "a", "b", "c", "d", "e", "f")
	a := r.Members["a"]
	n := 0
	for i, id := range []string{"b", "c", "d", "e", "f"} {
		if a.Blaster != ladder[i].name || a.Energy != 10 {
			t.Fatal(a)
		}
		for r.Members[id].Health > 0 {
			hit(t, r, n, "a", id)
			n++
		}
		if r.Members[id].Health != 0 || a.Eliminations != int32(i+1) {
			t.Fatal(r.State)
		}
	}
	if r.State.Winner != "a" || r.State.Phase != Completed || r.Result().Players[0].Team != "SOLO" {
		t.Fatal(r.State)
	}
}

func TestSwitchModeBeforeStarting(t *testing.T) {
	for _, cfg := range []*pb.Settings{{Mode: "SND", RespawnSeconds: 10}, {Mode: "SND", Limit: 8}, {Mode: "FFA", FriendlyFire: true}, {Mode: "GUN", Limit: 1}, {RespawnSeconds: 9}, {RespawnSeconds: 181}} {
		if _, ok := Settings(cfg); ok {
			t.Fatal(cfg)
		}
	}
	settings, _ := Settings(nil)
	r := New("room", settings, base)
	for _, id := range []string{"a", "b", "c"} {
		r.Join(id, id, false, base)
		run(t, r, id, pb.Kind_PLAYER_READY, 0, "", "")
	}
	configure := func(mode string) {
		if err := r.Apply("a", &pb.Command{EventId: uuid.NewString(), MatchId: r.ID, Type: pb.Kind_CONFIGURE, Settings: &pb.Settings{Mode: mode}}, base); err != "" {
			t.Fatal(err)
		}
	}
	configure("FFA")
	run(t, r, "c", pb.Kind_SWITCH_TEAM, 0, "", "no_teams")
	if r.State.Phase != Waiting || r.Members["c"].Team != "SOLO" {
		t.Fatal(r.State)
	}
	configure("SND")
	if red, blue := r.counts(); red != 2 || blue != 1 {
		t.Fatal(r.State)
	}
}
