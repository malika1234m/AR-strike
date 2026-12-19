# Release gates

Current classification is development alpha. Evidence is linked from the [final audit](audits/FINAL_SYSTEM_AUDIT.md).

- [x] Native game and API build, clean database migration and readiness.
- [x] Dashboard checks, build and Chromium operator smoke flow.
- [x] Guest and registered sessions, refresh, logout, roles and profile updates.
- [x] Consent withdrawal, balance, simulated tags, host pause, respawn, reconnect and persistence.
- [x] Local dependency scans and non-destructive SQL plans.
- [x] Isolated dependency interruption and PostgreSQL restore.
- [ ] Final workflow green including multi-stage builds and container and secret scans.
- [ ] Licensed Unity import, Test Runner suites, signed Android and iOS builds.
- [ ] Physical safety, exit, camera shutdown, accessibility, frame timing and battery matrix.
- [ ] Resolve SEC03 and high production security findings, review IAM and verify protected staging approval.
- [ ] Verify crash and queue recovery, load on representative networks and release rollback.
