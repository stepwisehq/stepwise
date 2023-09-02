import { DateTime, Duration } from 'luxon'

import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { Execution } from "@/stores/Execution"
import { RunbookExecution } from "@/stores/Runbook"
import { Workflow } from "@/stores/WorkflowDefinition"
import { observer } from "mobx-react-lite"
import { useEffect, useState } from "react"


export const ExecutionStatusBar = observer(({execution}: {execution: Workflow}) => {
    const [duration, setDuration] = useState(friendlyDuration(execution.startedAt!))

    useEffect(() => {
        const interval = setInterval(() => { setDuration(friendlyDuration(execution.startedAt!)) }, 1000)
        return () => clearInterval(interval)
    }, [])

    return <>
        <SplitGroup>
            <div/>
            <div>
                {duration}
            </div>
        </SplitGroup>
    </>
})


function friendlyDuration(start: Date) {
    const luxStart = DateTime.fromJSDate(start)
    const luxNow = DateTime.now()

    const diff = luxNow.diff(luxStart)
    const duration = Duration.fromObject(diff.toObject())

    return duration.toFormat('hh:mm:ss')
}