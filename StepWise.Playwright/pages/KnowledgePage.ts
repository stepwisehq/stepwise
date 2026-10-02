import type { Locator, Page, Response } from "@playwright/test"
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

    async create(workspace: OwnedWorkspace, isRunbook: boolean): Promise<PageDto> {
        const path = `/api/v1/orgs/${workspace.session.orgId}/${workspace.workspace.id}/pages`
        const response = this.page.waitForResponse(candidate =>
            candidate.request().method() === "POST" && new URL(candidate.url()).pathname === path)
        await this.page.getByRole("button", { name: "Create knowledge item" }).click()
        await this.page.getByRole("menuitem", { name: isRunbook ? "New runbook" : "New document", exact: true }).click()
        const created = await response
        if (created.status() !== 201) throw new Error(`Page creation failed: ${created.status()} ${(await created.text()).split("\n")[0]}`)
        return await created.json() as PageDto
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
