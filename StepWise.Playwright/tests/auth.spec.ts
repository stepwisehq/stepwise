import type { AuthenticatedSession } from "../api"
import { organizationHeaders } from "../api"
import { expect, test } from "../fixtures"

test("Developer can sign in visibly and the session survives reload", async ({ page, loginPage }) => {
    await test.step("sign in through the development login UI", async () => {
        await loginPage.goto()
        await expect(loginPage.heading).toBeVisible()
        await expect(loginPage.persona("Developer")).toBeVisible()

        const loginResponse = page.waitForResponse(response =>
            response.request().method() === "POST" && new URL(response.url()).pathname === "/api/v1/auth/dev-login")
        await loginPage.signInAs("Developer")

        const response = await loginResponse
        expect(response.ok()).toBeTruthy()
        const session = await response.json() as AuthenticatedSession
        await expect(page.getByRole("button", { name: "Account menu" })).toBeVisible()

        await page.reload()
        await expect(page.getByRole("button", { name: "Account menu" })).toBeVisible()

        const protectedResponse = await page.request.get(`/api/v1/orgs/${session.orgId}`, {
            headers: organizationHeaders(session.orgId),
        })
        expect(protectedResponse.status()).toBe(200)
    })
})

test("authenticated user can log out visibly", async ({ authenticatedPage: page, session }) => {
    await test.step("open the application and log out from the account menu", async () => {
        await page.goto("/")
        await page.getByRole("button", { name: "Account menu" }).click()

        const logoutResponse = page.waitForResponse(response =>
            response.request().method() === "POST" && new URL(response.url()).pathname === "/api/v1/auth/logout")
        await page.getByRole("menuitem", { name: "Logout" }).click()
        expect((await logoutResponse).ok()).toBeTruthy()

        await expect(page).toHaveURL(/\/auth\/login/)
        await expect(page.getByRole("heading", { name: "Login" })).toBeVisible()
    })

    await test.step("the same browser context can no longer use a protected endpoint", async () => {
        const response = await page.request.get(`/api/v1/orgs/${session.orgId}`, {
            headers: organizationHeaders(session.orgId),
        })
        expect(response.status()).toBe(401)
    })
})

test("registration surfaces server validation errors", async ({ page }) => {
    await page.goto("/auth/register")
    await page.getByRole("textbox", { name: "Email", exact: true }).fill("invalid-email")
    await page.getByLabel("Password", { exact: true }).fill("short")
    const response = page.waitForResponse(value => new URL(value.url()).pathname === "/api/v1/auth/registration" && value.request().method() === "POST")
    await page.getByRole("button", { name: "Register", exact: true }).click()
    const result = await response
    expect(result.ok()).toBeFalsy()
    const error = await result.json() as {message: string}
    await expect(page.locator(".sw-schemaform")).toContainText(error.message)
})
