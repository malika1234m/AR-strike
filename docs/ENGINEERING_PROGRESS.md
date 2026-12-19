# Engineering progress

Baseline 0048845. Work proceeds on enhancement/arena-audit. The working tree was clean. Historical measurements remain in PROGRESS.md and PERFORMANCE.md.

| Milestone | Evidence | Status |
|---|---|---|
| Inventory and triage | [Initial audit](audits/INITIAL_SYSTEM_AUDIT.md), GitHub job 153179798957 | Complete |
| Mobile design and recovery | Unity 6000.0.62f1 pinned. No Unity editor or mobile SDK on this host | Source implemented, device verification pending |
| Game and persistence | Extended v1 protobuf, PostgreSQL 17, Redis 7 in Compose | Native regression passed with Redis 8 |
| Operations and release gates | Local Linux Docker uses VFS on an 8 GiB disk | Local second stack blocked by disk |
| Mobile implementation | Portable C# pair tagged on baseline, all 1,024 rotated badges, malformed input and policy checks passed. Roslyn parsed 12 files under Android, iOS and Editor symbols | Device and Unity checks pending |
| Isolated regression environment | New loopback PostgreSQL 17.12 and Redis 8 test processes answered readiness probes. A second Compose database exhausted VFS space | Original stack and volumes preserved. Test cache version differs from Compose |
| Room, persistence and lifecycle | Go vet and race suite passed on the first build. Live .NET pair and JavaScript match passed through SQL, reconnect, readiness withdrawal, respawn and invalid sequences | Verified again with Go 1.26.12 |
| Operations | EF migration, 4 xUnit tests and 2 admin tests passed. Playwright covered login, players, reports, audit, narrow viewport and logout | Verified against isolated services |
| Load | k6 completed 10, 50, 100 and 500 virtual users with all reconnect checks passing | Loopback only. See PERFORMANCE_REPORT.md |
| Dependency correction | govulncheck originally flagged the old Go library. Verified the published Go 1.26.12 archive SHA-256, upgraded x/net and repeated the scan | No vulnerabilities found in the updated call graph |
| Failure rehearsal | First PostgreSQL stop produced a wrapped transient exception and HTTP 500. Extended the readiness exception filter and reran the outage tests. PostgreSQL and Redis both returned 503 and recovered | Verified on isolated native services. A separate database restore recovered one match |
| Final classification | See audits/FINAL_SYSTEM_AUDIT.md and evidence/ | Development alpha. Physical and delivery gates remain |
| Hosted workflow at 97cb163 | [Run 49780508174](https://github.com/malika1234m/AR-strike/actions/runs/49780508174) passed setup, Compose validation, Go checks, dashboard, PostgreSQL tests, container build, boot and live integration | Check security gates and the latest revision independently |
| SEC03 follow-up | Trivy blocked the prior admin image. Replaced both Nginx runtimes with a shared digest-pinned slim stage and OS updates. Added explicit edge image checks and matching staging configuration | Compose configuration and Terraform format verified. Replacement scan pending |

## Camera gameplay follow-up

- 6afb3fd adds rear-camera capture, an optional XR feed, full-frame marker decoding, centered lock, manual Fire, incoming damage feedback and a badge display mode. Previous ten-bit print aliases are retired. Generate a new badge in the lobby.
- The portable core compiled against .NET Standard 2.1. The three-client test passed in three consecutive runs with synthetic frames and real WebSockets. The JS lifecycle test still passed. See [camera test output](evidence/camera-regression.txt). Native builds, prompts, camera optics, performance and haptics remain pending on devices.
- 75f8826 changes both web images to use a patched distribution package after the old upstream image failed Trivy. Final hosted checks remain the source of truth for image status.
- [GitHub run 50473999109 at 6afb3fd](https://github.com/malika1234m/AR-strike/actions/runs/50473999109) passed the build, multiplayer integration, all four image scans and source scan. This workflow does not build Unity or exercise physical cameras.
- The follow-up rechecks the newest preview on Fire, clears stale locks on restart and distinguishes friendly fire from Medic support. Three more local live runs passed. The camera source was syntax-checked for Android, iOS and editor builds.

## Private camera modes

- Added Search and Destroy, Free-for-All and Gun Game alongside Team Deathmatch. Added timed camera shutdown, one-life rounds, damage-delayed health recovery and individual winner persistence. Apply the CameraModes migration with the new API before starting new game servers.
- [Local verification](evidence/modes-regression.txt) covers the Go race tests, PostgreSQL, portable mobile core, live multiplayer outcomes and synthetic badge inputs. Unity Editor builds, device capture and actual OS camera indicator behavior remain pending.
