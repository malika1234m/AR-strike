#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
out=services/game-server-go/internal/wire
mkdir -p "$out"
protoc -I packages/protobuf --go_out=paths=source_relative:"$out" \
  --go-grpc_out=paths=source_relative:"$out" packages/protobuf/v1.proto
