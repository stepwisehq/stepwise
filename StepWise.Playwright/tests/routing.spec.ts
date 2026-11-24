import { expect, test } from "../fixtures"
import type { PageDto } from "../api"

test("signed-out deep link returns to its page with search and hash after login", async ({ page, context, ownedRunbook, loginPage, api }) => {
    const { session, workspace, runbook } = ownedRunbook
    const path = `/${session.orgId}/${workspace.id}/${runbook.id}?tab=123&tag=one&tag=two#step-2`
    await context.clearCookies()
    try {
        await page.goto(path)
        await expect(loginPage.heading).toBeVisible()
        expect(new URL(page.url()).searchParams.get("returnUrl")).toBe(path)
        await loginPage.signInAs("Developer")
        await expect(page).toHaveURL(path)
        await expect(page.getByRole("button", { name: "Account menu" })).toBeVisible()
    } finally {
        await api.login("Developer")
    }
})

test("browser back reloads the active page and forward returns to the workspace", async ({ page, ownedRunbook, knowledgePage }) => {
    const { session, workspace, runbook } = ownedRunbook
    const pagePath = `/${session.orgId}/${workspace.id}/${runbook.id}`
    const workspacePath = `/${session.orgId}/${workspace.id}`
    await knowledgePage.goto(ownedRunbook)
    await expect(knowledgePage.row(runbook.name)).toBeVisible()
    await page.getByRole("button", { name: "Knowledge", exact: true }).click()
    await expect(page).toHaveURL(workspacePath)
    const reloaded = page.waitForResponse(response => response.request().method() === "GET" && new URL(response.url()).pathname === `/api/v1/orgs/${session.orgId}/pages/${runbook.id}`)
    await page.goBack()
    await expect(page).toHaveURL(pagePath)
    expect((await reloaded).ok()).toBeTruthy()
    await page.goForward()
    await expect(page).toHaveURL(workspacePath)
})

test("creating a document from an open runbook keeps the new document active", async ({ page, ownedRunbook, knowledgePage, api }) => {
    const { session, workspace } = ownedRunbook
    await knowledgePage.goto(ownedRunbook)
    await expect(knowledgePage.row(ownedRunbook.runbook.name)).toBeVisible()
    const creation = page.waitForResponse(response => response.request().method() === "POST" && new URL(response.url()).pathname === `/api/v1/orgs/${session.orgId}/${workspace.id}/pages`)
    await page.getByRole("button", { name: "Create knowledge item" }).click()
    await page.getByRole("menuitem", { name: "New document", exact: true }).click()
    const response = await creation
    expect(response.status()).toBe(201)
    const document = await response.json() as PageDto
    try {
        await expect(page).toHaveURL(`/${session.orgId}/${workspace.id}/${document.id}`)
        await expect(page.locator(".ProseMirror")).toHaveAttribute("contenteditable", "true")
    } finally {
        await api.deletePage(session, document.id)
    }
})
