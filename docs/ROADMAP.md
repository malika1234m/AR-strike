# Implementation gates

1. **Foundation** — start PostgreSQL and Redis, migrate an empty database, build both services and probe readiness. Establish versioned contracts.
2. **Multiplayer** — obtain two distinct guest identities, connect via authenticated WebSockets, create and join the same room, check teams and readiness.
3. **Team Deathmatch** — prove timeouts, tags, rejection, scoring, protection, pause, reconnect, expiry and concurrency under the race detector.
4. **Unity simulation** — bring up the same network loop, lobby and HUD in an LTS editor. Exercise a match without a camera.
5. **AR** — pair registered markers with local camera processing. Gate release on permission, tracking, thermal, exit and marker tests on both platforms.
6. **Persistence** — exercise account lifecycle, history, rewards, permissions and idempotent completion against a real database.
7. **Operations** — measure load, instrument and secure staging, validate restore and build pipelines, review costs before any provisioning.
8. **Extensions** — defer additional modes, LAN discovery and advanced AR until the core is stable. Competitive ranking stays disabled.

Independent server and tooling checks can proceed when device checks require another machine. A device gate stays open until it has been observed on hardware.
