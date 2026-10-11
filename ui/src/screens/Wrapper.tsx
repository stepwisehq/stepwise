import { PropsWithChildren, useContext, useEffect, useLayoutEffect } from "react"
import { Shell } from "./Shell"
import { createSearchParams, NavigationType, useLocation, useNavigate, useNavigationType, useParams } from "react-router-dom"
import { OrgContext, WorkspaceContext } from "@/contexts"
import { RoutePath } from "@/routes"
import { useAppStore } from "@/stores/AppStore"
import { observer } from "mobx-react-lite"
import { runInAction } from "mobx"


interface Props extends PropsWithChildren {
    routePath?: RoutePath
}

export const Wrapper = observer(({routePath}: Props) => {
    const orgCtx = useContext(OrgContext)!
    const app = useAppStore()
    const workspaceCtx = useContext(WorkspaceContext)!
    const params = useParams()
    const location = useLocation()
    const navigate = useNavigate()
    const navType = useNavigationType()

    const orgId = orgCtx.orgId

    useLayoutEffect(() => {
        if (!orgCtx.orgId) return
        if (params.org) runInAction(() => { orgCtx.orgId = Number(params.org) })
        if (params.workspace) workspaceCtx.setActiveWorkspace(Number(params.workspace))
        app.setScreen(routePath == RoutePath.WorkspaceActivity ? 'activity' : 'page')
    }, [params.org, params.workspace, location.key, routePath, orgCtx, workspaceCtx, app])

    useEffect(() => {
        if (!orgId) {
            navigate({
                pathname: '/auth/login',
                search: createSearchParams({
                    returnUrl: `${location.pathname}${location.search}${location.hash}`
                }).toString()
            })
            return
        }
        if (location.pathname != '/') return

        let cancelled = false
        app.resolveWorkspace(false).then(workspaceId => {
            if (!cancelled && workspaceId != null)
                navigate(`/${orgId}/${workspaceId}`, {replace: true})
        })
        return () => { cancelled = true }
    }, [orgId, location.pathname, location.search, location.hash, app, navigate])

    useEffect(() => {
        if (!orgId) return

        if (routePath == RoutePath.EditPage) {
            if (params.page && (navType == NavigationType.Pop || workspaceCtx.activePage?.id != params.page))
                workspaceCtx.loadActivePage(params.page)
        } else if (routePath == RoutePath.Execution) {
            if (params.execution && (navType == NavigationType.Pop || workspaceCtx.activeRunbookExecution?.id != params.execution))
                workspaceCtx.loadActiveRunbookExecution(params.execution)
        }
    }, [orgId, params.page, params.execution, location.key, navType, routePath, workspaceCtx])

    if (!orgId || location.pathname == '/' || Number(params.org) != orgId) return null

    return <Shell/>
})
