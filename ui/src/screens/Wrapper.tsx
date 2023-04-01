import { PropsWithChildren, useContext, useEffect, useMemo } from "react"
import { Shell } from "./Shell"
import { useMatches, useParams } from "react-router-dom"
import { OrgContext, WorkspaceContext } from "@/contexts"
import { RoutePath } from "@/routes"


interface Props extends PropsWithChildren {
    routePath?: RoutePath
}

export const Wrapper = ({children, routePath}: Props) => {
    const orgCtx = useContext(OrgContext)!
    const workspaceCtx = useContext(WorkspaceContext)!
    const params = useParams()
    const matches = useMatches()

    useMemo(() => {
        console.log('Do params stuff')
        if (params.org) orgCtx.orgId = Number(params.org)
        workspaceCtx.loadActiveRunbook(Number(params.runbook))
    }, [params])

    return <><Shell/></>
}