package match

import (
	"github.com/google/uuid"
	pb "github.com/malika1234m/AR-strike/services/game-server-go/internal/wire"
	"testing"
	"time"
)

var base = time.Unix(100, 0)

func run(t *testing.T, r *Room, id string, kind pb.Kind, offset time.Duration, marker, want string) {
	t.Helper()
	got := r.Apply(id, &pb.Command{MatchId: r.ID, EventId: uuid.NewString(), Type: kind, Marker: marker, Ready: true, Consent: true, ArenaSafe: true}, base.Add(offset))
	if got != want {
		t.Fatalf("%s: got %q want %q", kind, got, want)
	}
}
func setup(t *testing.T) *Room {
	cfg, _ := Settings(&pb.Settings{RespawnSeconds: 10})
	r := New("code", cfg, base)
	for _, id := range []string{"a", "b"} {
		if reason := r.Join(id, id, false, base); reason != "" {
			t.Fatal(reason)
		}
		run(t, r, id, pb.Kind_PLAYER_READY, 0, "", "")
	}
	run(t, r, "a", pb.Kind_MATCH_START, 0, "", "")
	r.Tick(base.Add(3 * time.Second))
	return r
}
func TestLifecycle(t *testing.T) {
	r := setup(t)
	a, b := r.Members["a"], r.Members["b"]
	for i := 3; i <= 6; i++ {
		run(t, r, "a", pb.Kind_TAG_REQUEST, time.Duration(i)*time.Second, b.Marker, "")
	}
	if b.State != "ELIMINATED" || b.Health != 0 || a.Energy != 6 || r.State.Red != 1 {
		t.Fatal(r.State)
	}
	run(t, r, "b", pb.Kind_TAG_REQUEST, 7*time.Second, a.Marker, "inactive")
	run(t, r, "a", pb.Kind_TAG_REQUEST, 7*time.Second, b.Marker, "invalid_marker")
	if b.State != "RESPAWNING" || b.Respawn != 9 || r.State.Red != 1 {
		t.Fatal(b)
	}
	run(t, r, "a", pb.Kind_PAUSE, 8*time.Second, "", "")
	run(t, r, "a", pb.Kind_RESUME, 18*time.Second, "", "")
	r.Tick(base.Add(25 * time.Second))
	if b.Respawn != 1 {
		t.Fatal(b)
	}
	run(t, r, "a", pb.Kind_TAG_REQUEST, 26*time.Second, b.Marker, "protected")
	if b.Health != 100 || b.State != "ACTIVE" {
		t.Fatal(b)
	}
	run(t, r, "a", pb.Kind_TAG_REQUEST, 29*time.Second, b.Marker, "")
	r.Tick(base.Add(613 * time.Second))
	if r.State.Winner != "RED" || r.State.Phase != Completed {
		t.Fatal(r.State)
	}
}
func TestReplayMigrationAndDraw(t *testing.T) {
	r := setup(t)
	now := base.Add(4 * time.Second)
	c := &pb.Command{Type: pb.Kind_TAG_REQUEST, EventId: "key", MatchId: r.ID, Marker: r.Members["b"].Marker}
	if r.Apply("a", c, now) != "" || r.Apply("a", c, now) != "duplicate" {
		t.Fatal("duplicate not rejected")
	}
	r.Leave("a", false, now)
	if r.State.Host != "b" || r.Join("a", "a", true, now) != "" || r.Members["a"].Energy != 9 {
		t.Fatal(r.State)
	}
	if r.Apply("a", c, now) != "duplicate" {
		t.Fatal("replay after reconnect")
	}
	r.Tick(base.Add(603 * time.Second))
	if r.State.Winner != "DRAW" {
		t.Fatal(r.State)
	}
}
func TestLimits(t *testing.T) {
	for _, v := range []struct {
		n  int32
		ok bool
	}{{0, true}, {1, false}, {2, true}, {16, true}, {17, false}} {
		if _, ok := Settings(&pb.Settings{Capacity: v.n}); ok != v.ok {
			t.Fatal(v)
		}
	}
	r := setup(t)
	run(t, r, "a", pb.Kind_TAG_REQUEST, 3*time.Second, "unknown", "invalid_marker")
	run(t, r, "a", pb.Kind_TAG_REQUEST, 3*time.Second, "unknown", "cooldown")
	run(t, r, "a", pb.Kind_RECHARGE, 4*time.Second, "", "")
	if r.Members["a"].Energy != 10 {
		t.Fatal(r.State)
	}
}
func TestConcurrentRooms(t *testing.T) {
	for i := 0; i < 40; i++ {
		t.Run("isolated", func(t *testing.T) {
			t.Parallel()
			r := setup(t)
			if r.State.Phase != Playing {
				t.Fatal(r.State)
			}
		})
	}
}
