import { StepWise, WorkflowDto, WorkflowRef } from "@/client"
import { makeAutoObservable, toJS } from "mobx"
import { Step, Workflow } from "./WorkflowDefinition"
import { createUseStore } from "./util"
import { TransferProgressEvent } from "@azure/core-rest-pipeline"


export interface IWorkflow {
    id: number
    name: string
    steps: IWorkflowStep[]
}


export interface IWorkflowStep {
    id: number
    name: string
    description?: string
}


const Sample = {
    id: 0,
    name: 'Hello World',
    steps: [
        {
            id: 0,
            name: 'Step One'
        },
        {
            id: 1,
            name: 'Step Two'
        }
    ]
} satisfies IWorkflow


export class WorkflowStore {
    workflows: Workflow[] = []
    workflowsByRef = new Map<string, Workflow>()

    private eventTarget: WorkflowEventTarget = new WorkflowEventTarget

    constructor(readonly sw: StepWise) {
        makeAutoObservable(this)
    }

    async save(workflow: Workflow) {
        const dto = workflow.toWorkflowDto()
        console.log(dto)
        await this.sw.workflowUpdate(workflow.orgId, dto.id, dto)
    }

    async execute(workflow: Workflow) {
        const execution = await this.sw.executionCreate(1, workflow.ref!.id)
        workflow.updateFromExecutionDto(execution)
    }

    add(workflow: Workflow) {
        const key = this.refToKey(workflow.ref!)
        if (this.workflowsByRef.has(key)) return
        this.workflows.push(workflow)
        this.workflowsByRef.set(this.refToKey(workflow.ref!), workflow)
        this.eventTarget.dispatchEvent(new CustomEvent(WorkflowEvent.Loaded, {detail: workflow}))
    }

    async load(org: number, id: string, revision?: number) {
        const workflowDto = await this.sw.workflowGet(org, id)

        const workflow = Workflow.FromWorkflowDto(workflowDto)
        console.log("Workflow", toJS(workflow))
        this.add(workflow)
    }

    async loadExecution(orgId: number, executionId: string) {
        const executionDto = await this.sw.executionGet(orgId, executionId)
        console.log(executionDto, this.workflows)
        const wf = this.workflows.find(wf => wf.ref?.id === executionDto.workflow?.id)
        wf?.updateFromExecutionDto(executionDto)
    }

    /** Update workflow with data from execution. */
    async refresh(wf: Workflow, executionId: string) {
        const executionDto = await this.sw.executionGet(wf.orgId, executionId)
        wf.updateFromExecutionDto(executionDto)
    }

    async response(executionId: string, state: string, prompt: string, value: any) {
        await this.sw.executionResponseCreate(1, executionId, {
            state,
            prompt,
            value
        })
        const executionDto = await this.sw.executionGet(1, executionId)
        console.log(executionDto)
        const workflow = this.workflowsByRef.get(this.refToKey(executionDto.workflow!))
        workflow?.updateFromExecutionDto(executionDto)
    }

    refToKey(ref: WorkflowRef) {
        return `${ref.id}-${ref.revision}`
    }

    onDidChangeMode(fn: WorkflowLoadedEvtHandler): () => void {
        this.eventTarget.addEventListener(WorkflowEvent.Loaded, fn)
        return () => this.eventTarget.removeEventListener(WorkflowEvent.Loaded, fn)
    }

    async createStepAttachment(step: Step, file: File, onProgress: (progress: TransferProgressEvent) => void) {
        if (!step.workflow?.executionId) throw new Error("Unable to create attachment; step is not part of an execution.")

        const attachment = await this.sw.executionStepAttachmentCreate(
            step.workflow.orgId,
            step.workflow.executionId,
            step.id,
            file.type, file.size, {xSwFilename: file.name, data: file, requestOptions: {onUploadProgress: onProgress}})

        step.addAttachment(attachment)
        return attachment
    }
}
export const [WorkflowContext, useWorkflowStore] = createUseStore(WorkflowStore)

export enum WorkflowEvent {
    Loaded = 'Loaded'
}

export interface WorkflowLoadedEvt extends CustomEvent<Workflow> {}

type WorkflowLoadedEvtHandler = (this: any, e: WorkflowLoadedEvt) => void

interface WorkflowEventTarget extends EventTarget {
    addEventListener(type: WorkflowEvent.Loaded, listener: WorkflowLoadedEvtHandler, options?: AddEventListenerOptions | boolean): void
    removeEventListener(type: WorkflowEvent.Loaded, listener: WorkflowLoadedEvtHandler, options?: AddEventListenerOptions | boolean): void
    addEventListener(type: string, callback: EventListenerOrEventListenerObject | null, options?: AddEventListenerOptions | boolean): void
    removeEventListener(type: string, callback: EventListenerOrEventListenerObject | null, options?: AddEventListenerOptions | boolean): void
}
class WorkflowEventTarget extends EventTarget {}