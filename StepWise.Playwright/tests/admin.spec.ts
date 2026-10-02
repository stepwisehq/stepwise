import { expect, test } from "../fixtures"

test.describe("Administrator", () => {
    test.use({ persona: "Administrator" })

    test("can use the interactive users page", async ({ authenticatedPage: page }) => {
        const response = await page.goto("/admin/users")
        expect(response?.status()).toBe(200)

        await expect(page.getByRole("heading", { name: "Users" })).toBeVisible()
        const developer = page.getByRole("cell", { name: "developer@stepwise.test" })
        await expect(developer).toBeVisible()

        const search = page.getByPlaceholder("Search")
        await expect(async () => {
            await search.clear()
            await search.fill("admin@stepwise.test")
            await search.press("Tab")
            await expect(developer).toBeHidden({ timeout: 750 })
        }).toPass({ timeout: 10_000 })

        await expect(page.getByRole("cell", { name: "admin@stepwise.test" })).toBeVisible()
    })
})

test("Developer is denied the administration users page", async ({ authenticatedPage: page }) => {
    const response = await page.goto("/admin/users")

    expect(response?.status()).toBe(403)
    await expect(page.getByRole("heading", { name: "Users" })).toHaveCount(0)
})
