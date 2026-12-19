# HTTP services

Use the same-origin gateway and prefix paths with /api/v1. OpenAPI is served at /openapi/v1.json. Send JSON and a bearer access token except during initial registration, login, guest issuance or refresh. Do not log request bodies. Success typically returns 200 JSON or 204 without a body. Handle 400 invalid input, 401 inactive session, 403 role denial, 404 unavailable resource, 409 duplicate or capacity, 429 throttle and 503 unready.

| Method and suffix | Contract |
|---|---|
| POST auth/register, auth/login, auth/guest | Username and password for accounts. Guest needs no credentials. Returns ID, name, short access token, rotating refresh token and expiry. |
| POST auth/refresh, auth/logout | Refresh accepts refreshToken. Reusing a spent token revokes that family. Logout needs a bearer token and revokes its family. |
| GET session | 204 only for a current subject, role and session |
| GET, PUT, DELETE players/me | Card, daily and weekly play, awards, recent XP and mutual online count. PUT accepts avatar and haptics. Delete removes the current account. |
| GET players/{id}/stats, game-modes, achievements, leaderboards | Authenticated views. Optional integer season filter on rankings. |
| GET matches/history, matches/{id} | Latest 50 or participant-scoped detail. History includes modeId, team, eliminations and nullable soloWinner. Solo records have zero team scores. |
| POST invitations | Eight uppercase base32 characters in code. Returns QR rows with modules encoded as 1 or 0. Does not confer room access. |
| GET friends, POST or DELETE friends/{id} | Up to 100 relations. Reciprocal POST accepts. Only mutual contacts reveal presence. DELETE removes either direction. |
| POST reports | Subject GUID and 3–500 character reason |
| GET admin/live, admin/summary | Admin only. Live actor and resource metrics. Summary accepts zero-based page and username q up to 40 characters. Page size 20 per collection. |
| PUT admin/accounts/{id} | Admin-only suspended boolean. Audit and revocation run in the same transaction. |

Internal HTTP/2 port 5010 accepts authenticated Results.Complete calls only for the service key. Internal live, presence and metrics routes stay behind the network boundary. The API probe queries the seeded Energy Hunt row. The game probe checks Redis.
