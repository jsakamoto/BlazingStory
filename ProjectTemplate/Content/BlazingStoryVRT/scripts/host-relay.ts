// In a container, "localhost" is the container itself, not the host where the app
// under test runs. This relay forwards the app's localhost port to the host, so the
// browser still opens "localhost", the only plain-HTTP origin it treats as secure
// (a Blazor WebAssembly app does not start on an insecure origin).
import { existsSync } from "node:fs";
import { createConnection, createServer, type Server } from "node:net";

export async function startHostRelay(baseURL: string): Promise<Server | undefined> {
  const url = new URL(baseURL);
  const inContainer = existsSync("/.dockerenv") || existsSync("/run/.containerenv");
  if (!inContainer || url.hostname !== "localhost") return undefined;
  if (process.env.VRT_SKIP_HOST_RELAY === "1") {
    console.log("[vrt-relay] VRT_SKIP_HOST_RELAY=1, skipping the relay to the host");
    return undefined;
  }

  const port = Number(url.port || (url.protocol === "https:" ? 443 : 80));
  const server = createServer((client) => {
    const upstream = createConnection({ host: "host.docker.internal", port });
    client.pipe(upstream).pipe(client);
    client.on("error", () => upstream.destroy());
    upstream.on("error", () => client.destroy());
  });
  // Never keep the test runner alive just for the relay.
  server.unref();

  try {
    await new Promise<void>((resolve, reject) => {
      server.once("error", reject);
      // All interfaces, so the port collides with an app on either 127.0.0.1 or ::1.
      server.listen(port, resolve);
    });
  } catch (error) {
    if ((error as NodeJS.ErrnoException).code !== "EADDRINUSE") throw error;
    console.log(`[vrt-relay] Port ${port} is already in use in this container, so the app there is tested`);
    return undefined;
  }
  console.log(`[vrt-relay] Relaying localhost:${port} to host.docker.internal:${port}`);
  return server;
}
