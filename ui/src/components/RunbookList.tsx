import { observer } from "mobx-react-lite"
import { useContext, useEffect } from "react"
import clsx from "clsx"
import { useNavigate } from "react-router-dom"
import { IconPlus } from "@tabler/icons-react"


import { Button } from "@/components/Button"
import { OrgContext, RootContext, WorkspaceContext } from "../contexts.js"


export const RunbookList = observer(() => {
    const orgCtx = useContext(OrgContext)!
    const workspaceCtx = useContext(WorkspaceContext)!
    const rootStore = useContext(RootContext)!
    const runbooks = rootStore.runbooks

    const navigate = useNavigate()

    useEffect(() => {
        if (!orgCtx.orgId) return
        runbooks.load(orgCtx.orgId)
    }, [orgCtx.orgId])

    return (
        <div style={{display: 'flex', flexDirection: 'column', alignItems: 'flex-start'}}>
            <div className="flex flex-col pl-2">
                {[...runbooks.runbooks].map(r =>
                    <div className="my-0.5">
                        <Button variant="link" key={r.id} onPress={() => {
                            // runbooks.setSelected(r)
                            navigate(`/1/1/${r.id}`)
                        }}>
                            <span className={clsx(
                                runbooks.selectedRunbook?.id == r.id && "underline"
                            )}>
                                {`${r.name}-${r.id}`}
                            </span>
                        </Button>
                    </div>
                )}
            </div>
        </div>
    )
}) as React.FunctionComponent
RunbookList.displayName = 'RunbookList'
