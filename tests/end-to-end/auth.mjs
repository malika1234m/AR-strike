import { randomUUID } from "node:crypto";
import assert from "node:assert/strict";
const base = (process.env.API || "http://127.0.0.1:8088") + "/api/v1/";
async function request(
  path,
  status,
  data,
  token,
  method = data ? "POST" : "GET",
) {
  const headers = { "Content-Type": "application/json" };
  if (token) headers.Authorization = "Bearer " + token;
  const response = await fetch(base + path, {
    method,
    headers,
    body: JSON.stringify(data),
  });
  assert.equal(response.status, status, path + " returned " + response.status);
  if (status === 200) return response.json();
}
const credentials = {
  username: "t" + randomUUID().replaceAll("-", "").slice(0, 16),
  password: randomUUID(),
};
await request("players/me", 401);
await request("auth/register", 400, { ...credentials, password: "short" });
let user = await request("auth/register", 200, credentials);
await request("auth/register", 409, credentials);
await request("admin/summary", 403, undefined, user.accessToken);
await request("admin/live", 403, undefined, user.accessToken);
await request(
  "players/me",
  400,
  { avatar: "unknown" },
  user.accessToken,
  "PUT",
);
await request(
  "players/me",
  200,
  { avatar: "nova", haptics: false },
  user.accessToken,
  "PUT",
);
const fresh = await request("auth/refresh", 200, {
  refreshToken: user.refreshToken,
});
assert.notEqual(user.refreshToken, fresh.refreshToken);
await request("auth/refresh", 401, { refreshToken: user.refreshToken });
await request("players/me", 401, undefined, fresh.accessToken);
user = await request("auth/login", 200, credentials);
assert.equal(
  (await request("players/me", 200, undefined, user.accessToken)).profile
    .avatar,
  "nova",
);
await request("auth/logout", 204, undefined, user.accessToken, "POST");
await request("players/me", 401, undefined, user.accessToken);
user = await request("auth/login", 200, credentials);
await request("players/me", 204, undefined, user.accessToken, "DELETE");
await request("auth/login", 401, credentials);
console.log(
  "PASS · validation, registration, role boundaries, profile settings, rotation, reuse, logout, deletion",
);
const racing = await request("auth/guest", 200, {});
const [rotated, loggedOut] = await Promise.all([
  fetch(base + "auth/refresh", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ refreshToken: racing.refreshToken }),
  }),
  fetch(base + "auth/logout", {
    method: "POST",
    headers: { Authorization: "Bearer " + racing.accessToken },
  }),
]);
assert.equal(loggedOut.status, 204);
assert([200, 401].includes(rotated.status));
if (rotated.ok)
  await request(
    "players/me",
    401,
    undefined,
    (await rotated.json()).accessToken,
  );
await request("players/me", 401, undefined, racing.accessToken);
console.log("PASS · concurrent logout and rotation leave no active session");
