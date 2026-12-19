# 3. Persist results before publishing the final score

Accepted for private alpha. A process-local result channel could lose a match between publication and delivery. Store the protobuf atomically in the Redis node queue, suppress retries by match ID for one day, deliver at least once over authenticated gRPC, and rely on PostgreSQL uniqueness for the final decision. A duplicate receipt is success. Invalid records go to a bounded quarantine for investigation. An RPC outage leaves the head in place.

A finish acknowledgement means queued, so history may lag. Keep the Redis volume and instance ID through deployment. A cache outage can hold a room in memory until recovery. A crash before enqueue or before AOF flush may still lose a result. Replication, admission control during prolonged outages and live room recovery remain release gates.
