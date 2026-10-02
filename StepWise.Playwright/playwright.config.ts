import { defineConfig, devices } from "@playwright/test"
import { ignoreHTTPSErrors, uiOrigin } from "./settings"

export default defineConfig({
    testDir: "./tests",
    fullyParallel: false,
    workers: 1,
    retries: 0,
    forbidOnly: Boolean(process.env.CI),
    timeout: 45_000,
    expect: {
        timeout: 10_000,
    },
    outputDir: "test-results",
    reporter: [
        ["list"],
        ["html", { open: "never", outputFolder: "playwright-report" }],
    ],
    use: {
        baseURL: uiOrigin,
        ignoreHTTPSErrors,
        trace: "retain-on-failure",
        screenshot: "only-on-failure",
    },
    projects: [
        {
            name: "chromium",
            use: { ...devices["Desktop Chrome"] },
        },
    ],
})
