import { randomUUID } from "node:crypto"
import { test as base, type Page } from "@playwright/test"
import {
    StepWiseApi,
    type AuthenticatedSession,
    type PersonaName,
    type PageDto,
    type WorkspaceDto,
} from "./api"
import { LoginPage } from "./pages/LoginPage"
import { KnowledgePage } from "./pages/KnowledgePage"
import { uiOrigin } from "./settings"

export interface OwnedWorkspace {
    session: AuthenticatedSession
    workspace: WorkspaceDto
}

export interface OwnedRunbook extends OwnedWorkspace {
    runbook: PageDto
}

interface StepWiseFixtures {
    persona: PersonaName
    api: StepWiseApi
    session: AuthenticatedSession
    authenticatedPage: Page
    ownedWorkspace: OwnedWorkspace
    ownedRunbook: OwnedRunbook
    loginPage: LoginPage
    knowledgePage: KnowledgePage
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

    ownedWorkspace: async ({ api, session }, use) => {
        const workspace = await api.createWorkspace(session, `E2E workspace ${randomUUID()}`)
        await use({ session, workspace })
    },

    ownedRunbook: async ({ api, ownedWorkspace }, use, testInfo) => {
        const { session, workspace } = ownedWorkspace
        const runbook = await api.createRunbook(session, workspace.id, `E2E runbook ${randomUUID()}`)

        testInfo.annotations.push({ type: "runbook", description: runbook.id })
        await use({ session, workspace, runbook })
        try {
            await api.deletePage(session, runbook.id)
        } catch (error) {
            throw new Error(`Failed to clean up owned runbook ${runbook.id}.`, { cause: error })
        }
    },

    loginPage: async ({ page }, use) => {
        await use(new LoginPage(page))
    },

    knowledgePage: async ({ page }, use) => {
        await use(new KnowledgePage(page))
    },
})

export { expect } from "@playwright/test"
