# Native development and testing

Use Go 1.26.12 or a compatible newer toolchain with a C compiler for race tests, .NET 10 SDK, Node 24, npm, Docker Compose v2 and OpenSSL. Use a disposable environment. The testing overlay exposes loopback-only database ports. Stop the regular stack before switching network configurations. Do not commit the generated environment.

## Database and sessions

In one shell at the checkout root, run these commands. The initializer creates random database and signing keys in Docker volumes. Native processes below share ephemeral signing keys. Restarting them with new keys invalidates existing sessions.

```sh
docker compose -f docker-compose.yml -f infrastructure/docker/test.yml up -d --wait postgres redis
export DB_PASSWORD="$(docker compose exec -T postgres cat /db/password)"
export DB_HOST=127.0.0.1 DB_PORT=15432 REDIS_ADDR=127.0.0.1:16379
export JWT_KEY="$(openssl rand -hex 40)" RPC_KEY="$(openssl rand -hex 40)"
export RPC_ADDR=127.0.0.1:5010 GAME_ADDR=127.0.0.1:5012
export API=http://127.0.0.1:5011 GAME_HTTP=http://127.0.0.1:5012 SOCKET=ws://127.0.0.1:5012/ws/v1
dotnet run --project services/application-api-dotnet/src -- migrate
dotnet run --project services/application-api-dotnet/src --no-build &
api_pid=$!
(cd services/game-server-go && go build -o ./bin/server ./cmd/server && exec ./bin/server) &
game_pid=$!
```

Use a private development host. The native API listens on 5011 and the internal RPC on 5010. Block external access. The database migrates at startup and seeds the launch season, four team modes, two solo modes and two achievements. The examples work in the same shell after both readiness checks succeed.

```sh
curl -fsS "$API/health/ready"
curl -fsS "$GAME_HTTP/health/ready"
make test
dotnet test services/application-api-dotnet/tests
make integration
(cd apps/admin-dashboard && npm run dev)
```

Vite proxies HTTP requests to 5011. The browser game helper expects the Compose gateway. Native integration tests use the API and SOCKET overrides above. After stopping Vite, run `kill "$game_pid" "$api_pid"` and `docker compose -f docker-compose.yml -f infrastructure/docker/test.yml down`. Unset API, SOCKET, JWT_KEY, RPC_KEY and DB_PASSWORD before returning to the default Compose tests.

## Changing the software

- The Go entry point is services/game-server-go/cmd/server. Run `go test -race ./...` and `go vet ./...` inside services/game-server-go. The tests include clock-driven state transitions and concurrent producers on one actual actor.
- The ASP.NET source is split into domain, application, infrastructure and transport folders in one project. EF Core is the unit of work. The application uses direct queries for read projections. From services/application-api-dotnet, run `dotnet tool restore`, then `dotnet ef migrations add ChangeName --project src -o Infrastructure/Migrations` using the native environment. Inspect the generated SQL and test on a database copy first.
- Version shared contracts under packages/protobuf. Run `make contracts` using the [documented generators](../packages/shared-contracts/README.md). The Go bindings are committed. C# bindings build on demand. Add a JSON compatibility test to tests/end-to-end when changing wire behavior.
- From apps/admin-dashboard, use `npm ci`, `npm test` and `npm run build`. Browser checks should include sign-in rejection, player suspension and sign-out at desktop and mobile widths.
- See [mobile setup](MOBILE.md) for Editor tests. The independent tests/integration harness compiles the same session and detector sources, without the Unity runtime.
- Run [k6](PERFORMANCE.md) only against an isolated test environment. The test creates and deletes guest accounts.
