import { PropsWithChildren, useContext, useEffect } from "react"
import { Shell } from "./Shell"
import { useParams } from "react-router-dom"
import { OrgContext, WorkspaceContext } from "@/contexts"

export const Wrapper: React.FunctionComponent = ({children}: PropsWithChildren) => {
    const orgCtx = useContext(OrgContext)!
    const workspaceCtx = useContext(WorkspaceContext)!
    const params = useParams()


    useEffect(() => {
        console.log('Do params stuff')
        orgCtx.orgId = Number(params.org)
        workspaceCtx.loadActiveRunbook(Number(params.runbook))
    }, [params])

    console.log('Wrapper')
    console.log(params)




    return <><Shell/></>
}