import { RoutePath } from '@/routePaths'
import { useEffect, useState } from "react"
import { useNavigate } from "@tanstack/react-router"
import humanizeDuration from "humanize-duration"
import { observer } from "mobx-react-lite"
import { IconLink } from "@tabler/icons-react"

import { SwButton } from "@/components"
import { SwIcon } from "@/components/Icon/Icon"
import { SwTable } from "@/components/Table/Table"
import { SwText } from "@/components/Text/Text"
import { WorkflowHistory } from "@/components/widgets/charts/workflow/WorkflowHistory"
import { WorkflowMonthly } from "@/components/widgets/charts/workflow/WorkflowMonthly"
import { useWorkspaceCtx } from "@/contexts"
import { useRootStore } from "@/hooks/useStores"
import { AbstractStep, IStep, Step } from "@/stores/WorkflowDefinition"

import { Column, Row, TableBody, TableHeader, Cell } from "react-aria-components"



export const ActivityContent = () =>
    <div className="flex bg-sky-50 h-full w-full gap-4 pt-6 px-4">
        <div className="w-48 h-full grow-0 shrink-0 border border-danger">Activity</div>
        <div className="flex flex-col grow gap-4">
            <Top/>
            <div className="flex gap-4 h-48">
                <div className="rounded-md grow bg-surface">
                    <WorkflowMonthly/>
                </div>
                <div className="rounded-md grow bg-surface">
                    <WorkflowHistory/>
                </div>
            </div>
        </div>
    </div>

const Top = () => {
    return <div className="h-48 rounded-md bg-surface">
        <UserRunbookActivityTable/>
    </div>
}


type ActivityInfo = {id: string, step: Step, runbookExecutionId: string, runbookName: string, startedAt?: Date | null}

export const UserRunbookActivityTable = observer(() => {
    const root = useRootStore()

    const [data, setData] = useState<ActivityInfo[]>([])
    const load = async () => {
        const steps = (await root.sw.stepActivityGetForUser()).data
        setData(steps.map(s => ({id: s.id, step: AbstractStep.FromSpec(s.key, s as IStep), runbookExecutionId: s.runbookExecutionId, runbookName: s.runbookName, startedAt: s.startedAt})))
    }
    useEffect(() => {load()}, [])

    return (
        <SwTable>
            <TableHeader>
                <Column>Execution</Column>
                <Column>Runbook</Column>
                <Column isRowHeader>Step</Column>
                <Column>Type</Column>
                <Column>Started</Column>
                <Column>Reason</Column>
            </TableHeader>
            <TableBody items={data}>
                { (item) => <ActivityRow info={item}/>}
            </TableBody>
        </SwTable>
    )
})

const ActivityRow = observer( ({info}: {info: ActivityInfo}) => {
    const {step, runbookExecutionId, runbookName, startedAt} = info
    const workspaceCtx = useWorkspaceCtx()
    const navigate = useNavigate()

    const isActive = workspaceCtx.activeRunbookExecution?.id == runbookExecutionId

    return <Row key={step.id}>
        <Cell><SwButton appearance={isActive ? 'fill' : 'outline'} onPress={() => {
            workspaceCtx.loadActiveRunbookExecution(runbookExecutionId)
            navigate({to: RoutePath.Execution, params: {org: String(workspaceCtx.orgCtx.orgId), workspace: "1", execution: runbookExecutionId}})
        }}><SwText>#{runbookExecutionId.split('-')[0]}</SwText><SwIcon icon={IconLink}/></SwButton></Cell>
        <Cell>{runbookName}</Cell>
        <Cell>{step.displayName}</Cell>
        <Cell>{step.displayType}</Cell>
        <Cell>{humanizeDuration(startedAt ? Date.now() - startedAt.getTime() : 0, {largest: 2})} ago</Cell>
        <Cell>Requires your approval.</Cell>
    </Row>
})
