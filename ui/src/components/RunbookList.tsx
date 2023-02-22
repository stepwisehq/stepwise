import { Button } from "@/components/Button"
import { observer } from "mobx-react-lite"
import { useContext, useEffect } from "react"
import { RootContext } from "../contexts.js"
import clsx from "clsx"


export const RunbookList = observer(() => {
    const rootStore = useContext(RootContext)!
    const runbooks = rootStore.runbooks

    useEffect(() => {
        runbooks.load()
    }, [])

    return (
        <div style={{display: 'flex', flexDirection: 'column', alignItems: 'flex-start'}}>
            <div className="mb-1.5">
                <Button variant="link" onClick={() => runbooks.create('Foo')}>
                    <span className="underline">Create</span>
                </Button>
            </div>
            <div className="flex flex-col pl-2">
                {[...runbooks.runbooks].map(r =>
                    <div className="my-0.5">
                        <Button variant="link" key={r.id} onPress={() => runbooks.setSelected(r)}>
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
