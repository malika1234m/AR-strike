# Performance report

One two-CPU Linux workspace ran k6 1.4.2, the native game and API processes, Redis 8 and PostgreSQL 17.12. The original Compose stack remained idle. The test used a raised guest throttle of 1,500 per minute. A compiler also ran during parts of the campaign. These results precede the Go 1.26.12 toolchain update. They are evidence for the enhanced room code on Go 1.26.4. No claimed WAN capacity or mobile frame rate follows.

Each virtual user staggered its start, created a guest and private room, disconnected, restored it and removed its account. HTTP includes guest creation and account deletion. Round trip measures a room command to first snapshot on an authenticated socket. VUs overlap but do not all connect at once. The active count is the highest one-second sample.

| VUs | Peak connected | Restored | Room median ms | Room p95 ms | HTTP p95 ms | HTTP req/s | Peak Go heap MiB | Peak goroutines |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 10 | 10 | 10/10 | 2.0 | 4.1 | 1204.0 | 2.3 | 3.4 | 44 |
| 50 | 50 | 50/50 | 3.0 | 14.0 | 140.2 | 10.2 | 5.0 | 174 |
| 100 | 100 | 100/100 | 4.5 | 96.0 | 207.4 | 20.9 | 8.5 | 374 |
| 500 | 491 | 500/500 | 201.5 | 1422.0 | 1477.1 | 72.9 | 32.0 | 1603 |

The largest run passed 1,500 checks. Its tail latency is too high to generalize to competitive play. The final sample showed 19 Go collections and 1,320 accepted room commands taking 0.968 s in aggregate, about 0.73 ms per command excluding connection setup. While disconnected seats waited for expiry, the process still held 660 rooms. The result queue remained empty because this workload does not finish matches.

Across the campaign the API observed 2,642 requests, 0 server errors, 217,951 aggregate milliseconds and about 301 MiB cumulative managed allocations. The final process sample showed the game at 12.9% lifetime CPU and 64.7 MiB RSS, the API at 59.2% and 215.2 MiB. These are sampled process averages. Profile session validation and burst connection costs separately on uncontended hosts before setting a capacity budget. Repeat with full rooms, long matches, mobile networks and actual device frame timing.
