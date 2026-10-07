import { z } from 'zod'
import type { RootStore } from '@/stores/Root'

export function createAssistantTools(root: RootStore, orgId: number) {
    const { sw, workspaceCtx: workspace, app } = root

    function ensureCurrentSession(signal: AbortSignal) {
        signal.throwIfAborted()
        if (root.orgCtx.orgId !== orgId || !root.auth.user)
            throw new Error('The active session changed. Start a new conversation.')
    }

    return {
        context: {
            toolName: 'get_app_context',
            description: 'Get the current screen, workspace, page, and available workspaces. Does not read page content.',
            parameters: z.object({}),
            execute: async (_: Record<string, never>, { abortSignal }: { abortSignal: AbortSignal }) => {
                ensureCurrentSession(abortSignal)
                const { data: workspaces } = await sw.workspaceList({ org: orgId }, { signal: abortSignal })
                ensureCurrentSession(abortSignal)
                const page = workspace.activeDoc && workspace.activePage?.workspaceId === workspace.activeWorkspaceId
                    ? workspace.activePage : null
                return {
                    screen: app.screen,
                    workspaceId: workspace.activeWorkspaceId,
                    mode: workspace.mode,
                    page: page ? { id: page.id, name: page.name, isRunbook: page.isRunbook } : null,
                    workspaces: workspaces.map(({ id, name }) => ({ id, name })),
                }
            },
        },
        openPage: {
            toolName: 'open_page',
            description: 'Open an accessible page in reading mode when the user asks to navigate. Use a page ID from search_pages or get_app_context.',
            parameters: z.object({ pageId: z.uuid() }),
            execute: async ({ pageId }: { pageId: string }, { abortSignal }: { abortSignal: AbortSignal }) => {
                ensureCurrentSession(abortSignal)
                const { data } = await sw.pageGet({ orgId, pageId }, { signal: abortSignal })
                ensureCurrentSession(abortSignal)
                const [page] = root.pages.add(data)
                workspace.setActivePage(page)
                app.setScreen('page')
                await app.router.navigate(`/${orgId}/${page.workspaceId}/${page.id}`)
                return { opened: true, pageId: page.id, name: page.name }
            },
        },
        openWorkspace: {
            toolName: 'open_workspace',
            description: 'Open an accessible workspace when the user asks to switch workspaces. Use an ID returned by get_app_context.',
            parameters: z.object({ workspaceId: z.number().int().positive() }),
            execute: async ({ workspaceId }: { workspaceId: number }, { abortSignal }: { abortSignal: AbortSignal }) => {
                ensureCurrentSession(abortSignal)
                const { data } = await sw.workspaceList({ org: orgId }, { signal: abortSignal })
                ensureCurrentSession(abortSignal)
                const target = data.find(workspace => workspace.id === workspaceId)
                if (!target) throw new Error('Workspace is unavailable.')
                workspace.setActiveWorkspace(target.id)
                workspace.setActivePage(null)
                app.setScreen('page')
                await app.router.navigate(`/${orgId}/${target.id}`)
                return { opened: true, workspaceId: target.id, name: target.name }
            },
        },
    }
}
