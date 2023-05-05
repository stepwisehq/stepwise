import { ExecutionDto, WorkflowDto } from "@/client"
import { makeAutoObservable, toJS } from "mobx"
import { v4 as uuidv4 } from 'uuid'

export interface IWorkflowDefinition {
    StartAt: string,
    States: { [key: string]: IState }
}

export enum StateType {
    Prompt = "Prompt",
    Pass = "Pass",
    Task = "Task"
}

export enum StateStatus {
    Pending = "Pending",
    Running = "Running",
    Succeeded = "Succeeded"
}

export interface IState {
    Type: StateType,
    Id?: string,
    Comment?: string,
    Status?: StateStatus,
    Next?: string,
    End: boolean
    Prompts?: { [key: string]: IPrompt }
}

export class Task implements IState {
    Type = StateType.Task
    Id = uuidv4()
    Status?: StateStatus
    End = false
    Prompts = {}
}

export class Workflow {
    name!: string
    orgId!: number
    startAt!: State
    states: Map<string, State> = new Map<string, State>()
    statesById = new Map<string, State>()
    ref?: {
        id: string
        revision: number
    }
    executionId?: number

    startedAt?: Date
    finishedAt?: Date

    selectedState?: State

    constructor() {
        makeAutoObservable(this)
    }

    get stateList() {
        const list = Array.from(this.states.values())
        let curState = list.find(s => !s.previous)
        const orderedStates: State[] = [curState!]
        while (curState = curState?.next) {
            orderedStates.push(curState)
        }
        return orderedStates
    }

    static FromWorkflowDto(dto: WorkflowDto) {

        var spec = JSON.parse(dto.definition) as IWorkflowDefinition

        var wf = new Workflow
        wf.name = dto.name
        wf.orgId = dto.orgId
        wf.ref = {
            id: dto.id,
            revision: dto.revision
        }

        for (const [k, v] of Object.entries(spec.States)) {
            const state = State.FromDefinitionSpec(wf, k, v)
            wf.states.set(k, state)
            wf.statesById.set(state.id, state)
        }

        for (const [k, v] of Object.entries(spec.States)) {
            const state = wf.states.get(k)
            if (!state) throw new Error(`State ${k} not found.`)
            if (!v.Next) continue
            const next = wf.states.get(v.Next)
            if (!next) throw new Error(`Unable to find next state ${v.Next}`)
            state.next = next
            next.previous = state
        }

        wf.startAt = wf.states.get(spec.StartAt)!

        return wf
    }

    toWorkflowDto(): WorkflowDto {
        return {
            id: this.ref!.id,
            orgId: this.orgId,
            revision: this.ref!.revision,
            name: this.name,
            definition: JSON.stringify(this.toDefinition())
        }
    }

    addState(name?: string) {
        name = name || `Step ${this.states.size + 1}`
        const end = Array.from(this.states.values()).find(s => s.end)
        if (!end) throw new Error("Unable to locate end state.")
        const state = new State(this, name, {
            End: true,
            Comment: "Do some stuff.",
            Prompts: {Approve: {Type: PromptType.Approval}}}
        )
        this.states.set(name, state)
        this.statesById.set(state.id, state)
        end.addNext(state)
    }

    updateFromExecutionDto(dto: ExecutionDto) {
        this.executionId = dto.id
        this.startedAt = dto.startedAt
        this.finishedAt = dto.finishedAt
        for (const [k, v] of Object.entries(dto.states!)) {
            console.log(k, v)
            const state = this.states.get(k)
            console.log(state)
            if (!state) continue
            state.status = v.status as StateStatus
            state.startedAt = v.startedAt
            state.finishedAt = v.finishedAt
        }

    }

    toDefinition() {
        const def: IWorkflowDefinition = {
            StartAt: this.startAt.name,
            States: {}
        }

        this.states.forEach(s => {
            def.States[s.name] = s.toDefinition()
        })

        return def
    }

    insertAfter(state: State, next: State) {
        state.addNext(next)
        if (!state.previous) this.startAt = state
    }
}

export class State {
    type: StateType = StateType.Prompt
    id: string = uuidv4()
    status?: StateStatus
    name!: string
    comment?: string
    previous?: State
    next?: State
    end: boolean = false
    prompts: Map<string, Prompt> = new Map<string, Prompt>()

    startedAt?: Date
    finishedAt?: Date

    private workflow: Workflow

    constructor(workflow: Workflow, name: string, spec?: Partial<IState>) {
        makeAutoObservable(this)
        this.workflow = workflow
        this.name = name
        if (spec) this.updateFromSpec(spec)
    }

    updateFromSpec(spec: Partial<IState>) {
        spec.Type && (this.type = spec.Type)
        spec.Status && (this.status = spec.Status)
        spec.Comment && (this.comment = spec.Comment)
        spec.End !== undefined && (this.end = spec.End)
        spec.Id && (this.id = spec.Id) || (this.id = uuidv4())

        if (!spec.Prompts) return
        for (const [k, v] of Object.entries(spec.Prompts)) {
            const prompt = Prompt.FromDefinitionSpec(k, v)
            this.prompts.set(k, prompt)
        }
    }

    static FromDefinitionSpec(workflow: Workflow, name: string, spec: IState) {
        const state = new State(workflow, name)
        state.updateFromSpec(spec)
        return state
    }

    toDefinition() {
        const prompts: {[key: string]: IPrompt} = {}

        for (const [k, v] of this.prompts.entries()) {
            prompts[k] = v.toDefinition()
        }

        const def: IState = {
            Type: this.type,
            Id: this.id,
            Comment: this.comment,
            End: this.end,
            Prompts: prompts
        }

        if (this.next) def.Next = this.next.name
        return def
    }

    addNextId(id: string) {
        const next = this.workflow.statesById.get(id)
        if (!next) return
        this.addNext(next)
    }

    /** Remove state from graph and close the hole */
    unlink() {
        this.next && (this.next.previous = this.previous)
        this.previous && (this.previous.next = this.next)

        this.next = this.previous = undefined
    }

    addNext(next: State) {
        if (this === next) return
        this.end = false

        next.unlink()

        next.next = this.next
        this.next && (this.next.previous = next)
        this.next = next
        next.previous = this
    }
}

export enum PromptType {
    Confirm = "Confirm",
    Bool = "Bool",
    Text = "Text",
    Approval = "Approval"
}

export interface IPrompt {
    Type: PromptType,
    Comment?: string
}

export class Prompt {
    type: PromptType = PromptType.Approval
    name!: string
    comment?: string

    constructor(name: string, spec?: Partial<IPrompt>) {
        makeAutoObservable(this)
        this.name = name
        if (spec) this.updateFromSpec(spec)
    }

    updateFromSpec(spec: Partial<IPrompt>) {
        spec.Type && (this.type = spec.Type)
        spec.Comment && (this.comment = spec.Comment)
    }

    static FromDefinitionSpec(name: string, spec: IPrompt) {
        const prompt = new Prompt(name)
        prompt.updateFromSpec(spec)
        return prompt
    }

    toDefinition(): IPrompt {
        return {
            Type: this.type,
            Comment: this.comment
        }
    }
}
