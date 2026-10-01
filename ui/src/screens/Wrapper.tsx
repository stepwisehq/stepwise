import { PropsWithChildren, useContext, useEffect, useMemo } from "react"
import { Shell } from "./Shell"
import { createSearchParams, NavigationType, useLocation, useNavigate, useNavigationType, useParams } from "react-router-dom"
import { OrgContext, WorkspaceContext } from "@/contexts"
import { RoutePath } from "@/routes"
import { useAppStore } from "@/stores/AppStore"


interface Props extends PropsWithChildren {
    routePath?: RoutePath
}

export const Wrapper = ({children, routePath}: Props) => {
    const orgCtx = useContext(OrgContext)!
    const app = useAppStore()
    const workspaceCtx = useContext(WorkspaceContext)!
    const params = useParams()
    const location = useLocation()
    const navigate = useNavigate()
    const navType = useNavigationType()

    useEffect(() => {
        if (!orgCtx.orgId) {
            navigate({
                pathname: '/auth/login',
                search: createSearchParams({
                    returnUrl: `${location.pathname}${location.search}${location.hash}`
                }).toString()
            })
        }
    }, [])

    useMemo(() => {
        console.timeEnd("Navigate")

        if (navType != NavigationType.Pop) return

        if (routePath == RoutePath.WorkspaceActivity)
            app.setScreen('activity')

        if (params.org) orgCtx.orgId = Number(params.org)
        if (params.workspace) workspaceCtx.setActiveWorkspace(Number(params.workspace))
        if (routePath == RoutePath.EditPage) {
            if (params.page) workspaceCtx.loadActivePage(params.page)
        } else if (routePath == RoutePath.Execution) {
            if (params.execution)
                workspaceCtx.loadActiveRunbookExecution(params.execution)
        }
    }, [params, location])

    return <><Shell/></>
}
