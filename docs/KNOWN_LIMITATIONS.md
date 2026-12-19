# Known limits of the development alpha

- No Unity import, signed Android or iOS build, performance profile or physical-device approval. Text fitting, screen reader compatibility, native sharing, QR capture, permissions, vibration and emergency exit need field testing.
- The scanner covers the frame but requires one current badge under the reticle to fire. Occlusion, severe tilt or blur can prevent a lock. Copied badges and modified clients can misreport observations. Never treat a badge as proof. Simulation remains available. No public competition.
- Four team modes, two solo modes and an offline target exercise are present. Search and Destroy uses two on-screen sites without location checks. Infection and cooperative scoring remain unavailable. Quick Play opens a private room. No public matchmaking, full timeline, season unlocks, voice lines, localization or dedicated maintenance page.
- Some data appears on the next refresh. Friend presence is approximate. Medic support and tokens are in live snapshots and the result payload, but historical participant records do not retain the two additional counts.
- Rooms live in a single process. Redis protects queued results only. Restarting active matches, rebuilding state on another node and surviving loss of the Redis volume remain unsupported.
- Internal service authentication, encrypted transport, retention, deployment protection, container scanning and a production rollback drill are release blockers. See the [security audit](audits/SECURITY_AUDIT.md).
