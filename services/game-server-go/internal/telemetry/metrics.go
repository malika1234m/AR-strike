package telemetry

import (
	"context"
	"encoding/json"
	"fmt"
	"github.com/google/uuid"
	pb "github.com/malika1234m/AR-strike/services/game-server-go/internal/wire"
	"github.com/redis/go-redis/v9"
	"net/http"
	"runtime"
	"strings"
	"sync"
	"sync/atomic"
	"time"
)

type View struct {
	ID        string `json:"id"`
	Phase     string `json:"phase"`
	Connected int    `json:"connected"`
	Capacity  int32  `json:"capacity"`
	Limit     int32  `json:"limit"`
	Seconds   int32  `json:"seconds"`
	Paused    bool   `json:"paused"`
}
type Metrics struct {
	rooms                                   sync.Map
	Cache                                   *redis.Client
	Node                                    string
	Restored, StoreFailures, CreateFailures atomic.Int64
	commands, failures, elapsed             atomic.Int64
	Online                                  atomic.Int64
}

func (m *Metrics) Put(id string, n int, s *pb.Snapshot) {
	m.rooms.Store(id, View{id, s.Phase, n, s.Settings.Capacity, s.Settings.Limit, s.Settings.Seconds, s.Paused})
}
func (m *Metrics) Drop(id string) { m.rooms.Delete(id) }
func (m *Metrics) Record(start time.Time, failed bool) {
	m.elapsed.Add(time.Since(start).Nanoseconds())
	m.commands.Add(1)
	if failed {
		m.failures.Add(1)
	}
}
func (m *Metrics) list() []View {
	data := []View{}
	m.rooms.Range(func(_, v any) bool { data = append(data, v.(View)); return true })
	return data
}
func (m *Metrics) Live(w http.ResponseWriter, r *http.Request) {
	w.Header().Set("Content-Type", "application/json")
	n := float64(max(1, m.commands.Load()))
	var mem runtime.MemStats
	runtime.ReadMemStats(&mem)
	queue, used, ok := m.cache(r.Context())
	json.NewEncoder(w).Encode(map[string]any{"redis": ok, "queue": queue, "redisBytes": used, "heap": mem.HeapAlloc, "gc": mem.NumGC, "routines": runtime.NumGoroutine(), "restored": m.Restored.Load(), "storeFailures": m.StoreFailures.Load(), "rooms": m.list(), "online": m.Online.Load(), "latency": float64(m.elapsed.Load()) / n / 1e6, "rejections": float64(m.failures.Load()) / n, "commands": m.commands.Load()})
}
func (m *Metrics) Prometheus(w http.ResponseWriter, r *http.Request) {
	w.Header().Set("Content-Type", "text/plain; version=0.0.4")
	var mem runtime.MemStats
	runtime.ReadMemStats(&mem)
	queue, used, ok := m.cache(r.Context())
	healthy := 0
	if ok {
		healthy = 1
	}
	fmt.Fprintf(w, "strike_go_heap_bytes %d\nstrike_goroutines %d\nstrike_go_gc_total %d\nstrike_redis_up %d\nstrike_redis_bytes %d\nstrike_result_queue %d\nstrike_store_failures_total %d\nstrike_reconnections_total %d\nstrike_create_failures_total %d\n", mem.HeapAlloc, runtime.NumGoroutine(), mem.NumGC, healthy, used, queue, m.StoreFailures.Load(), m.Restored.Load(), m.CreateFailures.Load())
	fmt.Fprintf(w, "strike_connected %d\nstrike_rooms %d\nstrike_commands_total %d\nstrike_rejections_total %d\nstrike_processing_seconds_total %f\n", m.Online.Load(), len(m.list()), m.commands.Load(), m.failures.Load(), float64(m.elapsed.Load())/1e9)
}

func (m *Metrics) cache(parent context.Context) (int64, int64, bool) {
	ctx, cancel := context.WithTimeout(parent, 500*time.Millisecond)
	defer cancel()
	queue, err := m.Cache.LLen(ctx, "results:"+m.Node).Result()
	if err != nil {
		return -1, 0, false
	}
	info, err := m.Cache.Info(ctx, "memory").Result()
	var used int64
	for _, line := range strings.Split(info, "\n") {
		if strings.HasPrefix(line, "used_memory:") {
			fmt.Sscanf(line, "used_memory:%d", &used)
			break
		}
	}
	return queue, used, err == nil
}

// Only the private API network may call this route. The API chooses mutual friend IDs.
func (m *Metrics) Presence(w http.ResponseWriter, r *http.Request) {
	var ids []string
	if json.NewDecoder(http.MaxBytesReader(w, r.Body, 8192)).Decode(&ids) != nil || len(ids) > 100 {
		http.Error(w, "invalid list", 400)
		return
	}
	keys := make([]string, 0, len(ids))
	online := []string{}
	for _, id := range ids {
		if uuid.Validate(id) != nil {
			http.Error(w, "invalid id", 400)
			return
		}
		keys = append(keys, "presence:"+id)
	}
	if len(keys) > 0 {
		found, err := m.Cache.MGet(r.Context(), keys...).Result()
		if err != nil {
			http.Error(w, "unavailable", 503)
			return
		}
		for i, value := range found {
			if value != nil {
				online = append(online, ids[i])
			}
		}
	}
	w.Header().Set("Content-Type", "application/json")
	json.NewEncoder(w).Encode(online)
}
