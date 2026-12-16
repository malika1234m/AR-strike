# Deployment gates

Use [operations](OPERATIONS.md) for the existing network, provisioning and operator procedure. No infrastructure was applied during the audit. Keep production separate from the development key generator and test override. Terminate TLS at a trusted gateway, restrict private traffic between services, require authenticated Redis and encrypt internal RPC across hosts. The Compose Redis is isolated but has no password. Only trust X-Real-IP when Nginx overwrites it and direct API access is impossible.

1. Require a passing Verify workflow and reviewed commit. Set required reviewers in GitHub for staging and production. The repository references staging. Approval policies must be checked in GitHub settings.
2. Back up PostgreSQL and Redis, restore into an isolated test environment, and stop new room admission. Wait for active matches to finish and the result queue to drain. Retain INSTANCE_ID.
3. Apply the API migration first, then game, edge, dashboard and mobile. Inject RELEASE_VERSION with the immutable revision. Check both probes, member access and a synthetic private match. Verify Prometheus target health and result delivery.
4. Roll back application images using the previous approved digest. Preserve additive schema changes while new mode records exist. For incompatible schema changes use an isolated tested restore with a recovery point agreed by the operator.

Terraform plan, IAM review, TLS renewal, image scans and protected environment enforcement require independent signoff. Never expose 5010, 5011, 5012, Redis, PostgreSQL or raw metrics to clients.
