# Initial system audit · 0048845

Scope comprised all 100 tracked files on the single main branch, nine unsigned commits, the Unity scene generator, three screenshots, service and deployment manifests, generated code, tests and prior measurements. No hand-authored Unity scenes, prefabs, localization tables or signed player artifacts were present. No duplicate file contents or actionable TODO markers appeared. The generator creates a portrait scene at editor time. The existing browser demonstration is a separate simulator. The repository includes no evidence of Unity device tests. The current six running images were assembled from host artifacts. Their health does not prove a multi-stage build.

## Triage at intake

| ID | Severity | Component | Failure and root cause | Reproduction or inspection | Proposed check and remedy |
|---|---|---|---|---|---|
| UI01 | High | Unity lobby | A ready participant clearing consent triggers repeated network sends from OnGUI and a race with countdown | Inspect RoomUI ready branch during Layout and Repaint | Send once from input, cancel countdown on withdrawal, test actor |
| UI02 | High | Unity session | A rejected reconnect leaves Restoring active. Old callbacks can resurrect a disposed session. No inbound deadline | Reconnect to expired room or exit during login | Bound I/O and invalidate stale callbacks, test recovery |
| UI03 | Medium | Unity UI | Default controls, hardcoded geometry, no persistent accessibility or role-specific status | Inspect Arena, Profile and RoomUI | Centralize style and feedback, test portable layout decisions and gate device checks |
| AR01 | High | AR camera | Permission coroutine can outlive the requesting screen. Captures continue during elimination. Frames allocate new arrays | Inspect Scan and denial while backgrounding | Gate by current lifecycle, bound setup, reuse buffers and verify synthetic observations |
| MP01 | High | Socket | Invalid frames renew the unauthenticated read window. No global connection bound. Errors can lose correlation | Inspect socket loop and invalid sequence reply | Absolute deadlines, cap connections, correlate errors and test disconnects |
| MP02 | High | Match | Round starts are not tied to a readiness revision. No bounded room ownership renewal. A leave after completion extends lifetime | Inspect Join, Leave, Find and tick order | Validate state transitions, enforce deadlines and bound leases |
| MP03 | High | Results | An in-memory handoff can lose outcomes at process exit. Unreadable head blocks later messages. Separate list read and pop can remove another worker’s item | Stop after match finishes or inspect outbox retry branch | Require durable enqueue before final publication, atomic ack and quarantine, recovery tests |
| API01 | High | Sessions | Rotation can race logout and leave a live descendant. Developer default logs include request details | Inspect transaction boundaries and middleware | Serialize lifecycle per user and avoid sensitive diagnostics |
| API02 | Medium | Persistence | Missing report order index and retention job. Fixed windows behind a proxy combine players | Review migration, reverse proxy and rate policy | Query plans, scoped limits and bounded expiry |
| OPS01 | Medium | Operations | Admin shows process counters without component availability, audit history or resource data. Stale poll may overwrite fresher response | Read admin and metrics clients | Add cancellation, pagination, time series and role tests |
| CI01 | High | Build | Verify job fails during setup because Trivy action ref 0.33.1 cannot resolve | GitHub Actions run 49725772035 job 153179798957 | Use a verified action revision. Retain mandatory scanner failures |
| QA01 | Medium | Validation | The network test ends at the first elimination. No real respawn, outage, restart or device coverage | Read arena.mjs and mobile test assemblies | Add deterministic failure and recovery tests and a field matrix |
| MODE01 | Medium | Game design | Only one mode and one fixed reward ledger. Lobby settings and social progress are sparse | Inspect Mode and result persistence | Extend without changing existing TDM defaults |
| DX01 | Low | Maintenance | Older checklists mix historical and current state | Compare PROGRESS.md with the runtime and Actions | Separate measured evidence from plans |

No critical finding was established by this inspection. Severity describes the impact if the issue occurs. Each item starts open at this baseline. The follow-up audit tables use the same IDs to record implementation, evidence and residual risk. No production database was inspected or modified.
