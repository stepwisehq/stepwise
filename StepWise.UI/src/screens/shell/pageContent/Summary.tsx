import { SwBadge } from "@/components/Badge/Badge"
import { SwIcon } from "@/components/Icon/Icon"
import { SwText } from "@/components/Text/Text"
import { useWorkspaceCtx } from "@/contexts"
import { RunbookExecution } from "@/stores/Page"
import { ExecutionStatus, Input, InputStep, ResponseRec, Step, StepStatus, StepType, Workflow, WorkflowState } from "@/stores/WorkflowDefinition"
import { IconClock, IconKey, IconCircleCheck, IconCircleX, IconProgress } from "@tabler/icons-react"
import humanizeDuration from "humanize-duration"
import { observer } from "mobx-react-lite"


export const Summary = observer(() => {
    const workspaceCtx = useWorkspaceCtx()
    const runbookExecution = workspaceCtx.activeRunbookExecution
    const workflow = workspaceCtx.activeWorkflow
    const wfState = workflow?.state

    if (!workflow || !wfState || !runbookExecution) return <></>

    return  <div className="sw-scroller h-full xl:max-w-4xl 2xl:max-w-5xl 3xl:max-w-6xl mx-auto">
        <div className="flex flex-col py-4 px-2 gap-4 max-w-5xl mx-auto">

            <QuickRef state={wfState} runbookExecution={runbookExecution}/>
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

const StepStatusBadge = ({status}: {status: StepStatus}) => {
    const [variant, icon] =
        status == StepStatus.Succeeded ? ['positive', IconCircleCheck]
        : status == StepStatus.Failed ? ['negative', IconCircleX]
        : status == StepStatus.Running ? ['info', IconProgress]
        : ['neutral', IconProgress]

    // @ts-ignore
    return <SwBadge variant={variant} size="md" roundedstyle="rounded-full">
        <SwIcon icon={icon} />
    </SwBadge>
}

const QuickRef = ({state, runbookExecution}: {state: WorkflowState, runbookExecution: RunbookExecution}) => {

    const duration = (state.startedAt && state.finishedAt) ?
        `${humanizeDuration((state.finishedAt.getTime() - state.startedAt.getTime()), {maxDecimalPoints: 0, largest: 2, delimiter: ' '})}`
        : '-- --'

    return <div className="grid grid-cols-4 gap-2 rounded-md py-4">
        <QuickRefItem label="Duration" data={duration} />
        <QuickRefItem label="Trigger" data={"Manual"} />
        <QuickRefItem label="Id" data={`#${runbookExecution.id.split('-')[0].slice(0, 6)}`} />
        <QuickRefItem label="Author" data={state.author.mentionName} />
    </div>
}

const QuickRefItem = ({label, data}: {label: string, data: string}) => (
    <div className="flex flex-col items-center text-center bg-surface-muted rounded-xl p-3 ">
        <div className="uppercase tracking-wide text-xs  text-content-subtle">{label}</div>
        <div className="text-xl font-bold text-ellipsis overflow-hidden max-w-[100px] xl:max-w-[160px]">{data}</div>
    </div>
)

const Steps = ({workflow}: {workflow: Workflow}) => {
    return <div className="flex flex-col gap-0 mt-6 mr-3">
        {workflow.stepList.map((s, index) => <StepItem step={s} index={index}/>)}
    </div>
}


const StepItem = ({step, index}: {step: Step, index: number}) => {
    const duration = (step.startedAt && step.finishedAt) ?
    `${humanizeDuration((step.finishedAt.getTime() - step.startedAt.getTime()), {maxDecimalPoints: 0, largest: 2, delimiter: ' '})}`
    : '-- --'
    return <div className="relative border-control-border border-l-[2px] last:border-l-surface ml-6">
        <div className="absolute top-[-10px] left-[-22px] h-10 w-10 bg-secondary border-[6px] border-surface font-bold text-content-muted rounded-full  flex items-center justify-center  ">
            <div>{index+1}</div>
        </div>
        <div className="border-2 border-control-border ml-9 -mt-4 mb-8 rounded-lg relative">
            <div className="bg-surface border-l-2 border-b-2 border-control-border h-4 w-4 top-[19px] left-[-9px] rotate-45 transform-gpu absolute"></div>
            <div className="flex justify-start items-start">

                    <div className="w-full">
                        <div className="flex p-4 border-b-2 border-control-border">
                            <div className="mr-3">
                                <StepStatusBadge status={step.status!}/>
                            </div>
                            <div>
                                <div className="text-3xl -mt-1 capitalize">{step.displayName}</div>
                                <div className="text-sm text-content-subtle ">{step.comment}</div>
                            </div>
                        </div>
                        <div className="p-4">
                        <StepSummary step={step}/>
                        </div>
                        <div className="text-xs bg-surface-muted w-full p-4">
                            <span className="font-mono bg-control-border text-content-muted rounded-full px-2 py-1">
                                <IconClock size="15" className="-mt-[.6px] mr-1 inline-block"/>
                                {duration}
                            </span>
                            <span className="font-mono text-content-muted rounded-full px-2 py-1">
                                <IconKey size="15" className="-mt-[.6px] mr-1 inline-block"/>
                                {step.id}
                            </span>
                        </div>

                </div>
            </div>


        </div>

    </div>
}

const StepSummary = ({step}: {step: Step}) => {
    if (step instanceof InputStep)
        return <ItemStepSummary step={step}/>
    else
        return <></>
}

const ItemStepSummary = ({step}: {step: InputStep}) => {
    return <>
        {step?.state?.submittedAt && <div className="flex justify-between">
            <div className="flex items-center jusitfy-center">
                <span className="bg-warning-subtle text-warning rounded-control px-2 py-1 mr-2 text-sm font-bold">Submitter</span>
                <span className="font-semibold text-content">{step?.state?.submitter?.userName}</span>
            </div>

            <span className="font-mono">{step.state?.submittedAt?.toLocaleString()}</span>
        </div>}
        {step?.state?.review?.reviewedAt && <div className="flex justify-between">
            <div className="flex items-start jusitfy-center">
                <span className="bg-reviewer-subtle text-reviewer-content rounded-control px-2 py-1 mr-2 text-sm font-bold">Reviewer</span>
                <div>
                    <div className="font-semibold text-content">{step?.state?.review?.reviewer?.userName}</div>
                    <div className="mt-1">{step.state?.review?.approved ?
                        <span className="font-mono text-sm bg-positive-fill text-positive-fill-on px-2 rounded-full py-1">Approved</span> :
                        <span className="font-mono text-sm bg-danger-fill text-danger-fill-on px-2 rounded-full py-1">Rejected</span>}
                    </div>
                </div>
            </div>

            <span className="font-mono">{step.state?.review?.reviewedAt?.toLocaleString()}</span>

        </div>}
        {[...step.inputs.values()].map(p => <Item prompt={p}/>)}
    </>
}

const Item = observer(({prompt}: {prompt: Input}) => {
    return <div>
        {prompt.key}
        <div className="ml-2">

        </div>
    </div>
})
