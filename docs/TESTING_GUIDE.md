# Reproducing the audit

Use a disposable database and isolated Redis. Follow [local setup](LOCAL_DEVELOPMENT.md). Use Go vet, go test -race -cover ./... and govulncheck in services/game-server-go. Run dotnet test services/application-api-dotnet/tests with the local connection variables. In apps/admin-dashboard run npm ci, npm run lint, npm test, npm run build and npm audit. The lint script checks TypeScript strictness and unused symbols.

Run make integration for registration, concurrency, roles, two-way friends, malformed codes, a full room, consent withdrawal, balance, pause, reconnect, elimination, shield expiry, duplicate rejection, persistence, XP and the portable mobile session. Keep the game and API up during the portable tests. Tests create synthetic accounts. Never point them at production.

For load, run CLIENTS=10 k6 run tests/performance/rooms.js. Repeat at 50, 100 and 500 only on an isolated host using native API and SOCKET overrides. Set AUTH_PER_MINUTE=1500 only for that test process. The benchmark covers room creation and restoration, not sustained matches.

For failure rehearsal stop only the test dependency, verify its corresponding readiness endpoint returns 503 and restore it before proceeding. Seed an invalid queue item only in a disposable Redis and verify quarantine and progress. Restart a test game process with queued results and compare one match ID and aggregate update before and after. Quarantine, forced game restart, real network switching and phone behavior remain separate checks.
