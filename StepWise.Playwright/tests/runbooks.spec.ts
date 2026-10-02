import { expect, test } from "../fixtures"

test("runbook rename persists through reload and the API", async ({ api, ownedRunbook, runbooksPage }) => {
    const renamed = `Renamed ${crypto.randomUUID()}`

    await test.step("rename the owned runbook through the UI", async () => {
        await runbooksPage.goto(ownedRunbook)
        await expect(runbooksPage.row(ownedRunbook.runbook.name)).toBeVisible()

        const response = await runbooksPage.rename(ownedRunbook, renamed)
        expect(response.ok()).toBeTruthy()
    })

    await test.step("reload and verify both the UI and API persisted the name", async () => {
        await runbooksPage.reload()
        await expect(runbooksPage.row(renamed)).toBeVisible()

        const persisted = await api.getRunbook(ownedRunbook.session, ownedRunbook.runbook.id)
        expect(persisted.name).toBe(renamed)
    })
})
