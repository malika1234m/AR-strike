// Node 22+ uses built-in fetch and WebSocket. No test credentials are stored.
import assert from "node:assert/strict";
import { randomUUID } from "node:crypto";
import { setTimeout as delay } from "node:timers/promises";
const base = process.env.API || "http://127.0.0.1:8088";
const ws = process.env.SOCKET || base.replace(/^http/, "ws") + "/ws/v1";
export async function api(path, init = {}, status = 200) {
  const response = await fetch(base + "/api/v1/" + path, init);
  assert.equal(response.status, status, path + " returned " + response.status);
  if (status === 200) return response.json();
}
export async function connect(user) {
  const socket = new WebSocket(ws);
  let sequence = 0,
    matchId,
    last;
  const pending = new Map();
  socket.onmessage = ({ data }) => {
    const message = JSON.parse(data);
    if (message.snapshot) {
      last = message.snapshot;
      matchId = message.matchId;
    }
    pending.get(message.replyTo)?.(message);
  };
  await new Promise((resolve, reject) => {
    socket.onopen = resolve;
    socket.onerror = reject;
  });
  const send = (type, fields = {}, expected = "") =>
    new Promise((resolve, reject) => {
      const eventId = randomUUID();
      const timer = setTimeout(
        () => reject(Error("No reply for " + type)),
        5000,
      );
      pending.set(eventId, (event) => {
        pending.delete(eventId);
        clearTimeout(timer);
        if (event.error !== expected)
          reject(Error(type + ": " + (event.error || "unexpected success")));
        else resolve(event);
      });
      socket.send(
        JSON.stringify({
          version: 1,
          seq: ++sequence,
          eventId,
          type,
          matchId,
          ...fields,
        }),
      );
    });
  const auth = await send("AUTHENTICATE", { token: user.accessToken });
  assert.equal(auth.playerId, user.id);
  return { send, close: () => socket.close(), state: () => last };
}
const a = await api("auth/guest", { method: "POST" });
const b = await api("auth/guest", { method: "POST" });
const host = await connect(a);
let guest = await connect(b);
try {
  const room = await host.send("LOBBY_CREATE", {
    settings: { capacity: 2, limit: 1 },
  });
  const code = room.snapshot.code;
  const joined = await guest.send("LOBBY_JOIN", { code });
  assert.equal(room.matchId, joined.matchId);
  assert.deepEqual(
    joined.snapshot.players.map((p) => p.team),
    ["RED", "BLUE"],
  );
  await host.send("PLAYER_READY", { ready: true }, "consent_required");
  const ready = { ready: true, consent: true, arenaSafe: true };
  await host.send("PLAYER_READY", ready);
  assert.equal(
    (await guest.send("PLAYER_READY", ready)).snapshot.phase,
    "READY",
  );
  console.log(
    "PASS · two distinct guests, shared room, balanced teams, consent and readiness",
  );
  await guest.send("MATCH_START", {}, "host_only");
  await host.send("MATCH_START");
  for (let i = 0; i < 60 && host.state().phase !== "IN_PROGRESS"; i++)
    await delay(100);
  assert.equal(host.state().phase, "IN_PROGRESS");
  await host.send("PAUSE");
  const marker = joined.snapshot.players[1].marker;
  await host.send("TAG_REQUEST", { marker }, "inactive");
  await host.send("RESUME");
  guest.close();
  await delay(500);
  guest = await connect(b);
  const rejoined = await guest.send("RECONNECT", { code });
  assert.equal(rejoined.snapshot.players[1].marker, marker);
  for (let i = 1; i <= 4; i++) {
    const event = await host.send("TAG_REQUEST", { marker });
    assert.equal(event.type, "TAG_ACCEPTED");
    assert.equal(event.snapshot.players[1].health, 100 - 25 * i);
    if (i < 4) await delay(425);
  }
  assert.equal(host.state().phase, "COMPLETED");
  assert.equal(host.state().winner, "RED");
  assert.equal(host.state().red, 1);
  console.log(
    "PASS · host checks, countdown, pause, reconnect, four tags and RED victory",
  );
  const headers = { Authorization: "Bearer " + a.accessToken };
  let history = [];
  for (let i = 0; i < 40 && !history.length; i++) {
    await delay(250);
    history = await api("matches/history", { headers });
  }
  assert.equal(history[0]?.id, room.matchId);
  assert.equal(history[0].xp, 74);
  const me = await api("players/me", { headers });
  assert.equal(me.stats.wins, 1);
  assert.equal(me.accuracy, 1);
  assert.equal(
    (await api("achievements", { headers })).filter((x) => x.unlocked).length,
    2,
  );
  await api("matches/" + room.matchId, { headers });
  await api("leaderboards?season=1", { headers });
  console.log(
    "PASS · authenticated gRPC completion, SQL history, XP, accuracy and achievements",
  );
} finally {
  host.close();
  guest.close();
}
