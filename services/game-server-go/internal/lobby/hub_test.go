package lobby

import (
	"context"
	"sync"
	"testing"
	"time"

	"github.com/google/uuid"
	"github.com/malika1234m/AR-strike/services/game-server-go/internal/match"
	pb "github.com/malika1234m/AR-strike/services/game-server-go/internal/wire"
	"github.com/redis/go-redis/v9"
)

// Exercise the real bounded actor under concurrent producers. No discovery
// call is required since this test holds a direct reference to the actor.
func TestConcurrentJoinAndReady(t *testing.T) {
	ctx, cancel := context.WithTimeout(context.Background(), 5*time.Second)
	defer cancel()
	cache := redis.NewClient(&redis.Options{Addr: "127.0.0.1:1", MaxRetries: -1})
	defer cache.Close()
	h := New(ctx, cache, "test", time.Second)
	cfg, _ := match.Settings(&pb.Settings{Capacity: 16})
	room := match.New("TESTROOM", cfg, time.Now())
	actor := &Actor{inbox: make(chan Request, 64), done: make(chan struct{})}
	go h.run(actor, room)
	ready := make(chan bool, 1)
	var wg sync.WaitGroup
	for range 16 {
		wg.Go(func() {
			id := uuid.NewString()
			peer := &Peer{ID: id, Name: id, Done: ctx.Done(), Close: func() {}, Send: func(ev *pb.Event) {
				if ev.Snapshot.GetPhase() == match.Ready {
					select {
					case ready <- true:
					default:
					}
				}
			}}
			if !actor.Do(ctx, peer, &pb.Command{Type: pb.Kind_LOBBY_JOIN}) {
				t.Error("join failed")
				return
			}
			if !actor.Do(ctx, peer, &pb.Command{Type: pb.Kind_PLAYER_READY, MatchId: room.ID, EventId: uuid.NewString(), Consent: true, ArenaSafe: true, Ready: true}) {
				t.Error("ready failed")
			}
		})
	}
	wg.Wait()
	select {
	case <-ready:
	case <-ctx.Done():
		t.Error("never ready")
	}
	cancel()
	<-actor.done
}
