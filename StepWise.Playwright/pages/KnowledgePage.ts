import type { Locator, Page, Response, WebSocket } from "@playwright/test"
import type { OwnedRunbook, OwnedWorkspace } from "../fixtures"
import type { PageDto, PagePublicationDto } from "../api"

export class KnowledgePage {
    constructor(private readonly page: Page) {}

    row(name: string): Locator {
        return this.page.getByRole("row").filter({ hasText: name })
    }

    async goto(runbook: OwnedRunbook): Promise<void> {
        await this.page.goto(`/${runbook.session.orgId}/${runbook.workspace.id}/${runbook.runbook.id}`)
    }

    async gotoWorkspace(workspace: OwnedWorkspace): Promise<void> {
        await this.page.goto(`/${workspace.session.orgId}/${workspace.workspace.id}`)
    }

    async create(orgId: number, workspaceId: number, isRunbook: boolean): Promise<PageDto> {
        const path = `/api/v1/orgs/${orgId}/${workspaceId}/pages`
        const createdResponse = this.page.waitForResponse(candidate =>
            candidate.request().method() === "POST" && new URL(candidate.url()).pathname === path)
        const createdPage = createdResponse.then(async response => {
            if (response.status() !== 201) throw new Error(`Page creation failed: ${response.status()} ${(await response.text()).split("\n")[0]}`)
            return await response.json() as PageDto
        })
        const initialized = this.waitForDocumentInitialization(createdPage.then(page => page.docId))
        await this.page.getByRole("button", { name: "Create knowledge item" }).click()
        await this.page.getByRole("menuitem", { name: isRunbook ? "New runbook" : "New document", exact: true }).click()
        const dto = await createdPage
        await initialized
        return dto
    }

    async edit(page: PageDto): Promise<void> {
        const initialized = this.waitForDocumentInitialization(page.docId)
        await this.page.getByRole("button", { name: "Edit", exact: true }).click()
        await initialized
    }

    private waitForDocumentInitialization(docId: string | Promise<string>): Promise<void> {
        const expectedDocument = Promise.resolve(docId)
        return new Promise(resolve => {
            // Match the document because an older editor may still be connecting after navigation.
            const listen = (socket: WebSocket) => {
                if (!socket.url().includes("/hub/doc")) return
                socket.on("framereceived", frame => {
                    if (!frame.payload.toString().includes('"baseDoc"')) return
                    void expectedDocument.then(id => {
                        if (new URL(socket.url()).searchParams.get("docId") !== id) return
                        this.page.off("websocket", listen)
                        resolve()
                    })
                })
            }
            this.page.on("websocket", listen)
        })
    }

    async publish(page: PageDto): Promise<PagePublicationDto> {
        const path = `/api/v1/orgs/${page.orgId}/pages/${page.id}/publish`
        const response = this.page.waitForResponse(candidate =>
            candidate.request().method() === "POST" && new URL(candidate.url()).pathname === path)
        await this.page.getByRole("button", { name: "Publish", exact: true }).click()
        const published = await response
        if (published.status() !== 200) throw new Error(`Page publication failed: ${published.status()} ${(await published.text()).split("\n")[0]}`)
        return await published.json() as PagePublicationDto
    }

    async reload(): Promise<void> {
        await this.page.reload()
    }

    async rename(runbook: OwnedRunbook, newName: string): Promise<Response> {
        const row = this.row(runbook.runbook.name)
        await row.hover()
        await row.getByRole("button", { name: `Page actions for ${runbook.runbook.name}` }).click()
        await this.page.getByRole("menuitem", { name: "Rename" }).click()

        const dialog = this.page.getByRole("dialog", { name: "Rename" })
        await dialog.getByRole("textbox", { name: "Name" }).fill(newName)

        const path = `/api/v1/orgs/${runbook.session.orgId}/pages/${runbook.runbook.id}`
        const response = this.page.waitForResponse(candidate =>
            candidate.request().method() === "PUT" && new URL(candidate.url()).pathname === path)
        await dialog.getByRole("button", { name: "Save" }).click()
        return await response
    }
}
