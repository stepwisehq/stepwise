import type { APIRequestContext, APIResponse } from "@playwright/test"

export type PersonaName = "Developer" | "Administrator"

interface DevelopmentUser {
    id: string
    displayName: string
    userName: string
    isSysAdmin: boolean
}

interface AuthInfo {
    developmentUsers: DevelopmentUser[]
}

export interface AuthenticatedSession {
    id: string
    userName: string
    orgId: number
    avatarUrl?: string
}

export interface WorkspaceDto {
    id: number
    name: string
    orgId: number
    isDefault: boolean
}

export interface PageDto {
    id: string
    name: string
    orgId: number
    workspaceId: number
    isRunbook: boolean
    docId: string
    workflowRef?: { id: string; revision: number }
    currentPublication?: PagePublicationDto
}

export interface PagePublicationDto {
    id: string
    doc: { id: string; version: number }
    workflowRef?: { id: string; revision: number }
}

export class StepWiseApi {
    constructor(
        private readonly request: APIRequestContext,
        private readonly origin: string,
    ) {}

    async login(personaName: PersonaName): Promise<AuthenticatedSession> {
        let authResponse: APIResponse
        try {
            authResponse = await this.request.get("/api/v1/auth", { timeout: 10_000 })
        } catch (error) {
            throw new Error(`Could not reach the StepWise UI at ${this.origin}. Start the Aspire stack and verify STEPWISE_UI_ORIGIN.`, { cause: error })
        }

        await expectStatus(authResponse, 200, "discover development login personas")
        const auth = await authResponse.json() as AuthInfo
        if (auth.developmentUsers.length === 0) {
            throw new Error("Development login is unavailable. Run a Debug build in the Development environment.")
        }

        const persona = auth.developmentUsers.find(user => user.displayName === personaName)
        if (!persona) {
            throw new Error(`Development login persona ${JSON.stringify(personaName)} is unavailable.`)
        }

        const response = await this.request.post("/api/v1/auth/dev-login", {
            data: { userId: persona.id },
            headers: { Origin: this.origin },
        })
        await expectStatus(response, 200, `sign in as ${personaName}`)
        return await response.json() as AuthenticatedSession
    }

    async createWorkspace(session: AuthenticatedSession, name: string): Promise<WorkspaceDto> {
        const response = await this.request.post(`/api/v1/orgs/${session.orgId}/workspaces`, {
            data: { name },
            headers: organizationHeaders(session.orgId),
        })
        await expectStatus(response, 201, "create test workspace")
        return await response.json() as WorkspaceDto
    }

    async listWorkspaces(session: AuthenticatedSession): Promise<WorkspaceDto[]> {
        const response = await this.request.get(`/api/v1/orgs/${session.orgId}/workspaces`, {
            headers: organizationHeaders(session.orgId),
        })
        await expectStatus(response, 200, "list workspaces")
        return await response.json() as WorkspaceDto[]
    }

    async createRunbook(session: AuthenticatedSession, workspaceId: number, name: string): Promise<PageDto> {
        const response = await this.request.post(`/api/v1/orgs/${session.orgId}/${workspaceId}/pages`, {
            data: { name, isRunbook: true },
            headers: organizationHeaders(session.orgId),
        })
        await expectStatus(response, 201, "create test runbook")
        return await response.json() as PageDto
    }

    async getPage(session: AuthenticatedSession, pageId: string): Promise<PageDto> {
        const response = await this.request.get(`/api/v1/orgs/${session.orgId}/pages/${pageId}`, {
            headers: organizationHeaders(session.orgId),
        })
        await expectStatus(response, 200, "read test page")
        return await response.json() as PageDto
    }

    async deletePage(session: AuthenticatedSession, pageId: string): Promise<void> {
        const response = await this.request.delete(`/api/v1/orgs/${session.orgId}/pages/${pageId}`, {
            headers: organizationHeaders(session.orgId),
        })
        await expectStatus(response, 200, "clean up test page")
    }
}

export const organizationHeaders = (orgId: number) => ({ "x-sw-org-id": orgId.toString() })

async function expectStatus(response: APIResponse, expected: number, operation: string): Promise<void> {
    if (response.status() === expected) return
    const body = await response.text()
    throw new Error(`Could not ${operation}: ${response.status()} ${response.statusText()}${body ? `\n${body}` : ""}`)
}
