#!/bin/sh
set -eu
export REGISTRY="$1" REVISION="$2"
aws ecr get-login-password --region "$3" | docker login --username AWS --password-stdin "$REGISTRY"
trap 'docker logout "$REGISTRY" >/dev/null' EXIT
docker compose -f docker-compose.yml -f infrastructure/docker/staging.yml pull api game admin nginx
docker compose -f docker-compose.yml -f infrastructure/docker/staging.yml up -d --no-build --wait
curl -fsS http://127.0.0.1:8088/health/ready
