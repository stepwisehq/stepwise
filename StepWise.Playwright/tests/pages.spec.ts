import { expect, test } from "../fixtures"
import { organizationHeaders, type PageDto } from "../api"

for (const isRunbook of [false, true]) {
    const pageType = isRunbook ? "runbook" : "document"

    test(`${pageType} page can be created, edited and published without workflow steps`, async ({ api, ownedWorkspace, page, knowledgePage }) => {
        test.fixme(!isRunbook, "SignalR Init can overwrite typed document content; awaiting the editor initialization follow-up.")
        await knowledgePage.gotoWorkspace(ownedWorkspace)
        const created = await knowledgePage.create(ownedWorkspace, isRunbook)

        try {
            expect(created.isRunbook).toBe(isRunbook)
            expect(Boolean(created.workflowRef)).toBe(isRunbook)
            await expect(page).toHaveURL(new RegExp(`/${created.orgId}/${created.workspaceId}/${created.id}$`))
            const editor = page.locator(".ProseMirror")
            await expect(editor).toHaveAttribute("contenteditable", "true")

            const emptyPublication = await test.step("publish the empty page", async () => {
                const publication = await knowledgePage.publish(created)
                expect(publication.doc.id).toBe(created.docId)
                expect(Boolean(publication.workflowRef)).toBe(isRunbook)
                await expect(editor).toHaveAttribute("contenteditable", "false")
                await knowledgePage.reload()
                await expect(editor).toHaveText("")
                expect((await api.getPage(ownedWorkspace.session, created.id)).currentPublication?.id).toBe(publication.id)
                return publication
            })

            const text = `Published ${pageType} content ${crypto.randomUUID()}`

            await test.step("edit and publish prose without creating steps", async () => {
                await page.getByRole("button", { name: "Edit", exact: true }).click()
                await expect(editor).toHaveAttribute("contenteditable", "true")
                await editor.fill(text)
                const publication = await knowledgePage.publish(created)
                expect(publication.id).not.toBe(emptyPublication.id)
                expect(publication.doc.version).toBeGreaterThan(emptyPublication.doc.version)
                expect(Boolean(publication.workflowRef)).toBe(isRunbook)
                await expect(editor).toHaveAttribute("contenteditable", "false")
                await expect(editor).toContainText(text)

                await knowledgePage.reload()
                await expect(editor).toContainText(text)
                await expect(editor).toHaveAttribute("contenteditable", "false")
                const persisted = await api.getPage(ownedWorkspace.session, created.id)
                expect(persisted.currentPublication).toMatchObject({ id: publication.id, doc: publication.doc })
                expect(persisted.currentPublication?.workflowRef).toEqual(publication.workflowRef)
                expect(Boolean(persisted.workflowRef)).toBe(isRunbook)
            })

            if (isRunbook) {
                await expect(page.getByRole("button", { name: "Run", exact: true })).toBeDisabled()
                const execute = await page.request.post(`/api/v1/orgs/${created.orgId}/pages/${created.id}/execute`, {
                    headers: organizationHeaders(created.orgId),
                })
                expect(execute.status()).toBe(400)
                expect(await execute.text()).toContain("without steps")
            } else {
                await expect(page.getByRole("tab", { name: "Workflow", exact: true })).toHaveCount(0)
                await expect(page.getByRole("button", { name: "Run", exact: true })).toHaveCount(0)
            }
        } finally {
            await api.deletePage(ownedWorkspace.session, created.id)
        }
    })
}

test("runbook created from the org landing page goes to the default workspace", async ({ api, session, authenticatedPage: page }) => {
    await page.goto("/")
    const response = page.waitForResponse(candidate =>
        candidate.request().method() === "POST" && /^\/api\/v1\/orgs\/\d+\/\d+\/pages$/.test(new URL(candidate.url()).pathname))
    await page.getByRole("button", { name: "Create knowledge item" }).click()
    await page.getByRole("menuitem", { name: "New runbook", exact: true }).click()
    const created = await response
    expect(created.status()).toBe(201)
    const runbook = await created.json() as PageDto

    try {
        const defaultWorkspace = (await api.listWorkspaces(session)).find(workspace => workspace.isDefault)
        expect(runbook.workspaceId).toBe(defaultWorkspace?.id)
        await expect(page).toHaveURL(new RegExp(`/${runbook.orgId}/${runbook.workspaceId}/${runbook.id}$`))
    } finally {
        await api.deletePage(session, runbook.id)
    }
})

test("runbook rename persists through reload and the API",async ({ api, ownedRunbook, knowledgePage }) => {
    const renamed = `Renamed ${crypto.randomUUID()}`

    await test.step("rename the owned runbook through the UI", async () => {
        await knowledgePage.goto(ownedRunbook)
        await expect(knowledgePage.row(ownedRunbook.runbook.name)).toBeVisible()

        const response = await knowledgePage.rename(ownedRunbook, renamed)
        expect(response.ok()).toBeTruthy()
    })

    await test.step("reload and verify both the UI and API persisted the name", async () => {
        await knowledgePage.reload()
        await expect(knowledgePage.row(renamed)).toBeVisible()

        const persisted = await api.getPage(ownedRunbook.session, ownedRunbook.runbook.id)
        expect(persisted.name).toBe(renamed)
    })
})

