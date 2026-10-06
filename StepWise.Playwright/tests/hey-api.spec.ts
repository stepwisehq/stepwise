import { expect, test } from "../fixtures"

interface BrowserChecks {
    inspectClient(this: void, input: { orgId: number, runbook: { id: string, docId: string, workflowRef?: { id: string, revision: number } } }): Promise<{
        ambient: string | null, routeOrg: number, opaqueEqual: boolean, executionDate: boolean,
        uploads: { bytes: number[], mediaType: string | null, length: string | null, name?: string | null, size: number, status: number, requestLength: string | null, date: boolean | null, url: string }[],
        progress: number[], cancellation: string, inFlightCancellation: string, expectedName: string,
    }>
    prepareSessionCheck(this: void): boolean
    inspectExpiredSession(this: void, orgId: number): Promise<{ events: string[], requests: string[], user: unknown, rejected: number }>
}

// These checks import the application client into Chromium so cookies, XHR and Date objects run in the browser.
test("Hey API preserves ambient headers, opaque documents, Dates and all four raw uploads in Chromium", async ({ page, ownedRunbook }) => {
    await page.goto("/")
    await expect(page.getByRole("button", { name: "Account menu" })).toBeVisible()
    const evidence = await page.evaluate(async input => {
        const modulePath = "/src/client/StepWiseClient.browser.ts"
        const { inspectClient } = await import(modulePath) as BrowserChecks
        return inspectClient(input)
    }, { orgId: ownedRunbook.session.orgId, runbook: ownedRunbook.runbook })
    expect(evidence.ambient).toBe(String(ownedRunbook.session.orgId + 1000))
    expect(evidence.routeOrg).toBe(ownedRunbook.session.orgId)
    expect(evidence.opaqueEqual).toBe(true)
    expect(evidence.executionDate).toBe(true)
    expect(evidence.uploads).toHaveLength(4)
    for (const upload of evidence.uploads) {
        expect(upload.bytes).toEqual([0, 1, 2, 127, 128, 255])
        expect(upload).toMatchObject({ mediaType: "application/octet-stream", length: "6", size: 6, requestLength: null })
        expect(upload.name?.endsWith(evidence.expectedName)).toBe(true)
        expect(upload.status).toBeLessThan(300)
        expect(upload.url).toMatch(/^\/f\/\d+\//)
    }
    expect(evidence.uploads.slice(2).map(upload => upload.date)).toEqual([true, true])
    expect(evidence.progress.filter(bytes => bytes === 6)).toHaveLength(4)
    expect(evidence.cancellation).toBe("AbortError")
    expect(evidence.inFlightCancellation).toBe("AbortError")
})

test("expired browser cookies clear AuthStore once with no recursive logout request", async ({ page, context, session }) => {
    await page.goto("/")
    await expect(page.getByRole("button", { name: "Account menu" })).toBeVisible()
    const hasUser = await page.evaluate(async () => {
        const modulePath = "/src/client/StepWiseClient.browser.ts"
        const { prepareSessionCheck } = await import(modulePath) as BrowserChecks
        return prepareSessionCheck()
    })
    expect(hasUser).toBe(true)
    await context.clearCookies()
    const evidence = await page.evaluate(async orgId => {
        const modulePath = "/src/client/StepWiseClient.browser.ts"
        const { inspectExpiredSession } = await import(modulePath) as BrowserChecks
        return inspectExpiredSession(orgId)
    }, session.orgId)
    expect(evidence).toMatchObject({ user: null, rejected: 2, events: [new URL(page.url()).pathname] })
    expect(evidence.requests).toEqual([`/api/v1/orgs/${session.orgId}`, `/api/v1/orgs/${session.orgId}`])
})

test("published runbook content reloads and executes with Date timestamps in the application", async ({ page, ownedRunbook, knowledgePage }) => {
    const initialDocument = page.waitForEvent("websocket", { predicate: socket => socket.url().includes("/hub/doc") }).then(socket => socket.waitForEvent("framereceived", {
        predicate: frame => frame.payload.toString().includes('"baseDoc"'),
    }))
    await knowledgePage.goto(ownedRunbook)
    await initialDocument
    await knowledgePage.edit(ownedRunbook.runbook)
    const editor = page.locator(".ProseMirror")
    const content = "Preserved ordinary date text 2026-10-05T12:34:56Z"
    await editor.fill(content)
    await editor.press("Control+a")
    await page.getByRole("button", { name: "Create Step from selection" }).click()
    await knowledgePage.publish(ownedRunbook.runbook)
    await page.reload()
    await expect(editor).toContainText(content)
    await expect(page.getByRole("button", { name: "Run", exact: true })).toBeEnabled()
    await page.getByRole("button", { name: "Run", exact: true }).click()
    await expect(page).toHaveURL(/\/runbook-execution\//)
    await page.reload()
    await expect(editor).toContainText(content)
    await expect(page.getByRole("button", { name: "Exit Execution" })).toBeVisible()
})

test("editor paste uses the generated document upload and persists the image through publication", async ({ page, ownedWorkspace, knowledgePage, api }) => {
    await knowledgePage.gotoWorkspace(ownedWorkspace)
    const created = await knowledgePage.create(ownedWorkspace.session.orgId, ownedWorkspace.workspace.id, false)
    const encoded = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a5xkAAAAASUVORK5CYII="
    const uploaded = page.waitForResponse(response => response.request().method() === "POST" && new URL(response.url()).pathname.endsWith(`/docs/${created.docId}/attachments`))
    try {
        await page.locator(".ProseMirror").evaluate((editor, base64) => {
            const bytes = Uint8Array.from(atob(base64), character => character.charCodeAt(0))
            const clipboard = new DataTransfer()
            clipboard.items.add(new File([bytes], "paste.png", { type: "image/png" }))
            editor.dispatchEvent(new ClipboardEvent("paste", { clipboardData: clipboard, bubbles: true, cancelable: true }))
        }, encoded)
        const response = await uploaded
        expect(response.ok()).toBe(true)
        const headers = await response.request().allHeaders()
        expect(headers["content-type"]).toBe("image/png")
        expect(headers["x-sw-filename"]).toMatch(/-paste\.png$/)
        expect(headers["content-length"]).toBe(String(Buffer.from(encoded, "base64").length))
        const image = page.locator(".ProseMirror img").first()
        await expect(image).toBeVisible()
        await expect(image).toHaveAttribute("src", /\/f\/\d+\//)
        const source = await image.getAttribute("src")
        expect(source).not.toBeNull()
        const downloaded = await page.request.get(source!)
        expect(downloaded.ok()).toBe(true)
        expect(await downloaded.body()).toEqual(Buffer.from(encoded, "base64"))
        await knowledgePage.publish(created)
        await page.reload()
        await expect(image).toBeVisible()
        await expect(image).toHaveAttribute("src", /\/f\/\d+\//)
    } finally {
        await api.deletePage(ownedWorkspace.session, created.id)
    }
})
