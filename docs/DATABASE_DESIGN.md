# Storage and recovery

PostgreSQL belongs to the API. Users have one profile and aggregate row. Refresh tokens are stored as digests and indexed by family and expiry. A ten-minute worker deletes up to 2,000 expired records per pass. Friends have a composite sender-recipient key and two cascading foreign keys. Requests lock both users in UUID order. Matches reference season and mode. A single outcome and one participant row per account and match support history. Achievements are unique per user and award. Moderation retains minimal actor, subject, action and time.

ArenaSocial adds the friends table, recipient index, two mode seeds and a report date index. Apply with the new API before enabling new clients. Preserve the database and avoid a down migration after recording new modes. A down migration removes social data and can violate match foreign keys. Restore a tested snapshot into an isolated replacement before rollback.

CameraModes seeds Search and Destroy (4), Free-for-All (5) and Gun Game (6). MatchResults.SoloWinner holds a nullable user ID with deletion setting it to null. Solo participants use SOLO and retain individual elimination counts. The API computes a unique winner from those counts, so a tied lead never receives win XP. Deploy the API migration before accepting these matches.

Redis belongs to the game. Presence leases last 40 seconds with conditional renewal and release. Join counters last ten seconds. Room reservations use a two-hour TTL with an earlier room cap. Results queues have an 8,192-item ceiling, one-day deduplication markers and a 256-item invalid list with a seven-day expiry after its last write. Keep append-only persistence and noeviction. Do not expose Redis or rely on network isolation alone in production.

[Read-only query plans](evidence/query-plans.txt) cover XP ordering, newest reports and participant history. The report table was empty, so index choice is evidence of the plan only. A custom-format pg_dump was restored into a separate database and the single match verified. Guest retention and audit deletion policy require an owner decision.
