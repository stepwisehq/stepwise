import { cloneDeep, merge } from 'lodash-es'
import { action, computed, makeAutoObservable, makeObservable, observable, override } from "mobx"
import { v4 as uuidv4 } from "uuid"

import { ExecutionDto, ExecutionAttachmentDto, WorkflowDto, WorkflowRef, ExecutionStepDto } from "@/client"
import { WorkflowChange, WorkflowEvent } from './Workflow'
import { EvtHandler } from '@/util/events'

export interface IWorkflowDefinition {
    startAt: string,
    steps: { [key: string]: IStep }
}

export enum StepType {
    Prompt = "Prompt",
    Pass = "Pass",
    Task = "Task"
}

export enum ExecutionStatus {
    Running = "Running",
    Succeeded = "Succeeded",
    Failed = "Failed",
    TimedOut = "TimedOut",
    Aborted = "Aborted"
}

export enum StepStatus {
    Pending = "Pending",
    Running = "Running",
    Succeeded = "Succeeded"
}

export type IStep = IPromptStep | ITaskStep | IPassStep

export interface IBaseStep {
    key: string,
    name: Nullable<string>,
    id?: string,
    comment?: string,
    status?: StepStatus,
    next?: string,
    end: boolean
    prompts?: { [key: string]: IPrompt }
}

export interface IPassStep extends IBaseStep {
    type: StepType.Pass
}

export interface IPromptStep extends IBaseStep {
    type: StepType.Prompt
}

export interface ITaskStep extends IBaseStep {
    type: StepType.Task
    task: string
    parameters: any
}

export interface WorkflowState {
    executionId: string
    status: ExecutionStatus
    startedAt?: Date
    finishedAt?: Date
    attachments: Array<ExecutionAttachmentDto>
}

export interface StepState {
    stepId: string
    status: StepStatus
    startedAt?: Date
    finishedAt?: Date
    attachments: Array<ExecutionAttachmentDto>
}

export class Workflow {
    name!: string
    orgId!: number
    startAt?: AbstractStep
    steps: Map<string, AbstractStep> = new Map<string, AbstractStep>()
    stepsById = new Map<string, AbstractStep>()
    ref!: WorkflowRef

    attachments: Array<ExecutionAttachmentDto> = []

    selectedStep?: AbstractStep

    state?: WorkflowState

    private eventTarget: WorkflowEventTarget = new WorkflowEventTarget

    constructor() {
        makeAutoObservable(this)
    }

    onDidChange(handler: EvtHandler<WorkflowChangedEvt>) {
        this.eventTarget.addEventListener(WorkflowEvent.Changed, handler)
        return () => this.eventTarget.removeEventListener(WorkflowEvent.Changed, handler)
    }

    get stepList() {
        let curStep: AbstractStep | undefined = this.startAt
        if (!curStep) return []
        const orderedSteps: AbstractStep[] = [curStep!]
        while (curStep = curStep?.next) {
            orderedSteps.push(curStep)
        }
        return orderedSteps
    }

    static FromWorkflowDto(dto: WorkflowDto) {
        var spec = JSON.parse(dto.definition) as IWorkflowDefinition
        return Workflow.FromDefinition(dto.name, dto.orgId, dto.ref,spec)
    }

    static FromDefinition(name: string, orgId: number, ref: WorkflowRef, spec: IWorkflowDefinition) {
        var wf = new Workflow
        wf.name = name
        wf.orgId = orgId
        wf.ref = ref

        for (const [k, v] of Object.entries(spec.steps)) {
            const step = AbstractStep.FromSpec(k, v, wf)
            wf.steps.set(k, step)
            wf.stepsById.set(step.id, step)
        }

        for (const [k, v] of Object.entries(spec.steps)) {
            const step = wf.steps.get(k)
            if (!step) throw new Error(`Step ${k} not found.`)
            if (!v.next) continue
            const next = wf.steps.get(v.next)
            if (!next) throw new Error(`Unable to find next step ${v.next}`)
            step.next = next
            next.previous = step
        }

        wf.startAt = wf.steps.get(spec.startAt)!

        return wf
    }

