package transport

import (
	"context"
	"net/http"
	"sync"
	"sync/atomic"
	"time"

	"github.com/coder/websocket"
	"github.com/google/uuid"
	"github.com/malika1234m/AR-strike/services/game-server-go/internal/lobby"
	"github.com/malika1234m/AR-strike/services/game-server-go/internal/validation"
	pb "github.com/malika1234m/AR-strike/services/game-server-go/internal/wire"
	"github.com/redis/go-redis/v9"
	"google.golang.org/protobuf/encoding/protojson"
)

type Gateway struct {
	open  atomic.Int64
	Root  context.Context
	Hub   *lobby.Hub
	API   string
	Key   []byte
	Cache *redis.Client
}

var limit = redis.NewScript(`local n=redis.call('incr',KEYS[1]); if n==1 then redis.call('expire',KEYS[1],10) end; return n`)
var release = redis.NewScript(`if redis.call('get',KEYS[1])==ARGV[1] then return redis.call('del',KEYS[1]) end; return 0`)
var renew = redis.NewScript(`if redis.call('get',KEYS[1])==ARGV[1] then return redis.call('expire',KEYS[1],40) end; return 0`)

func (g *Gateway) ServeHTTP(w http.ResponseWriter, r *http.Request) {
	if g.open.Add(1) > 4096 {
		g.open.Add(-1)
		http.Error(w, "busy", 503)
		return
	}
	defer g.open.Add(-1)
	conn, e := websocket.Accept(w, r, nil)
	if e != nil {
		return
	}
	defer conn.CloseNow()
	conn.SetReadLimit(4096)
	ctx, cancel := context.WithCancel(g.Root)
	defer cancel()
	out := make(chan []byte, 32)
	var mu sync.Mutex
	var sent, seq uint32
	send := func(ev *pb.Event) {
		mu.Lock()
		defer mu.Unlock()
		sent++
		ev.Version = 1
		ev.EventId = uuid.NewString()
		ev.Seq = sent
		ev.ServerTime = time.Now().UTC().Format(time.RFC3339Nano)
		body, err := (protojson.MarshalOptions{EmitDefaultValues: true}).Marshal(ev)
		if err != nil {
			cancel()
			return
		}
		select {
		case out <- body:
		default:
			cancel()
		}
	}
	go func() {
		defer cancel()
		for {
			select {
			case <-ctx.Done():
				return
			case body := <-out:
				timeout, stop := context.WithTimeout(ctx, 3*time.Second)
				err := conn.Write(timeout, websocket.MessageText, body)
				stop()
				if err != nil {
					return
				}
			}
		}
	}()
	var peer *lobby.Peer
	var actor *lobby.Actor
	var expires, window, lastLease time.Time
	var leaseKey, leaseID, access string
	var lastCheck time.Time
	budget := 0
	authBy := time.Now().Add(5 * time.Second)
	for {
		deadline := authBy
		if peer != nil {
			deadline = time.Now().Add(25 * time.Second)
			if expires.Before(deadline) {
				deadline = expires
			}
		}
		read, stop := context.WithDeadline(ctx, deadline)
		kind, body, err := conn.Read(read)
		stop()
		if err != nil || kind != websocket.MessageText {
			return
		}
		now := time.Now()
		if now.Sub(window) >= time.Second {
			window = now
			budget = 25
		}
		budget--
		if budget < 0 {
			return
		}
		c := &pb.Command{}
		if protojson.Unmarshal(body, c) != nil || c.Version != 1 || c.Seq <= seq || len(c.EventId) < 1 || len(c.EventId) > 64 {
			id := c.EventId
			if len(id) > 64 {
				id = ""
			}
			send(&pb.Event{Type: pb.Kind_ERROR, Error: "invalid_or_replayed", ReplyTo: id})
			continue
		}
		seq = c.Seq
		fail := func(reason string) { send(&pb.Event{Type: pb.Kind_ERROR, ReplyTo: c.EventId, Error: reason}) }
		if peer == nil {
			claims, ok := validation.Verify(c.Token, g.Key)
			if c.Type != pb.Kind_AUTHENTICATE || !ok || !g.active(ctx, c.Token) {
				fail("invalid_session")
				continue
			}
			leaseKey = "presence:" + claims.Subject
			leaseID = uuid.NewString()
			if !g.Cache.SetNX(ctx, leaseKey, leaseID, 40*time.Second).Val() {
				fail("session_in_use")
				continue
			}
			defer func() {
				cancel()
				cleanup, done := context.WithTimeout(context.Background(), time.Second)
				defer done()
				release.Run(cleanup, g.Cache, []string{leaseKey}, leaseID)
			}()
			g.Hub.Metrics.Online.Add(1)
			defer g.Hub.Metrics.Online.Add(-1)
			lastLease = now
			expires = claims.ExpiresAt.Time
			access = c.Token
			lastCheck = now

			peer = &lobby.Peer{ID: claims.Subject, Name: claims.Name, Done: ctx.Done(), Send: send, Close: cancel}
			send(&pb.Event{Type: c.Type, PlayerId: peer.ID, ReplyTo: c.EventId})
			continue
		}
		if !now.Before(expires) {
			return
		}
		if now.Sub(lastCheck) > time.Minute {
			if !g.active(ctx, access) {
				return
			}
			lastCheck = now
		}
		if now.Sub(lastLease) > 10*time.Second {
			if renew.Run(ctx, g.Cache, []string{leaseKey}, leaseID).Val() != int64(1) {
				return
			}
			lastLease = now
		}
		switch c.Type {
		case pb.Kind_AUTHENTICATE:
			claims, ok := validation.Verify(c.Token, g.Key)
			if !ok || claims.Subject != peer.ID || !g.active(ctx, c.Token) {
				fail("invalid_session")
				return
			}
			expires = claims.ExpiresAt.Time
			access = c.Token
			lastCheck = now
			send(&pb.Event{Type: pb.Kind_HEARTBEAT, ReplyTo: c.EventId})
		case pb.Kind_HEARTBEAT:
			send(&pb.Event{Type: c.Type, ReplyTo: c.EventId})
		case pb.Kind_LOBBY_CREATE, pb.Kind_LOBBY_JOIN, pb.Kind_RECONNECT:
			if actor != nil {
				fail("already_joined")
				continue
			}
			count, err := limit.Run(ctx, g.Cache, []string{"join:" + peer.ID}).Int()
			if err != nil || count > 10 {
				fail("rate_limited")
				continue
			}
			a, reason := g.Hub.Find(ctx, c)
			if reason != "" && c.Type == pb.Kind_LOBBY_CREATE {
				g.Hub.Metrics.CreateFailures.Add(1)
			}
			if reason != "" {
				fail(reason)
				continue
			}
			if a.Do(ctx, peer, c) {
				actor = a
			}
		default:
			if actor == nil {
				fail("join_first")
				continue
			}
			if actor.Do(ctx, peer, c) && c.Type == pb.Kind_LOBBY_LEAVE {
				actor = nil
			}
		}
	}
}

func (g *Gateway) active(ctx context.Context, token string) bool {
	ctx, cancel := context.WithTimeout(ctx, 3*time.Second)
	defer cancel()
	req, err := http.NewRequestWithContext(ctx, "GET", g.API+"/api/v1/session", nil)
	if err != nil {
		return false
	}
	req.Header.Set("Authorization", "Bearer "+token)
	resp, err := http.DefaultClient.Do(req)
	if err != nil {
		return false
	}
	resp.Body.Close()
	return resp.StatusCode == http.StatusNoContent
}
