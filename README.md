# AR Strike

![Unity 6 LTS](https://img.shields.io/badge/Unity-6_LTS-222222)
![Go](https://img.shields.io/badge/Go-1.26-007d9c)
![.NET](https://img.shields.io/badge/.NET-10-512bd4)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-336791)
![Redis](https://img.shields.io/badge/Redis-7-cc3333)

AR Strike is a private, unranked game with Team Deathmatch, Search and Destroy, Free-for-All, Gun Game, Medic and Energy Hunt for supervised recreational arenas. The Go server decides the outcome of each virtual tag. The Unity client reads temporary badges locally and sends only game events. Two simulated players can complete a match without a camera.

**Status** — Development alpha. The Unity scene, mobile builds and physical AR experience still require device verification. See [progress and limitations](docs/audits/FINAL_SYSTEM_AUDIT.md) before organizing a session.

![Two simulated guests in a live match through the browser playtest](docs/media/playtest.png)

## Play with friends

On a phone, choose **Create custom**, select a mode, open a private lobby and invite friends. **Quick Play** starts a Team Deathmatch lobby. The host can change the rules before everyone readies up.

- **Search and Destroy** gives each player one life per round. Plant or defuse at virtual site A or B. Teams swap sides each round.
- **Free-for-All** tracks individual wins. **Gun Game** advances the player through five different arcade emitters.
- **Team Deathmatch** awards a team point per elimination. Medic and Energy Hunt are also available.

At zero HP the camera shuts off. Search and Destroy players return next round. Other modes use a two-minute respawn timer, adjustable from 10 to 180 seconds. Living players regain 10 HP per second after five seconds without damage. See the [full rules](docs/GAME_DESIGN_DOCUMENT.md).

## Camera play on phones

The Unity mobile client uses the rear camera by default. Join the same private room and open **Badge** on each phone. For simultaneous play, display or print each player's own badge separately. With two phones and no prints, one player can tap **My badge** during the match while the other scans, then swap. Keep all four edges and the white border visible. Older badge prints are incompatible.

After both players consent, confirm a safe space and start the match. Allow camera access. Center the other player's badge until **LOCKED** appears, then tap **FIRE**. A standard hit removes 25 HP and updates both phones. Gun Game damage varies by stage. The camera processes only registered game patterns locally. [Build and test notes](docs/MOBILE.md) cover camera permissions, limitations and the optional XR provider. No signed mobile binary is included.

## Browser simulation

Install Docker with Compose v2 and Node 24. From the checkout root, run the following command and wait for the six long-running services to be healthy. The one-time key initializer exits successfully.

```sh
docker compose up --build
```

In a second terminal, run the playtest.

```sh
node scripts/playtest.mjs
```

Open [the arena](http://127.0.0.1:3000). Choose **Start match**. Two guest clients authenticate, share a room and start a one-minute match. Play as Red and tap **Tag target** four times. This test uses real backend messages and creates persistent guest and match records. It runs on a local test database by default. Close the browser and use `docker compose down` to stop the backend while retaining data.

| Component | Start or inspect |
|---|---|
| Unity mobile | [Install Unity and generate the scene](docs/MOBILE.md) |
| Go game server | ws://127.0.0.1:8088/ws/v1 and [readiness](http://127.0.0.1:8088/game/health/ready) |
| ASP.NET Core | [OpenAPI](http://127.0.0.1:8088/openapi/v1.json) and [readiness](http://127.0.0.1:8088/health/ready) |
| React administration | [Console](http://127.0.0.1:8088) and [administrator setup](docs/OPERATIONS.md) |
| PostgreSQL and Redis | Private Compose network and named volumes |
| Prometheus, Grafana and OTLP | [Optional monitoring](docs/OPERATIONS.md) |

`make up` starts Compose in the background. `make integration` runs account tests, two Node participants and three portable C# clients against the gateway. Install the .NET 10 SDK for the last test. [Development and testing](docs/DEVELOPMENT.md) covers native builds and the test database. The clean multi-stage image build has not been verified in the original cloud workspace. [Progress](docs/audits/FINAL_SYSTEM_AUDIT.md) records the runtime verification method.

## How the game fits together

The mobile client owns camera permissions, badge observation, controls and presentation. WebSockets deliver authenticated commands to isolated room actors. The server assigns teams and controls time, energy, health, elimination, respawn and score. Redis stores short-lived leases and queues finished results. The API writes each result once to PostgreSQL via an authenticated internal RPC. The administrator sees aggregate state and reports. Camera images remain on the phone.

![Administration console showing a completed match](docs/media/admin.png)

Use only with consenting participants, walk in a clear controlled area and stop when conditions change. Exit is always available. Marker observations can be fabricated. Keep competitive ranking disabled.

- [Architecture and sequence diagram](docs/ARCHITECTURE.md) · [API, protocol, lifecycle and schema](docs/NETWORK_PROTOCOL.md)
- [Unity and badges](docs/MOBILE.md) · [Load observations](docs/PERFORMANCE_REPORT.md)
- [Operations, security, deployment and recovery](docs/OPERATIONS.md) · [Cost assumptions](docs/COSTS.md)
- [Roadmap](docs/ROADMAP.md) · [Decisions](docs/adr) · [Verification tracker](docs/ENGINEERING_PROGRESS.md)
