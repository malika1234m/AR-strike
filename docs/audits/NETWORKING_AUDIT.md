# Networking audit

| ID and severity | Component and cause | Reproduction | Remedy and verification | Status and remaining risk |
|---|---|---|---|---|
| MP01 High | Bad frames could renew the handshake window and errors lost correlation | Inspect pre-auth loop and replay an earlier sequence in a private test | Absolute deadline, 4,096 socket ceiling, bounded IDs on errors, per-read access expiry. Duplicate sequence test passed | Partial. Peak unauthenticated load not tested |
| MP02 High | Countdown and completed-room lifetime were not protected against state changes | Unready during countdown or leave just before completed expiry | Cancel countdown, freeze completion time, cap lifetime below Redis reservation, conditionally release reservation. Go tests cover both transitions | Verified in-process. No multi-node routing or live restart replay |
| QA01 Medium | Earlier suite ended at first elimination | Run the old test with score limit one | New two-point match verifies inactive rejection, actual respawn, protection, delayed duplicate, SQL history and dashboard data. k6 exercised reconnect | Partial. No carrier switch, forced process crash or real phone |

The actor is the only room writer. Bounded queues and per-request acknowledgements prevent indefinite producer waits on a closed actor. Context cancellation stops socket I/O and the service waits up to five seconds for actors. The fixed 250 ms snapshot cadence still serializes per peer. The [load report](../PERFORMANCE_REPORT.md) measures room responses, not full match synchronization across mobile networks.
