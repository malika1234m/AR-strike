# Client audit

One generator wires Arena, XR origin, session, feed and background. No authored prefab overrides or localization catalogs were available. The IMGUI paths are source-controlled. The editor, touch input, rendering and permission prompts were unavailable. No physical results can be inferred from a successful parser run.

| ID and severity | Component and cause | Reproduction | Remedy and verification | Status and remaining risk |
|---|---|---|---|---|
| UI02 High | Session callbacks and unbounded reads could leave a stale room | Expire a room during disconnect or exit during login | Connection and message deadlines, detached callbacks, operation epoch, retry screen, on-socket refresh. Portable renewal and live reconnect passed | Partial. App-switch and expired-room UI pending |
| AR01 High | Camera permission coroutine survived screen changes and frames allocated copies | Leave during permission prompt or become inactive | Cancel setup, disable feed outside active play, reuse grayscale buffer, validate aliases. 1,024 rotated synthetic badges and malformed inputs tested | Partial. Permission interruption, unsupported hardware, pose and battery pending |
| OPS01 Medium | Admin polling could complete out of order and lacked audit visibility | Change tab or search during refresh | Abort stale requests, paginate, view history, sample real resource metrics. Node tests and Chromium smoke flow passed | Verified for tested paths. No long outage or large report corpus tested |
