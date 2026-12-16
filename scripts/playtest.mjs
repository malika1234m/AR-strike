// Development only. A narrow proxy keeps browsers on a single origin.
import http from "node:http";
import { readFileSync } from "node:fs";
const html = readFileSync(
  new URL("../tests/end-to-end/playtest.html", import.meta.url),
  "utf8",
);
const port = Number(process.env.EDGE_PORT || 8088);
const server = http.createServer(async (req, res) => {
  res.setHeader("Cache-Control", "no-store");
  res.setHeader("X-Content-Type-Options", "nosniff");
  if (req.url === "/" && req.method === "GET") {
    res.setHeader("Content-Type", "text/html; charset=utf-8");
    return res.end(html);
  }
  if (req.url === "/api/v1/auth/guest" && req.method === "POST") {
    try {
      const result = await fetch("http://127.0.0.1:" + port + req.url, {
        method: "POST",
      });
      res.writeHead(result.status, { "Content-Type": "application/json" });
      return res.end(await result.text());
    } catch {
      res.writeHead(503);
      return res.end();
    }
  }
  res.writeHead(404);
  res.end();
});
server.on("upgrade", (req, client, head) => {
  if (
    req.url !== "/ws/v1" ||
    req.headers.upgrade?.toLowerCase() !== "websocket"
  )
    return client.destroy();
  const headers = {
    upgrade: "websocket",
    connection: "Upgrade",
    "sec-websocket-version": "13",
    "sec-websocket-key": req.headers["sec-websocket-key"],
  };
  const upstream = http.request({
    hostname: "127.0.0.1",
    port,
    path: "/ws/v1",
    headers,
  });
  upstream.on("upgrade", (reply, socket, rest) => {
    client.write(
      "HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " +
        reply.headers["sec-websocket-accept"] +
        "\r\n\r\n",
    );
    if (rest.length) client.write(rest);
    if (head.length) socket.write(head);
    socket.on("error", () => client.destroy());
    client.on("close", () => socket.destroy());
    socket.on("close", () => client.destroy());
    socket.pipe(client).pipe(socket);
  });
  client.on("error", () => upstream.destroy());
  upstream.on("error", () => client.destroy());
  upstream.on("response", () => client.destroy());
  upstream.end();
});
server.listen(3000, "127.0.0.1");
