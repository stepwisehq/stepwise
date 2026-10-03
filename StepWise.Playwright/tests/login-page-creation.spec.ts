import { randomUUID } from "node:crypto"
import type { AuthenticatedSession } from "../api"
import { expect, test } from "../fixtures"

for (const isRunbook of [false, true]) {
    const pageType = isRunbook ? "runbook" : "document"

    test(`Developer can sign in and create a ${pageType} through Knowledge navigation`, async ({ page, loginPage, knowledgePage, api }) => {
        const session = await test.step("sign in through the UI from a fresh browser context", async () => {
            await loginPage.goto()
            await expect(loginPage.heading).toBeVisible()

            const [response] = await Promise.all([
                page.waitForResponse(response =>
                    response.request().method() === "POST" && new URL(response.url()).pathname === "/api/v1/auth/dev-login"),
                loginPage.signInAs("Developer"),
            ])
            expect(response.ok()).toBeTruthy()
            await expect(page).not.toHaveURL(/\/auth\/login/)
            await expect(page.getByRole("button", { name: "Account menu" })).toBeVisible()
            return await response.json() as AuthenticatedSession
        })

        const workspaceId = await test.step("navigate to Knowledge using the application header", async () => {
            await page.getByRole("button", { name: "Knowledge", exact: true }).click()
            await expect(page).toHaveURL(new RegExp(`/${session.orgId}/\\d+$`))
            return Number(new URL(page.url()).pathname.split("/")[2])
        })

        const created = await test.step(`create a ${pageType} from the menu`, () =>
            knowledgePage.create(session.orgId, workspaceId, isRunbook))

        try {
            const editor = page.locator(".ProseMirror")
            const text = `Login journey ${pageType} ${randomUUID()}`

            await test.step("open the new page in an editable state and enter content", async () => {
                expect(created).toMatchObject({ orgId: session.orgId, workspaceId, isRunbook })
                expect(Boolean(created.workflowRef)).toBe(isRunbook)
                await expect(page).toHaveURL(`/${session.orgId}/${workspaceId}/${created.id}`)
                await expect(editor).toHaveAttribute("contenteditable", "true")
                await editor.fill(text)
                await expect(editor).toHaveText(text)
            })

            await test.step("publish and verify the page and content survive reload", async () => {
                const publication = await knowledgePage.publish(created)
                await expect(editor).toHaveAttribute("contenteditable", "false")
                await page.reload()
                await expect(page).toHaveURL(`/${session.orgId}/${workspaceId}/${created.id}`)
                await expect(editor).toHaveText(text)
                await expect(editor).toHaveAttribute("contenteditable", "false")
                const persisted = await api.getPage(session, created.id)
                expect(persisted).toMatchObject({
                    id: created.id,
                    orgId: session.orgId,
                    workspaceId,
                    isRunbook,
                    currentPublication: { id: publication.id },
                })
            })
        } finally {
            await api.deletePage(session, created.id)
        }
    })
}
