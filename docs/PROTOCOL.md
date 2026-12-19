# Network contract

## HTTP

Use TLS off loopback. The gateway forwards JSON under `/api/v1` and serves the generated [OpenAPI document](http://127.0.0.1:8088/openapi/v1.json). Send the access token in the Authorization header using the Bearer scheme. The auth response contains `id`, `username`, `accessToken`, `expires` and `refreshToken`. Times are UTC. Never put credentials in URLs. Guest accounts have no password. Retain a session only in memory or platform-protected storage.

| Method | Resource under /api/v1 | Input or behavior |
|---|---|---|
| POST | /auth/guest | No body. Creates a random guest |
| POST | /auth/register, /auth/login | username, password. Registration accepts 3–20 ASCII letters, digits or underscores and 12–128 password characters. guest_ is reserved |
| POST | /auth/refresh | refreshToken. Replace both tokens atomically. Replay invalidates the family |
| POST | /auth/logout | Authenticated. Revokes the current family |
| GET | /session | 204 for an active session |
| GET, PUT, DELETE | /players/me | Read profile, update avatar and haptics, or delete account. Avatars are orbit, nova and comet |
| GET | /players/{id}/stats | Public game counters for authenticated players |
| GET | /matches/history, /matches/{id} | Latest 50 personal results or participant-only details |
| GET | /leaderboards | Top 50 by XP. Optional season=1 for launch season |
| GET | /achievements, /game-modes | Unlocks and supported modes |
| POST | /reports | subject UUID and reason of 3–500 characters |
| GET | /admin/summary, /admin/live | Admin only. Last 100 accounts, 30 reports, completed count and live game metrics |
| PUT | /admin/accounts/{id} | Admin only. Boolean suspended. Revokes refresh sessions on suspension and writes an audit entry |

Unauthenticated requests return 401. Role failures return 403. Invalid input returns 400, conflicting registrations 409, and throttled authentication 429. Probe `/health/live`, `/health/ready` and `/game/health/ready`. No gRPC or metrics path is published through Nginx.

## WebSocket

Open `/ws/v1`. Use UTF-8 text frames, one [protobuf JSON](../packages/protobuf/v1.proto) command per frame. See [compatibility](../packages/shared-contracts/README.md). The first command carries the access token. The server validates HS256, issuer, audience and expiry and checks session status with the API. A Redis lease limits a subject to one active socket. Use a fresh event ID for every logical action, monotone sequence per connection, and the assigned match ID after admission. Avoid sending empty optional objects.

```json
{"version":1,"eventId":"a1","seq":1,"type":"AUTHENTICATE","token":"<access token>"}
{"version":1,"eventId":"a2","seq":2,"type":"LOBBY_CREATE","settings":{"capacity":8,"seconds":600,"limit":30}}
{"version":1,"eventId":"a3","seq":3,"matchId":"<match UUID>","type":"PLAYER_READY","consent":true,"arenaSafe":true,"ready":true}
```

Each line above is a separate frame. A second authenticated socket sends LOBBY_JOIN with the eight-character code. The first accepted player hosts. SWITCH_TEAM clears readiness. CONFIGURE is host-only and clears everyone’s readiness. MATCH_START requires the current host and at least two ready players with no unready members. Team modes also require both sides with a size difference of at most one. A disconnect cancels countdown. The oldest connected participant becomes host. Use RECONNECT with the same identity and code within 45 seconds. LOBBY_LEAVE is permanent for a running match. Clients can close immediately for safety.

Snapshots contain players, markers, host, settings, phase, scores, remaining seconds, pause flag, winner and MVP. Server sequences and event IDs are per recipient. The replyTo field correlates a command with its response. Treat snapshots as replacements. Health, elimination, recharge and respawn changes arrive in MATCH_STATE. TAG_ACCEPTED includes a snapshot. TAG_REJECTED and ERROR include machine-readable reasons. MATCH_FINISHED is repeated until closure. Do not grant XP from these events.

Use HEARTBEAT every eight seconds. Authentication reads time out after five seconds and established connections after 25 idle seconds. The frame cap is 4 KiB. A socket is dropped above 25 frames per second or on sustained write pressure. Room admission allows 10 attempts per 10 seconds per player. Action deduplication covers the latest 256 event IDs per member, including reconnects. Reconnect resets sequence and uses the current snapshot. Clients should never retry an old tag outside that window.

## Rules

Rooms hold 2–16 players, default 8. Standard matches last 30–1800 seconds with a default of 600. The default team target is 30 points. Equal scores at timeout produce a draw without win XP. See [mode settings and new commands](NETWORK_PROTOCOL.md) and [all scoring rules](GAME_DESIGN_DOCUMENT.md).

Players start at 100 HP and 10 energy. Standard hits cost one energy and remove 25 HP with 350 ms recovery. Gun Game overrides damage and recovery by stage. RECHARGE refills energy and locks actions for 1.5 seconds. A living player heals 10 HP at five seconds without damage and every second afterward. A timed elimination moves to RESPAWNING after one second and ACTIVE after the configured delay, normally 120 seconds, with 1–10 seconds of protection. Search and Destroy has no mid-round respawn. The host may PAUSE or RESUME. A player may SPECTATE. An empty room expires after the reconnect grace period. Idle lobbies and abandoned pauses expire in 15 minutes. Results stay visible for one minute.

```mermaid
stateDiagram-v2
  [*] --> CREATED
  CREATED --> WAITING_FOR_PLAYERS
  WAITING_FOR_PLAYERS --> READY
  READY --> WAITING_FOR_PLAYERS
  READY --> COUNTDOWN
  COUNTDOWN --> WAITING_FOR_PLAYERS: disconnect
  COUNTDOWN --> IN_PROGRESS
  IN_PROGRESS --> COMPLETED: score or time
  COMPLETED --> CLOSED
  WAITING_FOR_PLAYERS --> CLOSED: expiry
  IN_PROGRESS --> CLOSED: abandoned
```

```mermaid
stateDiagram-v2
  CONNECTED --> WAITING
  WAITING --> READY
  READY --> WAITING
  READY --> ACTIVE
  ACTIVE --> ELIMINATED
  ELIMINATED --> RESPAWNING
  RESPAWNING --> ACTIVE
  ACTIVE --> SPECTATING
  ACTIVE --> DISCONNECTED
  DISCONNECTED --> ACTIVE: restore previous state
  DISCONNECTED --> WAITING: lobby reconnect
```

All nonterminal player states can disconnect. The server preserves the prior playing state on reconnect. Protection, energy and score remain server-owned. See the full transition table in [player.go](../services/game-server-go/internal/player/player.go).

## Persistence

The internal Results.Complete RPC uses a separate HTTP/2 port and a service key. A bounded in-process channel feeds a single Redis queue per stable instance ID. The worker removes an item on RPC success. The database inserts the match ID once and updates counters, players, result and unlocks in one transaction. Awards are 20 XP for participation, 50 for a win and one per tag capped at 100. Every 250 XP adds a level. Competitive ranking is disabled. Unranked XP is susceptible to coordinated farming.

```mermaid
erDiagram
  Users ||--|| PlayerProfiles : configures
  Users ||--|| PlayerStatistics : accumulates
  Users ||--o{ RefreshTokens : holds
  Users ||--o{ MatchParticipants : plays
  Users ||--o{ PlayerAchievements : unlocks
  Achievements ||--o{ PlayerAchievements : defines
  GameModes ||--o{ Matches : governs
  Seasons ||--o{ Matches : includes
  Matches ||--|| MatchResults : records
  Matches ||--|{ MatchParticipants : includes
  Users ||--o{ Reports : submits
  Users ||--o{ Reports : concerns
  Users o|--o{ MatchResults : MVP
```

AuditLogs stores opaque actor and subject IDs independently so account deletion cannot silently remove moderation history. Expiry and retention are covered in [operations](OPERATIONS.md).

See [current wire additions](NETWORK_PROTOCOL.md) and [HTTP supplement](API_DOCUMENTATION.md) for Medic, Energy Hunt, COLLECT, reauthentication, QR generation, mutual friend relationships and audit pagination. The initial schema diagram predates ArenaSocial.
