# Reproducing the audit

Use a disposable database and isolated Redis. Follow [local setup](LOCAL_DEVELOPMENT.md). Use Go vet, go test -race -cover ./... and govulncheck in services/game-server-go. Run dotnet test services/application-api-dotnet/tests with the local connection variables. In apps/admin-dashboard run npm ci, npm run lint, npm test, npm run build and npm audit. The lint script checks TypeScript strictness and unused symbols.

Run make integration for registration, concurrency, roles, two-way friends, malformed codes, a full room, consent withdrawal, balance, pause, reconnect, elimination, shield expiry, duplicate rejection, persistence, XP and the portable mobile session. Keep the game and API up during the portable tests. Tests create synthetic accounts. Never point them at production.

For load, run CLIENTS=10 k6 run tests/performance/rooms.js. Repeat at 50, 100 and 500 only on an isolated host using native API and SOCKET overrides. Set AUTH_PER_MINUTE=1500 only for that test process. The benchmark covers room creation and restoration, not sustained matches.

For failure rehearsal stop only the test dependency, verify its corresponding readiness endpoint returns 503 and restore it before proceeding. Seed an invalid queue item only in a disposable Redis and verify quarantine and progress. Restart a test game process with queued results and compare one match ID and aggregate update before and after. Quarantine, forced game restart, real network switching and phone behavior remain separate checks.

## Camera regression

Run the local image and policy suite without a server using the following command.

    dotnet run --project tests/integration -- --camera-only

The suite creates deterministic noisy grayscale images at different rotations and inclinations. It checks for a second visible badge, a shared legacy alias, duplicate registrations, partial occlusion, low contrast, stale and repeated frames, roster changes, eligibility and eight orientation/reflection combinations. The full integration command also tests 1,024 session marker patterns.

With the test stack running, use the live variant.

    dotnet run --project tests/integration

Three guests join a room. A synthetic view starts with an off-center badge, then two centered frames are submitted to the same decoder and lock policy as the Unity runtime. A tags B, then B selects C with A also visible. The test checks each recipient's own WebSocket snapshot, the shooter's acknowledgement, the bystander's unchanged HP and the absence of duplicate impact feedback. It does not run the Unity Editor, capture camera frames or generate OS permission prompts.

## Mode and recovery checks

Run `go test -race ./internal/match` from services/game-server-go. A controlled match clock covers the two-minute lockout, interrupted recovery, paused timers, role swaps, reconnect while eliminated, late commands, interruptions during planting and defusing, individual ties and all five emitter stages.

Run `make integration` from the root against a test stack. The two guests continue from Team Deathmatch through Free-for-All, Search and Destroy and Gun Game. The tests use real server clocks with the shortest timed respawn for repeated eliminations. Allow about two minutes for these matches. They check recipient HP, recovery, objective actions and stored history. The C# suite separately checks camera eligibility and uses synthetic frames. Complete the [physical tests](PHYSICAL_DEVICE_TEST_MATRIX.md) before a device release.
