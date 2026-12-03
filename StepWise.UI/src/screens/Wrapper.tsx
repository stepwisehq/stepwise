import { useContext, useEffect, useLayoutEffect } from "react"
import { Shell } from "./Shell"
import { useLocation, useNavigate, useRouter, useRouterState, useMatch, useParams } from "@tanstack/react-router"
import { OrgContext, WorkspaceContext } from "@/contexts"
import { RoutePath } from '@/routePaths'
import { isHistoryNavigation } from '@/historyNavigation'
import { useAppStore } from "@/stores/AppStore"
import { observer } from "mobx-react-lite"
import { runInAction } from "mobx"


export const Wrapper = observer(() => {
    const orgCtx = useContext(OrgContext)!
    const app = useAppStore()
    const workspaceCtx = useContext(WorkspaceContext)!
    const match = useMatch({strict: false})
    const params = useParams({strict: false})
    const location = useLocation()
    const navigate = useNavigate()
    const router = useRouter()
    const isPop = isHistoryNavigation(router.history)
    // Global URL and history metadata can advance before the route match commits.
    const isRouting = useRouterState({select: state => state.status !== 'idle'})

    const orgId = orgCtx.orgId

    useLayoutEffect(() => {
        if (!orgCtx.orgId) return
        if (params.org) runInAction(() => { orgCtx.orgId = Number(params.org) })
        if (params.workspace) workspaceCtx.setActiveWorkspace(Number(params.workspace))
        app.setScreen(match.routeId == RoutePath.WorkspaceActivity ? 'activity' : 'page')
    }, [params.org, params.workspace, match.routeId, orgCtx, workspaceCtx, app])

    useEffect(() => {
        if (isRouting) return
        if (!orgId) {
            navigate({
                to: RoutePath.AuthLogin,
                search: {returnUrl: `${location.pathname}${location.searchStr}${location.hash ? '#' + location.hash : ''}`}
            })
            return
        }
        if (location.pathname != '/') return

        let cancelled = false
        app.resolveWorkspace(false).then(workspaceId => {
            if (!cancelled && workspaceId != null)
                navigate({to: RoutePath.EditPage, params: {org: String(orgId), workspace: String(workspaceId), page: undefined}, replace: true})
        })
        return () => { cancelled = true }
    }, [isRouting, orgId, location.pathname, location.searchStr, location.hash, app, navigate])

    useEffect(() => {
        if (isRouting || !orgId) return
        if (match.routeId == RoutePath.EditPage) {
            if (params.page && (isPop || workspaceCtx.activePage?.id != params.page))
                workspaceCtx.loadActivePage(params.page)
        } else if (match.routeId == RoutePath.Execution) {
            if (params.execution && (isPop || workspaceCtx.activeRunbookExecution?.id != params.execution))
                workspaceCtx.loadActiveRunbookExecution(params.execution)
        }
    }, [isRouting, orgId, params.page, params.execution, location.state.__TSR_key, isPop, match.routeId, workspaceCtx])

    if (!orgId || match.pathname == '/' || Number(params.org) != orgId) return null

    return <Shell/>
})
