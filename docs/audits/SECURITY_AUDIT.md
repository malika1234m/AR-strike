# Defensive security and privacy audit

Scope was source review, dependency advisories and owned disposable test services. No external systems were probed.

| ID and severity | Component and cause | Reproduction | Remedy and verification | Status and residual risk |
|---|---|---|---|---|
| SEC01 High | Go 1.26.4 standard library and old x/net advisory exposure | Run govulncheck from game-server-go | Upgrade Go to 1.26.12 and x/net to 0.65.0, update sums and Docker builder. Repeat returned no vulnerabilities | Resolved in scanned source. Image scans remain separate |
| API01 High | Session rotation and logout raced and routine request details appeared in logs | Concurrent private test calls | User locks, family replay rejection, quieter framework logs and opaque correlation IDs. Auth integration passed | Verified for tested flows. Review error sinks before central export |
| MP01 High | Unbounded pre-auth time on bad input | Read socket deadlines | Fixed handshake budget and connection cap. Live errors checked | Partial. Edge flood controls still need staging validation |
| SEC02 High | Development Redis and internal RPC rely on network isolation and plaintext transport | Inspect Compose networks and gRPC credentials | No public ports, internal service key and explicit deployment gate. Compose configuration validated | Open for production. Require Redis ACLs and TLS, internal encrypted authenticated transport and IAM review |
| AR01 High | Permission task could outlive gameplay | Inspect camera state transitions | Active-only gate, cancellation and local roster matching. Synthetic tests passed | Physical cancellation pending. A reported observation is untrusted |

JWT checks restrict algorithm, issuer, audience, expiry, current role and a live non-suspended family. API passwords use Identity hashing. SQL parameters use EF or interpolated database APIs. Match details require participation. Admin groups enforce a role on the server. The UI uses escaped React text and memory-only bearer credentials. Nginx restricts scripts and framing. No cookie authorization or permissive cross-site access was added. No camera frames, biometrics, audio or coordinates are used for server decisions.

Residual concerns include periodic socket revocation, account enumeration, direct friend requests by known ID, guest lifetime, incomplete history secret scanning, optional exporter configuration, backup encryption and staging IAM. Require a separate release security review. No crash analytics provider was activated.

## SEC03 · Critical · Nginx runtime

Trivy reported 9 critical and 96 high findings on the admin image at 97cb163. The old 1.28 Alpine base included stale runtime libraries and optional modules. Reproduce with the image job in [run 49780508174](https://github.com/malika1234m/AR-strike/actions/runs/49780508174). The API and game image checks passed in that run. The admin scan stopped the job before secret scanning.

The admin and gateway now use a shared slim 1.30.6 stage pinned to the published multi-platform digest. Alpine upgrades run at build time and both final stages run as UID 101. CI explicitly checks all four images without suppressing unfixed findings. Development, test and staging manifests passed configuration checks. Status remains open until the rebuilt images pass Trivy. Do not deploy a failed revision.
