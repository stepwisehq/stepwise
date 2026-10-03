import { defineConfig, devices } from "@playwright/test"

export default defineConfig({
    testDir: "./schema-form-tests",
    workers: 1,
    retries: 0,
    forbidOnly: Boolean(process.env.CI),
    timeout: 30_000,
    use: { ...devices["Desktop Chrome"], baseURL: process.env.STEPWISE_STORYBOOK_ORIGIN ?? "http://localhost:6016" },
})
