import http from "k6/http";
import ws from "k6/ws";
import { check, sleep } from "k6";
import { Trend, Rate } from "k6/metrics";

const base = __ENV.API || "http://127.0.0.1:8088";
const socket = __ENV.SOCKET || base.replace(/^http/, "ws") + "/ws/v1";
const latency = new Trend("room_roundtrip", true);
const restored = new Rate("reconnected");
const clients = Number(__ENV.CLIENTS || 50);
export const options = {
  scenarios: {
    rooms: {
      executor: "per-vu-iterations",
      vus: clients,
      iterations: 1,
      maxDuration: "90s",
    },
  },
  thresholds: { checks: ["rate>0.99"], reconnected: ["rate>0.99"] },
};
export default function () {
  sleep((__VU % 50) / 20);
  const auth = http.post(base + "/api/v1/auth/guest");
  if (!check(auth, { "guest session": (r) => r.status === 200 })) {
    restored.add(false);
    return;
  }
  const token = auth.json("accessToken");
  let code = "",
    success = false;
  for (let run = 0; run < 2; run++) {
    const response = ws.connect(socket, {}, (s) => {
      let seq = 0,
        start = 0,
        seen = false;
      function send(type, fields = {}) {
        s.send(
          JSON.stringify({
            type,
            seq: ++seq,
            eventId: __VU + "-" + run + "-" + seq,
            version: 1,
            ...fields,
          }),
        );
      }
      s.on("open", () => send("AUTHENTICATE", { token }));
      s.on("message", (body) => {
        const event = JSON.parse(body);
        if (event.error) {
          s.close();
          return;
        }
        if (event.type === "AUTHENTICATE") {
          start = Date.now();
          if (run === 0) send("LOBBY_CREATE");
          else send("RECONNECT", { code });
        }
        if (event.snapshot && !seen) {
          seen = true;
          latency.add(Date.now() - start);
          if (run === 0) code = event.snapshot.code;
          else success = code === event.snapshot.code;
          s.setTimeout(() => s.close(), 3000);
        }
      });
      s.setTimeout(() => s.close(), 20000);
    });
    check(response, { "socket upgraded": (r) => r && r.status === 101 });
    if (!code) break;
    sleep(0.5);
  }
  restored.add(success);
  http.del(base + "/api/v1/players/me", null, {
    headers: { Authorization: "Bearer " + token },
  });
}
