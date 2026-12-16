package lobby

import (
	"context"
	"crypto/rand"
	"encoding/base32"
	"github.com/malika1234m/AR-strike/services/game-server-go/internal/telemetry"
	"sync"
	"time"

	"github.com/malika1234m/AR-strike/services/game-server-go/internal/match"
	pb "github.com/malika1234m/AR-strike/services/game-server-go/internal/wire"
	"github.com/redis/go-redis/v9"
)

type Peer struct {
	ID, Name string
	Done     <-chan struct{}
	Send     func(*pb.Event)
	Close    func()
}
type Request struct {
	From *Peer
	Cmd  *pb.Command
	Ack  chan bool
}
type Actor struct {
	inbox chan Request
	done  chan struct{}
}

func (a *Actor) Do(ctx context.Context, p *Peer, c *pb.Command) bool {
	req := Request{p, c, make(chan bool, 1)}
	select {
	case a.inbox <- req:
	case <-a.done:
		return false
	case <-ctx.Done():
		return false
	default:
		p.Send(&pb.Event{Type: pb.Kind_ERROR, Error: "busy", ReplyTo: c.EventId})
		return false
	}
	select {
	case ok := <-req.Ack:
		return ok
	case <-ctx.Done():
		return false
	case <-a.done:
		return false
	}
}

type Hub struct {
	Metrics  telemetry.Metrics
	Results  chan *pb.Result
	ctx      context.Context
	cache    *redis.Client
	node     string
	interval time.Duration
	mu       sync.RWMutex
	rooms    map[string]*Actor
}

func New(ctx context.Context, cache *redis.Client, node string, interval time.Duration) *Hub {
	return &Hub{Results: make(chan *pb.Result, 1024), ctx: ctx, cache: cache, node: node, interval: interval, rooms: map[string]*Actor{}}
}
func (h *Hub) Find(ctx context.Context, c *pb.Command) (*Actor, string) {
	if c.Type != pb.Kind_LOBBY_CREATE {
		if len(c.Code) != 8 {
			return nil, "invalid_code"
		}
		h.mu.RLock()
		a := h.rooms[c.Code]
		h.mu.RUnlock()
		if a == nil {
			return nil, "room_unavailable"
		}
		return a, ""
	}
	settings, ok := match.Settings(c.Settings)
	if !ok {
		return nil, "invalid_settings"
	}
	var data [5]byte
	if _, err := rand.Read(data[:]); err != nil {
		return nil, "unavailable"
	}
	code := base32.StdEncoding.EncodeToString(data[:])
	if !h.cache.SetNX(ctx, "room:"+code, h.node, 2*time.Hour).Val() {
		return nil, "try_again"
	}
	h.mu.Lock()
	defer h.mu.Unlock()
	if len(h.rooms) >= 1024 || h.rooms[code] != nil {
		return nil, "busy"
	}
	a := &Actor{make(chan Request, 64), make(chan struct{})}
	h.rooms[code] = a
	go h.run(a, match.New(code, settings, time.Now()))
	return a, ""
}

// Only this goroutine accesses the room. Send serializes before returning.
func (h *Hub) run(a *Actor, r *match.Room) {
	peers := map[string]*Peer{}
	defer func() {
		h.Metrics.Drop(r.ID)
		close(a.done)
		for _, p := range peers {
			p.Close()
		}
		h.mu.Lock()
		delete(h.rooms, r.State.Code)
		h.mu.Unlock()
		h.cache.Del(h.ctx, "room:"+r.State.Code)
	}()
	tick := time.NewTicker(h.interval)
	defer tick.Stop()
	published := false
	broadcast := func(reply string) {
		h.Metrics.Put(r.ID, len(peers), r.State)
		if !published && r.State.Phase == match.Completed {
			select {
			case h.Results <- r.Result():
				published = true
			default:
			}
		}
		for _, p := range peers {
			kind := pb.Kind_MATCH_STATE
			if r.State.Phase == match.Completed {
				kind = pb.Kind_MATCH_FINISHED
			}
			p.Send(&pb.Event{Type: kind, MatchId: r.ID, Snapshot: r.State, ReplyTo: reply})
		}
	}
	cleanup := func(now time.Time) {
		for id, p := range peers {
			select {
			case <-p.Done:
				r.Leave(id, false, now)
				delete(peers, id)
			default:
			}
		}
	}
	for {
		select {
		case <-h.ctx.Done():
			return
		case <-tick.C:
			now := time.Now()
			cleanup(now)
			r.Tick(now)
			broadcast("")
			if r.State.Phase == match.Closed {
				return
			}
		case req := <-a.inbox:
			p, c := req.From, req.Cmd
			now := time.Now()
			cleanup(now)
			var problem string
			switch c.Type {
			case pb.Kind_LOBBY_CREATE, pb.Kind_LOBBY_JOIN, pb.Kind_RECONNECT:
				problem = r.Join(p.ID, p.Name, c.Type == pb.Kind_RECONNECT, now)
				if problem == "" {
					peers[p.ID] = p
				}
			case pb.Kind_LOBBY_LEAVE:
				if peers[p.ID] != p || c.MatchId != r.ID {
					problem = "unauthorized"
				} else {
					r.Leave(p.ID, true, now)
					delete(peers, p.ID)
					p.Send(&pb.Event{Type: c.Type, ReplyTo: c.EventId, MatchId: r.ID})
				}
			default:
				if peers[p.ID] != p {
					problem = "unauthorized"
				} else {
					problem = r.Apply(p.ID, c, now)
				}
			}
			if problem != "" {
				kind := pb.Kind_ERROR
				if c.Type == pb.Kind_TAG_REQUEST {
					kind = pb.Kind_TAG_REJECTED
				}
				p.Send(&pb.Event{Type: kind, Error: problem, ReplyTo: c.EventId, MatchId: r.ID})
			} else {
				if c.Type == pb.Kind_TAG_REQUEST {
					p.Send(&pb.Event{Type: pb.Kind_TAG_ACCEPTED, MatchId: r.ID, ReplyTo: c.EventId, Snapshot: r.State})
				}
				broadcast(c.EventId)
			}
			h.Metrics.Record(now, problem != "")
			req.Ack <- problem == ""
		}
	}
}
