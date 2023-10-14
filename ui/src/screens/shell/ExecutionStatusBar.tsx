import { DateTime, Duration } from 'luxon'

import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { ExecutionStatus, Workflow, WorkflowState } from "@/stores/WorkflowDefinition"
import { observer } from "mobx-react-lite"
import { useEffect, useState } from "react"
import { ProgressBar } from 'react-aria-components'

import './ProgressBar.css'
import { SwButton } from '@/components'
import { IconArrowLeft } from '@tabler/icons-react'
import { SwIcon } from '@/components/Icon/Icon'
import { SwText } from '@/components/Text/Text'
import { useWorkspaceCtx } from '@/contexts'
import { useNavigate } from 'react-router-dom'

export const ExecutionStatusBar = observer(({execution}: {execution: Workflow}) => {
    const workspaceCtx = useWorkspaceCtx()
    const runbook = workspaceCtx.activeRunbook!
    const navigate = useNavigate()
    const state = execution.state

    return <>
        <SplitGroup className="p-4">
            <div>
                <SwButton onPress={() => {
                    workspaceCtx.setActiveRunbook(workspaceCtx.activeRunbook!)
                    navigate(`/${runbook.orgId}/${runbook.workspaceId}/${runbook.id}`)
                }}>
                    <SwIcon icon={IconArrowLeft}/>
                    <SwText>Exit Execution</SwText>
                </SwButton>
            </div>
            <div>
                <DurationDisplay state={execution.state!}/>
            </div>
        </SplitGroup>
        <ProgressBar aria-label='Execution duration..' isIndeterminate={state?.status == ExecutionStatus.Running}>
            <div className="bar">
                <div className="fill" style={{width: '100%'}} />
            </div>
        </ProgressBar>
    </>
})

const DurationDisplay = observer( ({state}: {state: WorkflowState}) => {
    const [_, setTick] = useState(0)

    useEffect(() => {
        const interval = setInterval(() => setTick(Date.now()) , 1000)
        return () => clearInterval(interval)
    }, [])

    const duration = friendlyDuration(state!)

    return <div><div>{duration}</div><div>Duration</div></div>
})


function friendlyDuration(state: WorkflowState) {
    const luxStart = DateTime.fromJSDate(state.startedAt!)
    const luxEnd = DateTime.fromMillis(state.finishedAt?.getTime() || Date.now())

    const diff = luxEnd.diff(luxStart)
    const duration = Duration.fromObject(diff.toObject())

    return duration.toFormat('hh:mm:ss')
}