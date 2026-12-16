package results

import (
	"context"
	"log/slog"
	"time"

	pb "github.com/malika1234m/AR-strike/services/game-server-go/internal/wire"
	"github.com/redis/go-redis/v9"
	"google.golang.org/grpc"
	"google.golang.org/grpc/credentials/insecure"
	"google.golang.org/grpc/metadata"
	"google.golang.org/protobuf/proto"
)

// A single consumer per node keeps a result in Redis until the API commits.
// Retrying the same match after an ambiguous RPC is safe.
func Run(ctx context.Context, db *redis.Client, node, address, key string, in <-chan *pb.Result) {
	conn, err := grpc.NewClient(address, grpc.WithTransportCredentials(insecure.NewCredentials()))
	if err != nil {
		slog.Error("result channel", "error", err)
		return
	}
	defer conn.Close()
	client := pb.NewResultsClient(conn)
	queue := "results:" + node
	tick := time.NewTicker(250 * time.Millisecond)
	defer tick.Stop()
	for {
		select {
		case <-ctx.Done():
			return
		case v := <-in:
			raw, err := proto.Marshal(v)
			if err != nil {
				slog.Error("encode result", "error", err)
				continue
			}
			for db.RPush(ctx, queue, raw).Err() != nil {
				slog.Error("cannot queue result", "match", v.MatchId)
				select {
				case <-ctx.Done():
					return
				case <-time.After(time.Second):
				}
			}
		case <-tick.C:
			raw, err := db.LIndex(ctx, queue, 0).Bytes()
			if err != nil {
				continue
			}
			var v pb.Result
			if proto.Unmarshal(raw, &v) != nil {
				slog.Error("unreadable result")
				continue
			}
			call, stop := context.WithTimeout(ctx, 3*time.Second)
			_, err = client.Complete(metadata.AppendToOutgoingContext(call, "x-arena-key", key), &v)
			stop()
			if err == nil {
				db.LPop(ctx, queue)
				continue
			}
			slog.Warn("result retry", "match", v.MatchId, "error", err)
			select {
			case <-ctx.Done():
				return
			case <-time.After(time.Second):
			}
		}
	}
}
