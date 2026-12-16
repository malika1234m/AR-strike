package match

import (
	pb "github.com/malika1234m/AR-strike/services/game-server-go/internal/wire"
	"testing"
	"time"
)

func TestWithdrawalAndModes(t *testing.T) {
	if _, ok := Settings(&pb.Settings{Mode: "UNKNOWN"}); ok {
		t.Fatal("unregistered mode")
	}
	cfg, _ := Settings(&pb.Settings{Mode: "ENERGY", Limit: 2})
	r := New("room", cfg, base)
	for _, id := range []string{"a", "b"} {
		r.Join(id, id, false, base)
		run(t, r, id, pb.Kind_PLAYER_READY, 0, "", "")
	}
	run(t, r, "a", pb.Kind_MATCH_START, 0, "", "")
	if r.Apply("b", &pb.Command{MatchId: r.ID, EventId: "withdraw", Type: pb.Kind_PLAYER_READY}, base.Add(time.Second)) != "" || r.State.Phase != Waiting {
		t.Fatal("withdrawal failed")
	}
	run(t, r, "b", pb.Kind_PLAYER_READY, time.Second, "", "")
	run(t, r, "a", pb.Kind_MATCH_START, time.Second, "", "")
	run(t, r, "a", pb.Kind_COLLECT, 4*time.Second, "", "")
	run(t, r, "a", pb.Kind_COLLECT, 5*time.Second, "", "token_unavailable")
	run(t, r, "a", pb.Kind_COLLECT, 14*time.Second, "", "")
	if r.State.Phase != Completed || r.State.Red != 2 || r.Result().Players[0].Tokens != 2 {
		t.Fatal(r.State)
	}
	r.Leave("b", false, base.Add(65*time.Second))
	r.Tick(base.Add(75 * time.Second))
	if r.State.Phase != Closed {
		t.Fatal("completion lifetime was extended")
	}
}
func TestMedic(t *testing.T) {
	r := setup(t)
	r.Mode = strategy("MEDIC")
	b := r.Members["b"]
	b.Team = "RED"
	b.Health = 75
	run(t, r, "a", pb.Kind_TAG_REQUEST, 4*time.Second, b.Marker, "")
	if b.Health != 100 || r.Members["a"].Assists != 1 || r.State.Red != 0 {
		t.Fatal(r.State)
	}
	run(t, r, "a", pb.Kind_TAG_REQUEST, 5*time.Second, b.Marker, "same_team")
}
