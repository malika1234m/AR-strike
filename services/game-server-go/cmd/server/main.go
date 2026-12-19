package main

import (
	"context"
	"errors"
	"github.com/malika1234m/AR-strike/services/game-server-go/internal/results"
	"log/slog"
	"net/http"
	"os"
	"os/signal"
	"syscall"
	"time"

	"github.com/malika1234m/AR-strike/services/game-server-go/internal/config"
	"github.com/malika1234m/AR-strike/services/game-server-go/internal/lobby"
	"github.com/malika1234m/AR-strike/services/game-server-go/internal/transport"
	"github.com/redis/go-redis/v9"
)

func main() {
	slog.SetDefault(slog.New(slog.NewJSONHandler(os.Stdout, nil)))
	if len(os.Args) == 2 && os.Args[1] == "probe" {
		r, e := (&http.Client{Timeout: 2 * time.Second}).Get("http://127.0.0.1:5012/health/ready")
		if e != nil || r.StatusCode != 200 {
			os.Exit(1)
		}
		r.Body.Close()
		return
	}
	ctx, stop := signal.NotifyContext(context.Background(), os.Interrupt, syscall.SIGTERM)
	defer stop()
	cache := redis.NewClient(&redis.Options{Addr: config.Value("REDIS_ADDR", "redis:6379"), MaxRetries: 1, ContextTimeoutEnabled: true})
	defer cache.Close()
	mux := http.NewServeMux()
	hub := lobby.New(ctx, cache, config.Value("INSTANCE_ID", "arena-1"), config.Interval())
	go results.Run(ctx, cache, config.Value("INSTANCE_ID", "arena-1"), config.Value("RPC_ADDR", "api:5010"), config.Secret("RPC_KEY", "/auth/rpc"))
	mux.HandleFunc("GET /metrics", hub.Metrics.Prometheus)
	hub.Metrics.Cache = cache
	hub.Metrics.Node = config.Value("INSTANCE_ID", "arena-1")
	mux.HandleFunc("GET /internal/live", hub.Metrics.Live)
	mux.HandleFunc("POST /internal/presence", hub.Metrics.Presence)
	mux.Handle("GET /ws/v1", &transport.Gateway{API: config.Value("API", "http://api:5011"), Root: ctx, Hub: hub, Key: []byte(config.Secret("JWT_KEY", "/auth/jwt")), Cache: cache})
	mux.HandleFunc("GET /health/live", func(w http.ResponseWriter, r *http.Request) { w.WriteHeader(200) })
	mux.HandleFunc("GET /health/ready", func(w http.ResponseWriter, r *http.Request) {
		c, cancel := context.WithTimeout(r.Context(), time.Second)
		defer cancel()
		if cache.Ping(c).Err() != nil {
			http.Error(w, "cache unavailable", 503)
			return
		}
		w.WriteHeader(200)
	})
	srv := &http.Server{Addr: config.Value("GAME_ADDR", ":5012"), Handler: mux, ReadHeaderTimeout: 5 * time.Second, IdleTimeout: time.Minute, MaxHeaderBytes: 8192}
	go func() {
		if e := srv.ListenAndServe(); e != nil && !errors.Is(e, http.ErrServerClosed) {
			slog.Error("listen", "error", e)
			stop()
		}
	}()
	<-ctx.Done()
	shutdown, cancel := context.WithTimeout(context.Background(), 5*time.Second)
	defer cancel()
	drained := make(chan struct{})
	go func() { hub.Wait(); close(drained) }()
	if err := srv.Shutdown(shutdown); err != nil {
		slog.Error("shutdown", "error", err)
	}
	select {
	case <-drained:
	case <-shutdown.Done():
		slog.Error("drain timeout")
	}
}
