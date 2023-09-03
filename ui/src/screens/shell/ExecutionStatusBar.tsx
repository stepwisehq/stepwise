import { DateTime, Duration } from 'luxon'

import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { Execution } from "@/stores/Execution"
import { RunbookExecution } from "@/stores/Runbook"
import { Workflow } from "@/stores/WorkflowDefinition"
import { observer } from "mobx-react-lite"
import { useEffect, useState } from "react"
import { ProgressBar } from 'react-aria-components'

import './ProgressBar.css'

export const ExecutionStatusBar = observer(({execution}: {execution: Workflow}) => {
    const state = execution.state
    const [duration, setDuration] = useState(friendlyDuration(state!.startedAt!))

    useEffect(() => {
        const interval = setInterval(() => { setDuration(friendlyDuration(state!.startedAt!)) }, 1000)
        return () => clearInterval(interval)
    }, [])

    return <>
        <SplitGroup className="p-4">
            <div/>
            <div>
                <div>{duration}</div><div>Duration</div>
            </div>
        </SplitGroup>
        <ProgressBar aria-label='Execution duration..' isIndeterminate>
            <div className="bar">
                <div className="fill" style={{width: '100%'}} />
            </div>
        </ProgressBar>
    </>
})


function friendlyDuration(start: Date) {
    const luxStart = DateTime.fromJSDate(start)
    const luxNow = DateTime.now()

    const diff = luxNow.diff(luxStart)
    const duration = Duration.fromObject(diff.toObject())

    return duration.toFormat('hh:mm:ss')
}