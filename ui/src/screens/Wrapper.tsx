import { PropsWithChildren, useContext, useEffect, useMemo } from "react"
import { Shell } from "./Shell"
import { createSearchParams, useLocation, useMatches, useNavigate, useParams } from "react-router-dom"
import { OrgContext, WorkspaceContext } from "@/contexts"
import { RoutePath } from "@/routes"


interface Props extends PropsWithChildren {
    routePath?: RoutePath
}

export const Wrapper = ({children, routePath}: Props) => {
    const orgCtx = useContext(OrgContext)!
    const workspaceCtx = useContext(WorkspaceContext)!
    const params = useParams()
    const location = useLocation()
    const matches = useMatches()
    const navigate = useNavigate()

    console.log(location)

    useEffect(() => {
        if (!orgCtx.orgId) {
            console.log('Navigating to login')
            navigate({
                pathname: '/auth/login',
                search: createSearchParams({
                    continueTo: location.pathname
                }).toString()
            })
        }
    }, [])

    useMemo(() => {
        if (params.org) orgCtx.orgId = Number(params.org)
        if (params.runbook) workspaceCtx.loadActiveRunbook(Number(params.runbook))
    }, [params, location])

    return <><Shell/></>
}