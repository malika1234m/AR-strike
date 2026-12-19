# Database audit

| ID and severity | Component and cause | Reproduction | Remedy and verification | Status and remaining risk |
|---|---|---|---|---|
| API02 Medium | Report sorting lacked an index, expired refresh data accumulated and edge clients shared one bucket | Inspect migration and auth partition key behind Nginx | Created date index, bounded expiry worker, edge-only client IP partition. Fresh migration, duplicate SQL submission and read-only plans passed | Partial. Worker soak, reverse-proxy stress and retention rules pending |
| DB01 Medium | New relationships could multiply under simultaneous requests without pair ordering | Submit reciprocal friend requests | Order user locks, use a composite key, bound both lists and condition presence on acceptance. Live create, accept and remove passed | Sequential flow verified. Crossed requests need concurrency stress |

The disposable database was PostgreSQL 17.12. See [schema and restore evidence](../DATABASE_DESIGN.md). Redis tests ran on 8.0.2. Compose still targets 7. Never use the load scripts on customer data.
