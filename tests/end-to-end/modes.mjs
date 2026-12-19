import assert from "node:assert/strict";
import { setTimeout as delay } from "node:timers/promises";

// Reuse the two authenticated connections after TDM. These checks use real
// server time and the same commands as the camera client.
export async function verifyModes(host, guest, user, api) {
  const headers = { Authorization: "Bearer " + user.accessToken };
  const ready = { ready: true, consent: true, arenaSafe: true };
  async function until(client, test, message, timeout = 8000) {
    const end = Date.now() + timeout;
    while (!test(client.state())) {
      if (Date.now() >= end) throw Error(message);
      await delay(75);
    }
  }
  async function start(settings) {
    const room = await host.send("LOBBY_CREATE", { settings });
    await guest.send("LOBBY_JOIN", { code: room.snapshot.code });
    await host.send("PLAYER_READY", ready);
    await guest.send("PLAYER_READY", ready);
    await host.send("MATCH_START");
    await until(guest, (s) => s.phase === "IN_PROGRESS", "guest countdown");
    await until(host, (s) => s.phase === "IN_PROGRESS", "host countdown");
    return room.matchId;
  }
  async function finish(id, modeId) {
    await until(guest, (s) => s.phase === "COMPLETED", "no final snapshot");
    const solo = modeId !== 4;
    assert.equal(guest.state().winner, solo ? user.id : "RED");
    let record;
    for (let i = 0; i < 40 && !record; i++) {
      await delay(250);
      record = (await api("matches/history", { headers })).find((g) => g.id === id);
    }
    assert.equal(record?.modeId, modeId);
    if (solo) {
      assert.equal(record.soloWinner, user.id);
      assert.equal(record.team, "SOLO");
    } else assert.equal(record.red, 2);
    await guest.send("LOBBY_LEAVE");
    await host.send("LOBBY_LEAVE");
  }
  async function eliminate() {
    const { players, round } = host.state();
    const { marker } = players[1];
    const { damage, recoveryMs } = players[0];
    for (let remaining = 100; remaining > 0; remaining -= damage) {
      if (remaining < 100) await delay(recoveryMs + 80);
      const { snapshot } = await host.send("TAG_REQUEST", { marker, round });
      assert.equal(snapshot.players[1].health, Math.max(0, remaining - damage));
    }
    await guest.send("HEARTBEAT");
    assert.equal(guest.state().players[1].health, 0);
  }

  const ffa = await start({ mode: "FFA", limit: 1 });
  assert.equal(host.state().settings.respawnSeconds, 120);
  await host.send("TAG_REQUEST", { marker: host.state().players[1].marker });
  await until(guest, (s) => s.players[1].health === 75, "missing impact");
  await until(guest, (s) => s.players[1].health > 75, "no healing");
  assert(guest.state().players[1].health < 100);
  await until(host, (s) => s.players[1].health === 100, "not fully recovered");
  await eliminate();
  await finish(ffa, 5);
  console.log("PASS · solo targeting, gradual recovery, Free-for-All win and history");

  const snd = await start({ mode: "SND", limit: 2 });
  await guest.send("PLANT", { round: 1, site: "B" }, "cannot_plant");
  await eliminate();
  assert(host.state().intermission);
  assert.equal(guest.state().players[1].respawn, 0);
  await guest.send("RECHARGE", { round: 1 }, "inactive");
  await until(guest, (s) => s.round === 2, "no second round");
  assert.equal(guest.state().attackers, "BLUE");
  assert.equal(guest.state().players[1].health, 100);
  await guest.send("PLANT", { round: 1, site: "B" }, "wrong_round");
  await guest.send("PLANT", { round: 2, site: "B" });
  await until(host, (s) => s.plantedSite === "B", "site never armed");
  await host.send("DEFUSE", { round: 2, site: "B" });
  await finish(snd, 4);
  assert.equal(guest.state().roundReason, "Defused");
  console.log("PASS · Search and Destroy, elimination lockout, sides, plant, defuse and round wins");

  const gun = await start({ mode: "GUN", respawnSeconds: 10, protection: 1 });
  for (const name of ["Pulse", "Ripple", "Prism", "Nova", "Spark"]) {
    await until(host, (s) => s.players[1].state === "ACTIVE" && !s.players[1].shield,
      "Gun Game respawn failed", 15000);
    assert.equal(host.state().players[0].blaster, name);
    await eliminate();
  }
  await finish(gun, 6);
  assert.equal(host.state().players[0].eliminations, 5);
  console.log("PASS · five Gun Game stages, individual victory, history and health synchronization");
}
