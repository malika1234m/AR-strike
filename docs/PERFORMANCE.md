# Lobby load observations

k6 1.4.2 ran on the same Linux cloud machine as native Go and .NET, with Redis and PostgreSQL in containers. Two CPU cores of quota and 8 GiB of memory were available. No TLS or reverse proxy was on the test path. The normal authentication budget is 45 per minute per apparent address. For this isolated run it was set to 1,200. The snapshot interval was 250 ms.

One iteration per virtual user obtained a guest account, created a separate room, received snapshots for three seconds, disconnected, waited half a second, reauthenticated, rejoined, stayed three seconds and deleted the guest. Starts were staggered over 2.45 seconds. The values below are the final run. They measure short connections, not sustained active matches.

| Virtual users | Reconnected | Upgrade p95 | Room reply p95 | Failed HTTP requests | Received / sent |
|---:|---:|---:|---:|---:|---:|
| 50 | 50 | 7.15 ms | 10.09 ms | 0 / 100 | 1.1 MB / 98 kB |
| 100 | 100 | 3.29 ms | 6.04 ms | 0 / 200 | 2.1 MB / 197 kB |
| 500 | 500 | 196.08 ms | 307 ms | 0 / 1,000 | 11 MB / 985 kB |

Upgrade measures k6 ws_connecting. Room reply measures creation or reconnection through the first snapshot after authentication. Across the final sequence, one-second process samples reached about 73 MiB RSS in Go and 255 MiB RSS in .NET. By the last sample, at 35 seconds of service uptime, cumulative CPU time was about 5 and 19 seconds respectively. These figures exclude databases, the test driver and proxy.

An earlier 500-user run had 349 reconnects and 492.5 ms room reply p95. Some session checks timed out. The initial run overlapped compilation. The rerun used a narrower session check, combined authorization query and less SQL logging, so the improvement cannot be attributed to one change. Repeat with independent load generators, long games, network impairment, slow consumers and multiple repetitions before planning capacity.

For a disposable local database, follow the native setup and set AUTH_PER_MINUTE=1200 **only** in that API process. Start the native Go service with the same keys. Run from the checkout root.

```sh
export API=http://127.0.0.1:5011 SOCKET=ws://127.0.0.1:5012/ws/v1
for n in 50 100 500; do
  CLIENTS=$n k6 run tests/performance/rooms.js
done
```

Keep the normal auth limits on shared deployments. Check per-process CPU and RSS alongside k6, plus game metrics on the private port. The test fails if either checks or reconnect success is at or below 99%.
