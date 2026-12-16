.PHONY: up down test migrate contracts
up:
	docker compose up -d --build --wait
down:
	docker compose down
migrate:
	docker compose run --rm api migrate
contracts:
	./scripts/generate.sh
test:
	cd services/game-server-go && go vet ./... && go test -race ./...
	dotnet build services/application-api-dotnet/src
	cd apps/admin-dashboard && npm ci && npm test && npm run build

.PHONY: integration
integration:
	node tests/end-to-end/auth.mjs
	node tests/end-to-end/arena.mjs
	dotnet run --project tests/integration
