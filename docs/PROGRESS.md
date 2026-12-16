# Implementation log

Initial inspection found an empty main branch. Docker Compose and Node were available. The system command named go was unrelated to the Go SDK. Toolchains are installed outside the checkout. Unity, Android SDK and Xcode are unavailable on this Linux host. See [gates](ROADMAP.md).

## 1 · Foundation

Verified native Go 1.26.4 and .NET 10 builds against Compose PostgreSQL 17 and Redis 7. Applied the initial EF migration to an empty database, inspected 13 application tables, checked both readiness endpoints and fetched the OpenAPI document. Compose configuration validated. The local harness publishes only loopback database ports. This check did not build the service images.

## 2 · Multiplayer

Passed the Node end-to-end lobby exercise against native services and container databases. Two separate guest JWTs joined one private room on opposite teams. Missing consent was rejected and both peers reached READY. Added bounded room actors, Redis presence leases, host migration, reconnect handling, credential hashing and rotating refresh tokens.

## 3 · Team Deathmatch

Verified a real network match through host-only start, countdown, emergency pause, resume, disconnect, reconnect, four accepted tags, scoring and victory. Go race tests exercise concurrent independent rooms, draw at deadline, duplicate rejection across reconnects, host migration, energy, elimination, frozen pause time, respawn and protection.

## 4–5 · Mobile and AR

Two instances of the actual portable C# session class authenticated, joined, started and confirmed a tag against the live services under .NET 10. Exercised 1,024 generated rotated ArUco Original IDs and empty-roster rejection. Checked the conversion API against the 6.0.6 package source. The centered decoder assumes high contrast and square alignment. No Unity import, Editor test, visual review of the Unity UI, SDK build, AR tracking, permission or device test ran. These remain release gates.

## 6 · Persistent services

Passed four xUnit cases including simultaneous submission of the same match to PostgreSQL. Passed end-to-end registration, validation, role rejection, preferences, refresh rotation and reuse revocation, logout and deletion. The simulated match now also verifies the authenticated gRPC call via resulting SQL history, XP, achievements, accuracy and seasonal rankings.

## 7 · Operations

React build, TypeScript, dashboard test and npm audit passed. Chromium exercised administrator sign-in, reports, account list, mobile width and sign-out. The browser simulation reached victory. The final Go race run included a shared actor with 16 concurrent admissions. The API trace exporter is opt-in. See [load observations](PERFORMANCE.md).

Six runtime services passed health probes. The database, Redis, API, game server, admin and Nginx ran together. Both Node suites and the portable C# suite passed through Nginx. Native builds supplied the client assets, static Go binary and self-contained Linux .NET publish to temporary runtime Dockerfiles for this check. The original multi-stage Docker build is unverified. This environment’s builder did not trust the proxy CA during module download, and VFS copied SDK layers against an 8 GB disk. Local Compose probes now ignore proxies for loopback and internal host names bypass external HTTP proxies.

Unity sources passed a C# 9 syntax parse under Editor, Android and iOS preprocessor symbols. This does not check Unity bindings. Terraform formatting and Compose configuration passed. GitHub-hosted workflows, AWS, TLS termination with real certificates, backups, Grafana, Prometheus and an OTLP collector were not exercised. No paid resources were created.

## Open work

Complete mobile release gates, field-test recognition, add QR invitation scanning, polish touch accessibility, tune match configuration in the admin UI, enforce retention jobs, add durable delivery before process exit, and implement multi-node ingress and recovery. Progression has one seeded season. Defer phase 8, ranked play and public deployment.
