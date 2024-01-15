import { SwBadge } from "@/components/Badge/Badge"
import { SwIcon } from "@/components/Icon/Icon"
import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { SwText } from "@/components/Text/Text"
import { useWorkspaceCtx } from "@/contexts"
import { Execution } from "@/stores/Execution"
import { RunbookExecution } from "@/stores/Runbook"
import { ExecutionStatus, Prompt, PromptStep, Response, ResponseRec, Step, StepState, StepType, Workflow, WorkflowState } from "@/stores/WorkflowDefinition"
import { IconBolt, IconCircleCheck, IconCircleX, IconProgress } from "@tabler/icons-react"
import humanizeDuration from "humanize-duration"
import { observer } from "mobx-react-lite"


export const Summary = observer(() => {
    const workspaceCtx = useWorkspaceCtx()
    const runbookEx = workspaceCtx.activeRunbookExecution
    const workflow = workspaceCtx.activeWorkflow
    const wfState = workflow?.state

    if (!workflow || !wfState || !runbookEx) return <></>

    return  <div className="sw-scroller h-full">
        <div className="flex flex-col py-4 px-2 gap-4 max-w-5xl mx-auto">
            <SplitGroup>
                <div className="flex gap-2 text-5xl items-center">
                    <SwIcon icon={IconBolt}/>
                    Execution
                </div>
                <div>
                    <StatusBadge status={wfState.status}/>
                </div>
            </SplitGroup>
            <QuickRef state={wfState} runbookEx={runbookEx}/>
            <Steps workflow={workflow}/>
        </div>
    </div>
})


const StatusBadge = ({status}: {status: ExecutionStatus}) => {
    const [variant, icon] =
        status == ExecutionStatus.Succeeded ? ['positive', IconCircleCheck]
        : status == ExecutionStatus.Failed ? ['negative', IconCircleX]
        : status == ExecutionStatus.Running ? ['info', IconProgress]
        : ['neutral', IconProgress]

    // @ts-ignore
    return <SwBadge variant={variant}>
        <SwIcon icon={icon} />
        <SwText>{status}</SwText>
    </SwBadge>
}

const QuickRef = ({state, runbookEx}: {state: WorkflowState, runbookEx: RunbookExecution}) => {

    const duration = (state.startedAt && state.finishedAt) ?
        `${humanizeDuration((state.finishedAt.getTime() - state.startedAt.getTime()), {maxDecimalPoints: 0, largest: 2, delimiter: ' '})}`
        : '-- --'

    return <div className="flex gap-8 bg-gray-100 rounded rounded-md p-4">
        <QuickRefItem label="Duration" data={duration} />
        <QuickRefItem label="Trigger" data={"Manual"} />
        <QuickRefItem label="Id" data={`#${runbookEx.id.split('-')[0].slice(0, 6)}`} />
        <QuickRefItem label="Author" data={`@${state.author.userName}`} />
    </div>
}

const QuickRefItem = ({label, data}: {label: string, data: string}) => (
    <div className="flex flex-col items-center text-center">
        <span className="">{label}</span>
        <span className="text-5xl font-bold">{data}</span>
    </div>
)

const Steps = ({workflow}: {workflow: Workflow}) => {
    return <div className="flex flex-col gap-2">
        {workflow.stepList.map(s => <StepItem step={s}/>)}
    </div>
}


const StepItem = ({step}: {step: Step}) => {
    return <div className="border border-slate-500 p-2 rounded">
        {step.key}
        <div className="ml-2">
            {step instanceof PromptStep && Array.from(step.prompts.values()).map(p => <PromptItem prompt={p}/>)}
        </div>
    </div>
}

const PromptItem = observer(({prompt}: {prompt: Prompt}) => {
    console.log("Prompt summary", prompt)
    return <div>
        {prompt.key}
        <div className="ml-2">
            {prompt.state?.responses.map(r => <ResponseItem resp={r}/>)}
        </div>
    </div>
})

const ResponseItem = observer(({resp}: {resp: ResponseRec}) => {
    console.log('ResponseItem', resp)
    return <div className="flex gap-2">
        <span>{resp.author.userName}</span>
        <span>{resp.createdAt.toLocaleString()}</span>
        <span>{`${resp.value ?? ''}`}</span>
    </div>
})