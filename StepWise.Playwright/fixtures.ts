import { randomUUID } from "node:crypto"
import { test as base, type Page } from "@playwright/test"
import {
    StepWiseApi,
    type AuthenticatedSession,
    type PersonaName,
    type RunbookDto,
    type WorkspaceDto,
} from "./api"
import { LoginPage } from "./pages/LoginPage"
import { RunbooksPage } from "./pages/RunbooksPage"
import { uiOrigin } from "./settings"

export interface OwnedRunbook {
    session: AuthenticatedSession
    workspace: WorkspaceDto
    runbook: RunbookDto
}

interface StepWiseFixtures {
    persona: PersonaName
    api: StepWiseApi
    session: AuthenticatedSession
    authenticatedPage: Page
    ownedRunbook: OwnedRunbook
    loginPage: LoginPage
    runbooksPage: RunbooksPage
}

export const test = base.extend<StepWiseFixtures>({
    persona: ["Developer", { option: true }],

    api: async ({ context }, use) => {
        await use(new StepWiseApi(context.request, uiOrigin))
    },

    session: async ({ api, persona }, use) => {
        await use(await api.login(persona))
    },

    authenticatedPage: async ({ page, session }, use) => {
        void session
        await use(page)
    },

    ownedRunbook: async ({ api, session }, use, testInfo) => {
        const suffix = randomUUID()
        const workspace = await api.createWorkspace(session, `E2E workspace ${suffix}`)
        const runbook = await api.createRunbook(session, workspace.id, `E2E runbook ${suffix}`)

        testInfo.annotations.push({ type: "runbook", description: runbook.id })
        await use({ session, workspace, runbook })

        try {
            await api.deleteRunbook(session, runbook.id)
        } catch (error) {
            throw new Error(`Failed to clean up owned runbook ${runbook.id}.`, { cause: error })
        }
    },

    loginPage: async ({ page }, use) => {
        await use(new LoginPage(page))
    },

    runbooksPage: async ({ page }, use) => {
        await use(new RunbooksPage(page))
    },
})

export { expect } from "@playwright/test"
