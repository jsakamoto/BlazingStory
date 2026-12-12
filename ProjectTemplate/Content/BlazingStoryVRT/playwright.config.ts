import { defineConfig } from "@playwright/test";
import { vrtConfig } from "./vrt.config.ts";

// Keep the deployment path when Playwright resolves story URLs.
const baseURL = new URL(vrtConfig.baseURL);
if (!baseURL.pathname.endsWith("/")) {
  baseURL.pathname += "/";
}

export default defineConfig({
  testDir: "./tests",
  //#if (SnapshotsStorage != "none")
  // Before every test run: download the baselines missing locally, then
  // regenerate tests/stories.json from the running app so the per-story test
  // registration always reflects the current story set. (Bare test listing /
  // Test Explorer discovery skips it and reads the existing file.)
  //#else
  // Before every test run: regenerate tests/stories.json from the running app
  // so the per-story test registration always reflects the current story set.
  // (Bare test listing / Test Explorer discovery skips it and reads the
  // existing file.)
  //#endif
  globalSetup: "./scripts/global-setup.ts",
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: 0,
  workers: 4,
  reporter: [["html", { open: "never" }]],
  use: {
    // In a container, scripts/host-relay.ts makes a localhost URL reach the host.
    baseURL: baseURL.href,
    ignoreHTTPSErrors: true,
    viewport: { width: 900, height: 600 },
  },
  expect: {
    toHaveScreenshot: {
      maxDiffPixelRatio: 0.001,
    },
  },
});
