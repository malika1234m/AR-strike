package results

import (
	"context"
	"errors"
	pb "github.com/malika1234m/AR-strike/services/game-server-go/internal/wire"
	"github.com/redis/go-redis/v9"
	"google.golang.org/grpc"
	"google.golang.org/grpc/codes"
	"google.golang.org/grpc/credentials/insecure"
	"google.golang.org/grpc/metadata"
	"google.golang.org/grpc/status"
	"google.golang.org/protobuf/proto"
	"log/slog"
	"time"
)

var enqueue = redis.NewScript(`
if redis.call("exists",KEYS[2]) == 1 then return 1 end
if redis.call("llen",KEYS[1]) >= 8192 then return 0 end
redis.call("rpush",KEYS[1],ARGV[1])
redis.call("set",KEYS[2],1,"EX",86400)
return 1`)

func Store(ctx context.Context, db *redis.Client, node string, v *pb.Result) error {
	raw, err := proto.Marshal(v)
	if err != nil {
		return err
	}
	ok, err := enqueue.Run(ctx, db, []string{"results:" + node, "queued:" + v.MatchId}, raw).Int()
	if err != nil {
		return err
	}
	if ok != 1 {
		return errors.New("outbox full")
	}
	return nil
}

// A second consumer may already have acknowledged this exact result.
var ack = redis.NewScript(`
if redis.call("lindex",KEYS[1],0) ~= ARGV[1] then return 0 end
if ARGV[2]=="bad" then
 redis.call("lpush",KEYS[2],ARGV[1])
 redis.call("ltrim",KEYS[2],0,255)
 redis.call("expire",KEYS[2],604800)
end
redis.call("lpop",KEYS[1])
return 1`)

func dispatch(ctx context.Context, db *redis.Client, queue, key string, client pb.ResultsClient) error {
	raw, err := db.LIndex(ctx, queue, 0).Bytes()
	if err != nil {
		return err
	}
	var v pb.Result
	disposition := "bad"
	if proto.Unmarshal(raw, &v) == nil && v.MatchId != "" {
		call, stop := context.WithTimeout(ctx, 3*time.Second)
		defer stop()
		_, err = client.Complete(metadata.AppendToOutgoingContext(call, "x-arena-key", key, "x-correlation-id", v.MatchId), &v)
		if err == nil {
			disposition = "ok"
		} else if status.Code(err) != codes.InvalidArgument {
			return err
		}
	}
	if disposition == "bad" {
		slog.Error("invalid result quarantined")
	}
	return ack.Run(ctx, db, []string{queue, queue + ":invalid"}, raw, disposition).Err()
}

func Run(ctx context.Context, db *redis.Client, node, address, key string) {
	conn, err := grpc.NewClient(address, grpc.WithTransportCredentials(insecure.NewCredentials()))
	if err != nil {
		slog.Error("result channel unavailable")
		return
	}
	defer conn.Close()
	client := pb.NewResultsClient(conn)
	timer := time.NewTimer(0)
	defer timer.Stop()
	for {
		select {
		case <-ctx.Done():
			return
		case <-timer.C:
			delay := time.Millisecond
			err := dispatch(ctx, db, "results:"+node, key, client)
			if errors.Is(err, redis.Nil) {
				delay = 200 * time.Millisecond
			} else if err != nil && ctx.Err() == nil {
				delay = time.Second
				slog.Warn("result retry", "status", status.Code(err).String())
			}
			timer.Reset(delay)
		}
	}
}
