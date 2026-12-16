# Operations and security

## Local access

The default Nginx gateway binds only to 127.0.0.1 on EDGE_PORT (8088 by default). Keep the database, Redis, service ports, gRPC and game metrics private. Configure trusted HTTPS and WSS before mobile access. The host TLS example in infrastructure/nginx/tls.conf.example proxies to the local gateway. Replace its example DNS and key paths, test with nginx -t and verify certificate renewal. Terminate or mutually authenticate internal service traffic across any untrusted network. Local gRPC uses HTTP/2 cleartext plus a service key inside the isolated network.

Register a named user through Unity or POST /api/v1/auth/register. Do not promote a guest. A database operator can bootstrap the first administrator in the interactive terminal. Run `docker compose exec postgres psql -U strike` and substitute the registered lowercase account in this query.

```sql
UPDATE "Users" SET "Role" = 'Admin'
WHERE "Username" = 'your_registered_username'
AND "PasswordHash" IS NOT NULL RETURNING "Id", "Username", "Role";
```

Verify one intended row changed and sign in again. No password or admin JWT is seeded. Account changes are restricted on the API, logged to AuditLogs and cannot target admins. The operations view polls every five seconds. Match settings are displayed read-only. A lobby host configures capacity, duration and score. Processing latency measures room handling time and rejection ratio includes invalid commands. These values are cumulative per process.

## Secrets and privacy

Compose generates 48 random bytes per key on first boot. Separate volumes hold the database key and service keys. Limit access to Docker and volume backups. For production, use managed secrets, rotated keys and a maintenance window for switching shared signing keys. Losing the database key volume does not reset an existing PostgreSQL role. Use a database administrator for coordinated credential rotation.

Passwords use the ASP.NET Identity password hasher. Access tokens expire after 20 minutes. Refresh credentials expire after 14 days and only their SHA-256 digests are stored. Clients must serialize refresh. Session replay revokes the family. A running socket checks expiry on inbound commands and rechecks active status after a minute of activity. Allow for delayed suspension. Avoid logging tokens, room codes, invitation URLs or raw request bodies.

The camera client has no upload endpoint. A badge observation is an untrusted claim and anyone with room access can learn the roster. Never use the observation for identity verification, location inference, ranked rewards or enforcement. Pause and exit stay available. Require physical supervision, explicit consent and local rules before testing outside simulation.

Suggested initial retention for private deployments is removal of expired refresh records daily, guest data after 30 days of inactivity, and reports and audits after 90 days unless a legal hold applies. Schedule and verify those jobs before launch. This version implements account deletion and cascading removal of profile, statistics, refresh sessions, reports and participation entries. Scores, pseudonymous audits and existing backups can survive deletion. Keep backups encrypted and age them out under the same policy.

## Monitoring and resilience

To enable optional monitoring, set GRAFANA_PASSWORD to a securely generated value and DISABLE_GRAFANA_ADMIN=false before the first initialization. Run `docker compose --profile monitoring up -d`. Open Grafana on loopback port 3030 with the admin user and configured password. Select the provisioned Arena data source. Inspect strike_connected, strike_rooms, rate(strike_commands_total[5m]) and rate(strike_rejections_total[5m]). Prometheus scrapes privately every ten seconds. To export API request traces, set OTEL_EXPORTER_OTLP_ENDPOINT to a reachable internal OTLP collector and recreate the API.

Each active room is owned by one process. Keep INSTANCE_ID unique and stable. Monitor the Redis queue results:INSTANCE_ID, RAM and AOF health. A long outage, malformed queue head, overflow, or shutdown before enqueue can delay or lose a result. Do not discard the queue to resolve a backlog. Preserve it and investigate RPC failures. Drain players, check queue depth and stop admissions before deploying. The API’s match UUID constraint makes retries idempotent. There is no failover for running rooms or multi-node routing yet.

## Backup and restore

Use a private encrypted location with restrictive file permissions. Keep dumps outside Git. This example restores into a **new** scratch database and leaves the live one alone. Run it from the checkout root.

```sh
umask 077
docker compose exec -T postgres pg_dump -U strike -Fc strike > ../strike.dump
docker compose exec -T postgres createdb -U strike strike_restore
docker compose exec -T postgres pg_restore -U strike --exit-on-error --no-owner -d strike_restore < ../strike.dump
docker compose exec -T postgres psql -U strike -d strike_restore -c 'SELECT count(*) FROM "Matches"'
```

Compare migrations, users and outcomes against the backup point. Restore to a separate instance for disaster recovery. Switch traffic only after authentication, a test match and a duplicate completion check pass. Back up service keys separately. Never delete persistent volumes when troubleshooting.

## Staging and deployment

Terraform in infrastructure/terraform defines three immutable ECR repositories and a private EC2 instance. It requires explicit existing networking, image, IAM instance profile and security group inputs. No AWS resources are needed for the local MVP. Review [costs](COSTS.md) before creating a plan. Do not apply without explicit cost approval.

Use a hardened x86_64 image with SSM Agent, Docker Compose, AWS CLI, host TLS termination and controlled egress to ECR, SSM and required base-image registries. Provide SSM and ECR read permissions to the instance. Put the reviewed release’s Compose, infrastructure and scripts tree at /opt/ar-strike. Use a private ingress or VPN. Restrict inbound traffic to the authorized TLS endpoint. Keep all data volumes and keys across releases.

The checks workflow verifies builds, tests, audits and image scans. Configure a protected GitHub staging environment, required reviewers, OIDC trust scoped to the repository and environment, and AWS_REGION, STAGING_ROLE and STAGING_INSTANCE variables. The manual main-only workflow verifies images locally, pushes commit-tagged images and calls the host deployment script over SSM. Review the SSM command result and probe health and a fresh match. Reuse scripts/deploy.sh with a previous compatible revision for rollback. Database changes require their own restore or forward repair plan. The workflow assumes host configuration was synced separately. It does not create infrastructure or manage certificates.

## Troubleshooting

- **No readiness** — inspect `docker compose ps -a` and `docker compose logs --tail=50 api game nginx`. Check successful init, retained key volumes, free disk and database migration access.
- **Session rejected** — check host clocks and key agreement. Ensure HTTP proxy exclusions include the internal API and game hostnames. Sign in again on expiry. A failed connection can hold presence for up to 40 seconds.
- **Room cannot start** — require both teams, a size difference no greater than one, all connected and ready, and the current host. A change to settings clears readiness.
- **Registry certificate failure** — use a trusted builder or mount your organization’s CA as a temporary BuildKit secret. Never commit it or disable TLS verification. VFS storage may duplicate entire SDK layers. Use native development or a larger builder.
- **Blank camera** — check OS permission, foreground state, XR loader, AR background renderer and grayscale support. Keep play in simulation while diagnosing.

## Alpha observability changes

The monitoring profile now scrapes game and API counters and loads strike.yml. Inspect strike_result_queue, strike_store_failures_total, strike_redis_up, strike_api_errors_total and strike_reconnections_total. Check the current alert in the Prometheus rules view before routing notifications. Configure external receivers separately. See [deployment gates](DEPLOYMENT_GUIDE.md) for rollout and internal security requirements.
