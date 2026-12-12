// Playwright globalSetup, run before every test run (but not for bare test
// listing / Test Explorer discovery).
//#if (SnapshotsStorage != "none")
//
//   1. Download the baselines missing locally (current platform only, never
//      deletes or overwrites). It runs every time instead of only when the
//      folder is empty, because a partially populated folder would slip
//      through such a check and Playwright would then silently create a fresh
//      local baseline for any story whose team baseline was never downloaded.
//      Skip with VRT_SKIP_CLOUD=1 (e.g. for offline work).
//   2. In a container, start the relay to the host (host-relay.ts).
//   3. Regenerate tests/stories.json from the running app (gen-stories.ts).
//#else
// In a container, it starts the relay to the host (host-relay.ts). Then it
// regenerates tests/stories.json from the running app (gen-stories.ts).
//#endif

import type { FullConfig } from "@playwright/test";
import generateStoryIndex from "./gen-stories.ts";
import { startHostRelay } from "./host-relay.ts";
//#if (SnapshotsStorage != "none")
import { pullMissingBaselines } from "./snapshot-sync.ts";
import { storageAdapter } from "./snapshot-storage.ts";
//#endif

export default async function globalSetup(config: FullConfig): Promise<() => Promise<void>> {
//#if (SnapshotsStorage != "none")
  if (process.env.VRT_SKIP_CLOUD === "1") {
    console.log("[vrt-cloud] VRT_SKIP_CLOUD=1, skipping baseline download");
  } else {
    try {
      await pullMissingBaselines(storageAdapter);
    } catch (error) {
      const message = error instanceof Error ? error.message : String(error);
      throw new Error(
        `Downloading VRT baselines from ${storageAdapter.remoteLabel} failed: ${message}\n` +
        `${storageAdapter.errorHint(error)}\n` +
        "(Set VRT_SKIP_CLOUD=1 to run tests without the cloud sync.)",
      );
    }
  }
//#endif
  const relay = await startHostRelay(config.projects[0].use.baseURL!);
  await generateStoryIndex(config);
  // Playwright runs the returned function as the global teardown.
  return async () => {
    relay?.close();
  };
}