    updateFromDefinition(spec: IWorkflowDefinition) {
        // Remove deleted steps
        for (const step of this.stepList) {
            if (! (step.key in spec.steps)) {
                this._removeStep(step)
                this.steps.delete(step.key)
                this.stepsById.delete(step.id)
            }
        }

        // Update and add new steps
        for (const [k, v] of Object.entries(spec.steps)) {
            if (this.steps.has(k)) {
                this.steps.get(k)?.updateFromSpec(v)
            } else {
                const step = AbstractStep.FromSpec(k, v, this)
                this.steps.set(k, step)
                this.stepsById.set(step.id, step)
            }
        }

        // for (const [key, step] of this.steps) {}

        for (const [k, v] of Object.entries(spec.steps)) {
            const step = this.steps.get(k)
            if (!step) throw new Error(`Step ${k} not found.`)
            if (!v.next) { step.next = undefined; continue }
            const next = this.steps.get(v.next)
            if (!next) throw new Error(`Unable to find next step ${v.next}`)
            step.next = next
            next.previous = step
        }

        this.startAt = this.steps.get(spec.startAt)!
        this.validate()
    }

    is(ref: WorkflowRef) {
        return this.ref.id === ref.id && this.ref.revision === ref.revision
    }

    toWorkflowDto(): WorkflowDto {
        return {
            ref: this.ref!,
            orgId: this.orgId,
            name: this.name,
            definition: JSON.stringify(this.toDefinition())
        }
    }

    clear() {
        this.stepList.forEach(s => this._removeStep(s))
    }

    createStep(key?: string) {
        key = key || `Step ${this.steps.size + 1}`
        const end = Array.from(this.steps.values()).find(s => s.end)
        if (!end) throw new Error("Unable to locate end step.")

        const step = AbstractStep.FromSpec(key, {
            type: StepType.Prompt,
            key,
            name: null,
            end: true,
            prompts: {ack: {type: PromptType.Ack, key: 'ack'}}
        },
        this
        )
        this.steps.set(key, step)
        this.stepsById.set(step.id, step)
        end.addNext(step)
        this.validate()
    }

    removeStep(step: AbstractStep) {
        // if (step === this.startAt) throw new Error("Cannot remove start step.")
        this._removeStep(step)
        this.validate()
    }

    private _removeStep(step: AbstractStep) {
        step.unlink()
        this.steps.delete(step.key)
        this.stepsById.delete(step.id)
        if (this.selectedStep == step) this.selectedStep = undefined
        if (this.steps.size == 0) this.startAt = undefined
    }

    updateFromExecutionDto(dto: ExecutionDto) {
        this.state = {
            executionId: dto.id,
            status: dto.status as ExecutionStatus,
            startedAt: dto.startedAt,
            finishedAt: dto.finishedAt,
            attachments: []
        }

        for (const [k, v] of Object.entries(dto.steps!)) {
            const step = this.steps.get(k)
            if (!step) continue
            step.id = v.id
            step.status = v.status as StepStatus
            step.startedAt = v.startedAt
            step.finishedAt = v.finishedAt
            step.state = {
                stepId: v.id,
                status: v.status as StepStatus,
                startedAt: v.startedAt,
                finishedAt: v.finishedAt,
                attachments: []
            }
        }
        this.selectedStep = this.stepList.find(s => s.status === StepStatus.Running)
    }

    toDefinition() {
        const def: IWorkflowDefinition = {
            startAt: this.startAt!.key,
            steps: {}
        }

        this.steps.forEach(s => {
            def.steps[s.key] = s.toDefinition()
        })

        return def
    }

    insertAfter(step: AbstractStep, next: AbstractStep) {
        step.addNext(next)
        if (!step.previous) this.startAt = step
        this.validate()
    }

    replaceStep(step: AbstractStep, newStep: AbstractStep) {
        console.log("replace")
        step.replace(newStep)
        this.removeStep(step)
        if (!newStep.previous) this.startAt = newStep
        this.steps.set(newStep.key, newStep)
        this.stepsById.set(newStep.id, newStep)
        if (this.selectedStep === step) this.selectedStep = newStep
        this.validate()
        this.eventTarget.dispatchEvent(new CustomEvent(WorkflowEvent.Changed, {detail: {
            workflow: this,
            steps: [newStep]
        }}))
    }

    updateStep(step: AbstractStep, newStep: AbstractStep) {
        const key = step.key
        step.key = newStep.key
        step.updateFromSpec(newStep.toDefinition())
        if (key !== newStep.key) {
            this.steps.delete(key)
            this.steps.set(step.key, step)
        }
        this.validate()
    }

    updateStepType(step: AbstractStep, type: StepType) {
        const spec = step.toDefinition()
        spec.type = type
        const newStep = AbstractStep.FromSpec(step.key, spec, this)
        this.validate()
        return newStep
    }

    private validate() {
        const endSteps = [...this.steps.values()].filter(s => s.end)
        if (endSteps.length > 1) {
            console.error("Multiple end steps", endSteps)
            throw new Error(`Only one end step allowed: [${endSteps}]`)
        }
    }
}

