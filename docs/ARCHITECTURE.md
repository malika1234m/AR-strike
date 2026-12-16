# AR Strike architecture

AR Strike is a private, unranked, two-team recreational game. The only recognized objects are temporary game badges. Players can always leave. No location, image, audio, or device identifier belongs in a gameplay message.

```mermaid
flowchart LR
  Unity[Unity / local detector] -->|HTTPS| Edge[Nginx]
  Admin[Admin browser] -->|HTTPS| Edge
  Edge -->|REST| API[ASP.NET Core]
  Edge -->|WebSocket| Go[Go gateway]
  Go -->|bounded inbox| A[Room actor]
  Go -->|leases and limits| R[(Redis)]
  A -->|enqueue before final score| R
  R -->|pending outcomes| G[gRPC client]
  G -->|internal authenticated RPC| API
  API -->|EF Core| DB[(PostgreSQL)]
```

## Ownership

The API issues identities and owns long-lived data. The gateway verifies an access token and binds the subject to the socket. Each room has one writer. Clients submit **intent** and render snapshots. A room serializes time, membership, readiness, tag validation, energy, health, and scores. A disconnected player cannot act. Timers continue unless the host calls a safety pause. Snapshot loss can be recovered by reading a newer snapshot.

The server can check whether a reported marker belongs to an eligible participant. It cannot prove that a camera saw it. Copied badges and modified clients remain risks. Keep play private and unranked. Never send frames to an operator or server.

```mermaid
sequenceDiagram
  participant U as Participant
  participant P as API
  participant S as Game server
  U->>P: Establish guest or registered session
  P-->>U: Short-lived access token and rotating refresh token
  U->>S: Authenticate, create or join private room
  S-->>U: Roster and temporary badge
  U->>S: Confirm consent, arena and readiness
  S-->>U: Countdown and authoritative snapshots
  U->>S: Report observed game badge
  S-->>U: Decision and updated state
  S->>P: Submit completed result with stable match ID
  P-->>S: Committed or already recorded
```

## Deployment boundary

Start with one game process. Redis reserves room codes but is not an event log. Multi-node routing needs owner-aware ingress and a recovery design before horizontal scaling. A process failure can end live rooms. Maintain a separate internal HTTP/2 listener for gRPC and restrict it to the service network. Use TLS at the public edge. See the progress log for which parts have run.

## Consistency and failure boundaries

A gateway caps sockets at 4,096 per process and limits outbound queues to 32 frames. Each of up to 1,024 rooms has a 64-entry inbox. Its actor owns mutable state and serializes snapshots synchronously. A full queue disconnects a slow reader. Clients recover by reauthenticating and retrieving a fresh snapshot. No client clock or badge observation determines a score.

The actor writes the final protobuf to Redis before the finish broadcast. The API commits match, outcome, participant, achievement and aggregate updates in a single transaction. The consumer compares the current queue head before removing it. [ADR 3](adr/0003-results.md) describes the tradeoff. Go has no SQL credentials. Mutual friend lookup flows from the API to a private Redis-backed presence endpoint. Neither UI can reach that endpoint directly through the public gateway.
