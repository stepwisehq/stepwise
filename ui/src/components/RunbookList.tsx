import { Button } from "@/components/Button.js"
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
            <Button label="Create" onClick={() => runbooks.create('Foo')}/>
            <div>Selected {runbooks.selectedRunbook?.id}</div>
            {[...runbooks.runbooks].map(r =>
                <Button key={r.id} label={`${r.name}-${r.id}`} onPress={() => runbooks.setSelected(r)}/>
            )}
        </div>
    )
}) as React.FunctionComponent
RunbookList.displayName = 'RunbookList'