export type Step = PromptStep | TaskStep

export abstract class AbstractStep {
    abstract type: StepType
    id: string = uuidv4()
    key!: string
    status?: StepStatus
    name: Nullable<string> = null
    comment?: string
    previous?: AbstractStep
    next?: AbstractStep

    attachments: Array<ExecutionAttachmentDto> = []

    startedAt?: Date
    finishedAt?: Date

    workflow?: Workflow

    state?: StepState

    get displayName() {
        return this.name || this.key
    }

    get end() {
        return ! !!this.next
    }

    constructor(key: string, spec?: Partial<IStep>, workflow?: Workflow) {
        makeObservable(this, {
            id: observable,
            key: observable,
            status: observable,
            name: observable,
            comment: observable,
            previous: observable,
            next: observable,
            startedAt: observable,
            finishedAt: observable,
            end: computed,
            updateFromSpec: action,
            addNextId: action,
            unlink: action,
            addNext: action,
        })
        this.workflow = workflow
        this.key = key
    }

    updateFromSpec(spec: Partial<IStep>) {
        spec.type && (this.type = spec.type)
        spec.name !== undefined && (this.name = spec.name)
        spec.status && (this.status = spec.status)
        spec.comment && (this.comment = spec.comment)
        // spec.End !== undefined && (this.end = spec.End)
        spec.id && (this.id = spec.id) || (this.id = uuidv4())
    }

    updateFromExecutionDto(dto: ExecutionStepDto) {

    }

    static FromSpec(key: string, spec: IStep, workflow?: Workflow): Step {
        switch (spec.type) {
        case StepType.Prompt:
            return new PromptStep(key, spec, workflow)
        case StepType.Task:
            return new TaskStep(key, spec, workflow)
        default:
            throw new Error(`Unknown step type ${spec.type}`)
        }
    }

    addAttachment(attachment: ExecutionAttachmentDto) {
        if (!this.attachments.find(a => a.id === attachment.id))
            this.attachments.push(attachment)
    }

    toType(type: StepType): Step {
        const spec = this.toDefinition()
        spec.type = type
        return AbstractStep.FromSpec(this.key, spec, this.workflow)
    }

    abstract toDefinition(): IStep

    protected baseDefinition(): IBaseStep {
        const def: IBaseStep = {
            key: this.key,
            name: this.name,
            id: this.id,
            comment: this.comment,
            end: this.end,
        }

        if (this.next) def.next = this.next.key
        return def
    }

    addNextId(id: string) {
        if (!this.workflow) throw new Error("addNextId requires Step to be attached to workflow")
        const next = this.workflow.stepsById.get(id)
        if (!next) return
        this.addNext(next)
    }

    /** Replace this step in the graph */
    replace(step: AbstractStep) {
        this.addNext(step)
        this.unlink()
    }

    /** Remove step from graph and close the hole */
    unlink() {
        this.next && (this.next.previous = this.previous)
        this.previous && (this.previous.next = this.next)

        this.next = this.previous = undefined
    }

    addNext(next: AbstractStep) {
        if (this === next) return

        next.unlink()

        next.next = this.next
        this.next && (this.next.previous = next)
        this.next = next
        next.previous = this
    }


}

export enum PromptStepFlavor {
    Ack = "Ack",
    Approval = "Approval",
    Multi = "Multi",
}

export class PromptStep extends AbstractStep {
    type = StepType.Prompt
    prompts: Map<string, Prompt> = new Map<string, Prompt>()

    get flavor() {
        if (this.prompts.size > 1)
            return PromptStepFlavor.Multi

        const singlePromptType = Array.from(this.prompts.values())[0].type

        switch (singlePromptType) {
        case PromptType.Ack:
            return PromptStepFlavor.Ack
        case PromptType.Approval:
            return PromptStepFlavor.Approval
        default:
            throw new Error("Unknown prompt step flavor!")
        }
    }

    constructor(key: string, spec?: IPromptStep, workflow?: Workflow) {
        super(key, spec, workflow)
        makeObservable(this, {
            type: observable,
            prompts: observable,
        })
        if (spec) this.updateFromSpec(spec)
    }

    addPrompt(key: string, spec: IPrompt) {
        const prompt = Prompt.FromDefinitionSpec(key, spec)
        this.prompts.set(key, prompt)
    }

    updateFromSpec(spec: Partial<IPromptStep>) {
        super.updateFromSpec(spec)
        if (!spec.prompts) return
        for (const [k, v] of Object.entries(spec.prompts)) {
            this.addPrompt(k, v)
        }
    }