test("document and runbook publishing keep capabilities and execution revisions separate", async ({ api, ownedRunbook, page, knowledgePage }) => {
    const documentText = `Knowledge browser acceptance document ${crypto.randomUUID()}`
    const createPath = `/api/v1/orgs/${ownedRunbook.session.orgId}/${ownedRunbook.workspace.id}/pages`

    await knowledgePage.goto(ownedRunbook)
    await expect(knowledgePage.row(ownedRunbook.runbook.name)).toBeVisible()

    const document = await knowledgePage.create(ownedRunbook, false)
    const documentId = document.id

    await expect(page.getByRole("button", { name: "Create Step" })).toHaveCount(0)
    await expect(page.getByRole("tab", { name: "Workflow" })).toHaveCount(0)
    await expect(page.getByRole("button", { name: "Run" })).toHaveCount(0)

    const editor = page.locator(".ProseMirror")
    await expect(editor).toHaveAttribute("contenteditable", "true")
    await editor.fill(documentText)
    await knowledgePage.publish(document)
    await expect(editor).toContainText(documentText)

    await page.getByRole("button", { name: "Search pages" }).click()
    await page.getByPlaceholder("Search by title and content").fill(documentText)
    const documentResult = page.getByRole("option").filter({ hasText: documentText })
    await expect(documentResult).toContainText("Document")
    await documentResult.click()

    const documentRow = page.locator('[role="row"][aria-selected="true"]')
    await expect(documentRow).toContainText("Untitled Document")
    await documentRow.hover()
    await documentRow.getByRole("button", { name: "Page actions for Untitled Document" }).click()
    const createChildRunbook = page.waitForResponse(response =>
        response.request().method() === "POST" && new URL(response.url()).pathname === createPath)
    await page.getByRole("menuitem", { name: "New child runbook" }).click()
    const childRunbookResponse = await createChildRunbook
    expect(childRunbookResponse.ok()).toBeTruthy()
    expect(childRunbookResponse.request().postDataJSON()).toMatchObject({ parentId: documentId, isRunbook: true })
    const childRunbookId = ((await childRunbookResponse.json()) as { id: string }).id
    await expect(page.getByRole("button", { name: "Create Step from selection" })).toBeVisible()
    await page.getByRole("button", { name: "Exit" }).click()

    await knowledgePage.row(ownedRunbook.runbook.name).click()
    await page.getByRole("button", { name: "Edit" }).click()
    await expect(editor).toHaveAttribute("contenteditable", "true")
    await editor.fill("Runbook browser acceptance step")
    await editor.press("Control+a")
    await page.getByRole("button", { name: "Create Step from selection" }).click()

    await knowledgePage.publish(ownedRunbook.runbook)
    await expect(page.getByRole("tab", { name: "Workflow" })).toBeVisible()

    const executeRunbook = page.waitForResponse(response =>
        response.request().method() === "POST" && new URL(response.url()).pathname.endsWith(`/pages/${ownedRunbook.runbook.id}/execute`))
    await page.getByRole("button", { name: "Run", exact: true }).click()
    const executionResponse = await executeRunbook
    expect(executionResponse.ok()).toBeTruthy()
    const executionId = ((await executionResponse.json()) as { id: string }).id
    await expect(page).toHaveURL(new RegExp(`/runbook-execution/${executionId}$`))
    await page.reload()
    await expect(page).toHaveURL(new RegExp(`/${ownedRunbook.workspace.id}/runbook-execution/${executionId}$`))
    await expect(editor).toContainText("Runbook browser acceptance step")

    await page.getByRole("button", { name: "Exit Execution" }).click()
    await page.getByRole("button", { name: "Edit" }).click()
    await expect(editor).toHaveAttribute("contenteditable", "true")
    await editor.click()
    await editor.press("End")
    await editor.press("Enter")
    await editor.type("Draft change after execution")
    await expect(editor).toContainText("Draft change after execution")
    await knowledgePage.publish(ownedRunbook.runbook)

    await page.getByRole("tab", { name: /Activity/ }).click()
    await page.getByText(`#${executionId.substring(0, 6)}`, { exact: true }).click()
    await expect(page).toHaveURL(new RegExp(`/runbook-execution/${executionId}$`))
    await expect(editor).toContainText("Runbook browser acceptance step")
    await expect(editor).not.toContainText("Draft change after execution")

    await api.deletePage(ownedRunbook.session, childRunbookId)
    await api.deletePage(ownedRunbook.session, documentId)
})
