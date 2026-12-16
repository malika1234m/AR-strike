# Networking supplement

[Baseline v1](PROTOCOL.md) and [protobuf](../packages/protobuf/v1.proto) remain the wire references. JSON uses camelCase, numeric sequence and a fresh eventId. Version remains 1. Keep monotonically increasing seq per socket and matchId for room actions. New settings.mode accepts TDM, MEDIC and ENERGY. Missing mode means TDM. COLLECT is command 21. Player snapshots add assists, tokens and boost. Result adds mode. Protobuf additions preserve field numbers.

Authenticate within five seconds. Send HEARTBEAT at eight seconds. The server terminates idle reads after 25 seconds or on access expiry. Renew on the same socket with AUTHENTICATE for the same subject, expecting HEARTBEAT. Reconnect after disconnection by refreshing credentials, authenticating, then sending RECONNECT with code. A disconnected seat expires after 45 seconds. Reapply lobby readiness. A host departure promotes a connected member. The server rejects duplicated sequence numbers and remembers 256 recent event IDs per player. Never resubmit an uncertain tag with a new ID.

A snapshot supersedes the previous match view. Clearing readiness during countdown cancels start. CONFIGURE resets readiness. Ended rooms linger one minute under normal operation. Lost live processes cannot replay active matches. Restart restores pending result delivery using the original instance ID.