    toDefinition(): IPromptStep {
        const def = this.baseDefinition()

        const prompts: {[key: string]: IPrompt} = {}
        for (const [k, v] of this.prompts.entries())
            prompts[k] = v.toDefinition()
        def.prompts = prompts

        return {type: StepType.Prompt, ...def}
    }
}

export class TaskStep extends AbstractStep {
    type = StepType.Task
    task: string = "HttpReq"
    parameters: any = {}

    constructor(key: string, spec?: ITaskStep, workflow?: Workflow) {
        super(key, spec, workflow)
        makeObservable(this, {
            type: observable,
            task: observable,
            parameters: observable,
            updateFromSpec: override,
        })
        if (spec) this.updateFromSpec(spec)
    }

    updateFromSpec(spec: Partial<ITaskStep>) {
        super.updateFromSpec(spec)
        if (spec.parameters)
            merge(this.parameters = spec.parameters)
        else
            Object.keys(this.parameters).forEach(key => delete this.parameters[key])
    }

    toDefinition(): ITaskStep {
        const def = super.baseDefinition()
        return {type: StepType.Task, task: this.task, parameters: cloneDeep(this.parameters), ...def}
    }
}

export enum PromptType {
    Approval = "Approval",
    Ack = "Ack",
    Boolean = "Boolean",
    Text = "Text",
    
}

export interface IPrompt {
    key: string,
    type: PromptType,
    comment?: string
}

export class Prompt {
    type: PromptType = PromptType.Approval
    key!: string
    name?: string
    comment?: string


    constructor(key: string, spec?: Partial<IPrompt>) {
        makeObservable(this, {
            name: observable,
            comment: observable,
        })
        this.key = key
        if (spec) this.updateFromSpec(spec)
    }

    updateFromSpec(spec: Partial<IPrompt>) {
        spec.type && (this.type = spec.type)
        spec.comment && (this.comment = spec.comment)
    }

    static FromDefinitionSpec(key: string, spec: IPrompt) {
        switch (spec.type) {
        case PromptType.Ack:
            return new BoolPrompt(key, spec)
        case PromptType.Approval:
            return new Prompt(key, spec)
        default:
            throw new Error(`Unknown prompt type ${spec.type}`)
        }
    }

    toDefinition(): IPrompt {
        return {
            type: this.type,
            key: this.key,
            comment: this.comment
        }
    }
}

export interface IBoolPrompt extends IPrompt {
    default: boolean
}

export class BoolPrompt extends Prompt {
    default!: boolean

    constructor(key: string, spec: Partial<IBoolPrompt>) {
        super(key, spec)
        makeObservable(this, {
            default: observable,
        })
        if (spec) this.updateFromSpec(spec)
    }

    updateFromSpec(spec: Partial<IBoolPrompt>): void {
        super.updateFromSpec(spec)
        this.default = !!spec.default
    }

    toDefinition(): IBoolPrompt {
        const def = super.toDefinition() as IBoolPrompt
        def.default = this.default
        return def
    }
}

export class AckPrompt extends Prompt {
    default!: boolean

    constructor(key: string, spec: Partial<IBoolPrompt>) {
        super(key, spec)
        makeObservable(this, {
            default: observable,
        })
        if (spec) this.updateFromSpec(spec)
    }

    updateFromSpec(spec: Partial<IBoolPrompt>): void {
        super.updateFromSpec(spec)
        this.default = !!spec.default
    }

    toDefinition(): IBoolPrompt {
        const def = super.toDefinition() as IBoolPrompt
        def.default = this.default
        return def
    }
}


export interface WorkflowChangedEvt extends CustomEvent<WorkflowChange> {}


interface WorkflowEventTarget extends EventTarget {
    addEventListener(type: WorkflowEvent.Changed, listener: EvtHandler<WorkflowChangedEvt>, options?: AddEventListenerOptions | boolean): void
    removeEventListener(type: WorkflowEvent.Changed, listener: EvtHandler<WorkflowChangedEvt>, options?: AddEventListenerOptions | boolean): void
}
class WorkflowEventTarget extends EventTarget {}


export interface BulkResponse {
    step: string,
    prompts: Array<Response>
}


export type Response = AckResponse | TextResponse


export interface IResp {
    type: PromptType
    key: string
}

export interface AckResponse extends IResp {
    type: PromptType.Ack
    value: boolean
}

export interface TextResponse extends IResp {
    type: PromptType.Text
    value: string
}
