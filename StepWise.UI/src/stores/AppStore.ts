import { StepWiseClient } from "@/client"
import { action, observable } from "mobx"
import { createUseStore } from "./util"

import type { AppRouter } from '@/routes'
import { RoutePath } from '@/routePaths'
import { OrgCtx } from "./OrgCtx"
import type { WorkspaceCtx } from "./WorkspaceCtx"

type Screen = 'page' | 'activity'

export interface IAppRouter extends Pick<AppRouter, 'navigate'> {}

export class AppStore {
    @observable accessor screen: Screen = 'page'

    constructor(readonly sw: StepWiseClient, readonly router: IAppRouter, readonly org: OrgCtx, readonly workspace: WorkspaceCtx) {}

    @action setScreen(screen: Screen) {
        this.screen = screen
    }

    async resolveWorkspace(useActiveWorkspace = true) {
        const orgId = this.org.orgId
        if (!orgId) return null
        if (useActiveWorkspace && this.workspace.activeWorkspaceId != null) return this.workspace.activeWorkspaceId

        const workspaces = (await this.sw.workspaceList({ org: orgId })).data
        if (this.org.orgId != orgId) return null
        return workspaces.find(workspace => workspace.isDefault)?.id ?? null
    }

    navigateToActivity() {
        return this.navigateToWorkspace('activity')
    }

    navigateToPages() {
        return this.navigateToWorkspace('page')
    }

    private async navigateToWorkspace(screen: Screen) {
        const orgId = this.org.orgId
        const workspaceId = await this.resolveWorkspace()
        if (workspaceId == null || this.org.orgId != orgId) return
        this.setScreen(screen)
        this.router.navigate({
            to: screen == 'activity' ? RoutePath.WorkspaceActivity : RoutePath.EditPage,
            params: {org: String(orgId), workspace: String(workspaceId), page: undefined}
        })
    }
}
export const [AppCtx, useAppStore] = createUseStore(AppStore)
