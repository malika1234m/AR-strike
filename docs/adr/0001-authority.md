# 0001 · Single writer per room

Accepted. Simultaneous observations, disconnections and deadlines can conflict. Serialize all three in a Go actor with bounded inputs and per-peer output queues. Use a server clock and replaceable snapshots. Reject stale input. Keep database work off the tick path. This limits one room to one owner and makes in-flight recovery a separate problem. A match ID is also the persistence idempotency key.
