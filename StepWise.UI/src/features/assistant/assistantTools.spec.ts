import { describe, expect, it, vi } from 'vitest'
import type { RootStore } from '@/stores/Root'
import { RoutePath } from '@/routePaths'
import { createAssistantTools } from './assistantTools'

function setup() {
    const page = { id: 'page-a', name: 'Recovery', workspaceId: 10 }
    const root = {
        orgCtx: { orgId: 1 }, auth: { user: {} },
        sw: {
            pageGet: vi.fn().mockResolvedValue({ data: page }),
            workspaceList: vi.fn().mockResolvedValue({ data: [{ id: 10, name: 'Operations' }] }),
        },
        pages: { add: vi.fn().mockReturnValue([page]) },
        workspaceCtx: { setActivePage: vi.fn(), setActiveWorkspace: vi.fn() },
        app: { setScreen: vi.fn(), router: { navigate: vi.fn() } },
    }
    return { root, tools: createAssistantTools(root as unknown as RootStore, 1) }
}

const context = () => ({ abortSignal: new AbortController().signal })

describe('assistant navigation', () => {
    it('opens a page using its authorized workspace', async () => {
        const { root, tools } = setup()
        expect(await tools.openPage.execute({ pageId: 'page-a' }, context())).toEqual({
            opened: true, pageId: 'page-a', name: 'Recovery',
        })
        expect(root.app.router.navigate).toHaveBeenCalledWith({
            to: RoutePath.EditPage,
            params: { org: '1', workspace: '10', page: 'page-a' },
        })
    })

    it('does not navigate when the organization changes during a page lookup', async () => {
        const { root, tools } = setup()
        root.sw.pageGet.mockImplementation(async () => {
            root.orgCtx.orgId = 2
            return { data: { id: 'page-a', name: 'Recovery', workspaceId: 10 } }
        })
        await expect(tools.openPage.execute({ pageId: 'page-a' }, context())).rejects.toThrow('session changed')
        expect(root.app.router.navigate).not.toHaveBeenCalled()
        expect(root.pages.add).not.toHaveBeenCalled()
    })

    it('rejects unavailable workspaces and cancelled navigation', async () => {
        const { root, tools } = setup()
        await expect(tools.openWorkspace.execute({ workspaceId: 99 }, context())).rejects.toThrow('unavailable')
        const controller = new AbortController()
        controller.abort()
        await expect(tools.openPage.execute({ pageId: 'page-a' }, { abortSignal: controller.signal })).rejects.toThrow()
        expect(root.app.router.navigate).not.toHaveBeenCalled()
        expect(root.sw.pageGet).not.toHaveBeenCalled()
    })
})
