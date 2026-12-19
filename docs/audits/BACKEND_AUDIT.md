# Backend audit

| ID and severity | Component and cause | Reproduction | Remedy and verification | Status and remaining risk |
|---|---|---|---|---|
| MP03 High | Volatile outcome handoff and non-atomic list removal could lose a result | Inspect crash window after final snapshot and two consumers reading the same head | Require enqueue, deduplicate, compare before pop, quarantine invalid data, retain SQL idempotency. Live final result and concurrent duplicate commits passed | Partial. Crash before enqueue and quarantine under contention unverified |
| API01 High | User lifecycle operations locked different records | Race logout and refresh | Lock user before refresh, logout and moderation. Check descendant session rejection. Limit normal HTTP logs | Verified for rotation and logout. Revocation on active sockets is periodic |
| API03 Medium | EF wraps a transient PostgreSQL shutdown in InvalidOperationException, yielding HTTP 500 | Stop isolated database while pooled connections exist | Match the wrapped database exception in readiness and return 503. Repeat stop and recovery | Verified in the [recovery transcript](../evidence/regression.txt). Long regional outage remains untested |

The application has a single relational owner. The API handles claims, profile updates, friendships, reports, moderation and the ledger. Game rules stay in Go. The decision to use a small mode interface avoids duplicating the clock and lifecycle. Transactional participant updates are bounded to 16 players, but per-user writes still warrant profiling.
