package telemetry

import (
	"encoding/json"
	"fmt"
	pb "github.com/malika1234m/AR-strike/services/game-server-go/internal/wire"
	"net/http"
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
	rooms                       sync.Map
	commands, failures, elapsed atomic.Int64
	Online                      atomic.Int64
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
	json.NewEncoder(w).Encode(map[string]any{"rooms": m.list(), "online": m.Online.Load(), "latency": float64(m.elapsed.Load()) / n / 1e6, "rejections": float64(m.failures.Load()) / n, "commands": m.commands.Load()})
}
func (m *Metrics) Prometheus(w http.ResponseWriter, r *http.Request) {
	w.Header().Set("Content-Type", "text/plain; version=0.0.4")
	fmt.Fprintf(w, "strike_connected %d\nstrike_rooms %d\nstrike_commands_total %d\nstrike_rejections_total %d\nstrike_processing_seconds_total %f\n", m.Online.Load(), len(m.list()), m.commands.Load(), m.failures.Load(), float64(m.elapsed.Load())/1e9)
}
