import type { Locator, Page, Response } from "@playwright/test"
import type { OwnedRunbook } from "../fixtures"

export class RunbooksPage {
    constructor(private readonly page: Page) {}

    row(name: string): Locator {
        return this.page.getByRole("row").filter({ hasText: name })
    }

    async goto(runbook: OwnedRunbook): Promise<void> {
        await this.page.goto(`/${runbook.session.orgId}/${runbook.workspace.id}/${runbook.runbook.id}`)
    }

    async reload(): Promise<void> {
        await this.page.reload()
    }

    async rename(runbook: OwnedRunbook, newName: string): Promise<Response> {
        const row = this.row(runbook.runbook.name)
        await row.hover()
        await row.getByRole("button", { name: `Runbook actions for ${runbook.runbook.name}` }).click()
        await this.page.getByRole("menuitem", { name: "Rename" }).click()

        const dialog = this.page.getByRole("dialog", { name: "Rename" })
        await dialog.getByRole("textbox", { name: "Name" }).fill(newName)

        const path = `/api/v1/orgs/${runbook.session.orgId}/runbooks/${runbook.runbook.id}`
        const response = this.page.waitForResponse(candidate =>
            candidate.request().method() === "PUT" && new URL(candidate.url()).pathname === path)
        await dialog.getByRole("button", { name: "Save" }).click()
        return await response
    }
}
