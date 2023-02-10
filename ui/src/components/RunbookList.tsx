import { Button } from "@mantine/core"
import { observer } from "mobx-react-lite"
import { useContext, useEffect } from "react"
import { RootContext } from "../contexts.js"


export const RunbookList = observer(() => {
    const rootStore = useContext(RootContext)!
    const runbooks = rootStore.runbooks

    useEffect(() => {
        runbooks.load()
    }, [])

    return (
        <div style={{display: 'flex', flexDirection: 'column'}}>
            {[...runbooks.runbooks].map(r =>
                <Button unstyled key={r.id}>{r.name}</Button>
            )}
        </div>
    )
}) as React.FunctionComponent
RunbookList.displayName = 'RunbookList'
