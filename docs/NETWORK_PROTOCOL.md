# Networking supplement

[Baseline v1](PROTOCOL.md) and [protobuf](../packages/protobuf/v1.proto) remain the wire references. JSON uses camelCase, numeric sequence and a fresh eventId. Version remains 1. Keep monotonically increasing seq per socket and matchId for room actions. settings.mode accepts TDM, SND, FFA, GUN, MEDIC and ENERGY. Missing mode means TDM. COLLECT is command 21. Player snapshots add assists, tokens and boost. Result adds mode. Protobuf additions preserve field numbers.

Authenticate within five seconds. Send HEARTBEAT at eight seconds. The server terminates idle reads after 25 seconds or on access expiry. Renew on the same socket with AUTHENTICATE for the same subject, expecting HEARTBEAT. Reconnect after disconnection by refreshing credentials, authenticating, then sending RECONNECT with code. A disconnected seat expires after 45 seconds. Reapply lobby readiness. A host departure promotes a connected member. The server rejects duplicated sequence numbers and remembers 256 recent event IDs per player. Never resubmit an uncertain tag with a new ID.

A snapshot supersedes the previous match view. Clearing readiness during countdown cancels start. CONFIGURE resets readiness. Ended rooms linger one minute under normal operation. Lost live processes cannot replay active matches. Restart restores pending result delivery using the original instance ID.

## Camera match settings

- Set `settings.respawnSeconds` to 10–180 for timed modes. Omit it for the default 120 seconds. SND requires zero or omission. Its `seconds` is per round (30–180, default 90) and `limit` is rounds to win (1–7, default 4). GUN uses a fixed limit of five. The FFA mobile preset is ten eliminations.
- FFA and GUN assign team `SOLO`. SWITCH_TEAM is unavailable. Each other active player without protection is eligible. `winner` is the sole leading player ID or DRAW. Team modes return RED, BLUE or DRAW. The API derives solo wins from individual eliminations.
- Player fields `blaster`, `damage` and `recoveryMs` describe the current emitter. `healIn` counts down to the next automatic HP step. `respawn` counts down until an eliminated player returns in timed modes. Zero does not imply eligibility. Camera capture requires a live unpaused match outside intermission, ACTIVE state and positive HP.
- SND publishes `round`, `attackers`, `intermission`, `roundWinner` and `roundReason`. Echo the current round on player actions including TAG_REQUEST and RECHARGE. Delayed actions fail with wrong_round. Host PAUSE and RESUME work during intermission.
- PLANT (22) and DEFUSE (23) include `site` A or B and the round. CANCEL_OBJECTIVE (24) requires the operator and the round. The server broadcasts `operatorId`, `actionSite`, `actionRemaining` and `plantedSite`. A three-second plant switches the clock to 30 seconds. A four-second defuse must finish before expiry. Only one action can be in progress. Damage or disconnect cancels it.
