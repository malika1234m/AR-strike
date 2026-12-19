# Final engineering report · development alpha

## Executive summary

The original 0048845 MVP supported one private team mode. Readiness could be sent during rendering, reconnects could stall, completed outcomes depended on a memory channel, and CI stopped during action resolution. The branch retains the Go actor model and .NET ledger, adds two team strategies, improves mobile navigation and makes service health and moderation history visible. A synthetic match now runs through a real respawn, reconnect and durable SQL update. No production deployment or paid provisioning was performed.

The current build is suitable for controlled software testing. Do not authorize real-world play until the field matrix passes. The high internal transport finding and physical safety gates preclude release.

## Delivery and evidence

| Status | Area | Evidence and boundaries |
|---|---|---|
| Completed | Inspection and triage | 8a4eb31, [initial findings](INITIAL_SYSTEM_AUDIT.md) and [architecture](../ARCHITECTURE.md) |
| Partial | Mobile redesign | 07418d7, [Arena](../../apps/mobile-unity/Assets/Strike/Runtime/Arena.cs), [HUD and lobby](../../apps/mobile-unity/Assets/Strike/Runtime/RoomUI.cs). Portable session, policy and badge tests passed. Native rendering and interaction have no device evidence. |
| Completed | Tested gameplay paths | bb6f902, [Go strategies](../../services/game-server-go/internal/match/mode.go) and [live scenario](../../tests/end-to-end/arena.mjs). TDM ran end to end. New mode rules have unit coverage. |
| Partial | Broader gameplay | Three server modes plus local practice. [Design](../GAME_DESIGN_DOCUMENT.md) identifies missing variants, rewards and timeline work. |
| Completed | Tested persistence and account paths | bb6f902 and 7d7914a, [session code](../../services/application-api-dotnet/src/Api/Auth.cs), [database](DATABASE_AUDIT.md). Duplicate submissions, reciprocal friends, revoked sessions, new migration, outage recovery and isolated restore tested. |
| Completed | Tested dashboard paths | 97cb163, [operations](../../apps/admin-dashboard/src/Operations.tsx). Type checks, Node tests, build and a Chromium walkthrough including 390 px width passed. |
| Partial | Security and observability | Updated Go advisory fixes, session locks, role boundaries, private metrics, alert rules and correlation headers. Internal TLS, Redis authentication, tracing coverage and image evidence remain open. |
| Blocked | Local multi-stage rebuild | A second isolated Docker stack exhausted the VFS disk. Native tests used a separate PostgreSQL 17.12 and Redis 8.0.2. [Actions run 49780508174](https://github.com/malika1234m/AR-strike/actions/runs/49780508174) independently passed the image build, Compose boot and public integration tests at 97cb163. Final revision and scanner status must be checked separately. |
| Unverified | Native release and field behavior | No licensed Unity editor, phone SDK, signing keys or physical devices in this workspace. See [pending scenarios](../PHYSICAL_DEVICE_TEST_MATRIX.md). |

## Measurements and release decision

[Regression output](../evidence/regression.txt) covers the live JS and C# clients, four xUnit tests, two dashboard tests, probes and advisory scans. [Go coverage](../evidence/go-coverage.txt) is package-local. Match logic reached 80.8% versus 75.7% initially. Lobby coverage fell from 46.0% to 41.3% after adding failure handling. Several packages have no unit coverage and are exercised only through integration.

All 660 k6 virtual users restored their rooms across four runs. The 500-VU run peaked at 491 sampled simultaneous connections and measured a 1,422 ms room-response p95. See [performance](../PERFORMANCE_REPORT.md) for host, toolchain and method limitations. [Query plans](../evidence/query-plans.txt) and [load output](../evidence/k6.txt) are included. The [plugin registry](../PLUGIN_REGISTRY.md) records the MIT QR encoder and deferred candidates. No existing direct dependency was removed.

Priority follow-up is native safety verification, production service authentication, recovery of unsaved outcomes and forced-restart tests. Then profile connection bursts and full rooms on separate hosts. Extend individual and objective scoring only after the outcome schema can represent those modes. [Release gates](../RELEASE_CHECKLIST.md) and [remaining limitations](../KNOWN_LIMITATIONS.md) govern promotion.

## Audit index

[UI and UX](UI_UX_AUDIT.md) · [Clients](FRONTEND_AUDIT.md) · [Backend](BACKEND_AUDIT.md) · [Database](DATABASE_AUDIT.md) · [Networking](NETWORKING_AUDIT.md) · [Security](SECURITY_AUDIT.md) · [Delivery](DEVOPS_AUDIT.md)

## Late delivery finding

Hosted tests at 97cb163 passed the Docker boot and gateway scenario. Trivy subsequently blocked the admin image. [SEC03](SECURITY_AUDIT.md) records 9 critical and 96 high findings in the prior runtime. The slim replacement and new gateway scan require verification. Release remains blocked.
