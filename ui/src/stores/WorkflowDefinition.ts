import { ExecutionDto, WorkflowDto } from "@/client"
import { makeAutoObservable } from "mobx"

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
    Comment?: string,
    Status?: StateStatus,
    Next?: string,
    End: boolean
    Prompts: { [key: string]: IPrompt }
}

export class Task implements IState {
    Type = StateType.Task
    Status?: StateStatus
    End = false
    Prompts = {}
}

export class Workflow {
    name!: string
    orgId!: number
    startAt!: string
    states: Map<string, State> = new Map<string, State>()
    ref?: {
        id: string
        revision: number
    }

    selectedState?: State

    constructor() {
        makeAutoObservable(this)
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
        wf.startAt = spec.StartAt

        for (const [k, v] of Object.entries(spec.States)) {
            const state = State.FromDefinitionSpec(k, v)
            wf.states.set(k, state)
        }

        for (const [k, v] of Object.entries(spec.States)) {
            const state = wf.states.get(k)
            if (!state) throw new Error(`State ${k} not found.`)
            if (!v.Next) continue
            const next = wf.states.get(v.Next)
            if (!next) throw new Error(`Unable to find next state ${v.Next}`)
            state.next = next
        }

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
        const state = new State(name, {End: true, Comment: "Do some stuff."})
        this.states.set(name, state)
        end.addNext(state)
    }

    updateFromExecutionDto(dto: ExecutionDto) {
        for (const [k, v] of Object.entries(dto.states!)) {
            const state = this.states.get(k)
            if (!state) continue
            state.status = v.status as StateStatus
        }

    }

    toDefinition() {
        const def: IWorkflowDefinition = {
            StartAt: this.startAt,
            States: {}
        }

        this.states.forEach(s => {
            def.States[s.name] = s.toDefinition()
        })

        return def
    }
}

export class State {
    type: StateType = StateType.Prompt
    status?: StateStatus
    name!: string
    comment?: string
    next?: State
    end: boolean = false
    prompts: Map<string, Prompt> = new Map<string, Prompt>()

    constructor(name: string, spec?: Partial<IState>) {
        makeAutoObservable(this)
        this.name = name
        if (spec) this.updateFromSpec(spec)
    }

    updateFromSpec(spec: Partial<IState>) {
        spec.Type && (this.type = spec.Type)
        spec.Status && (this.status = spec.Status)
        spec.Comment && (this.comment = spec.Comment)
        spec.End !== undefined && (this.end = spec.End)

        if (!spec.Prompts) return
        for (const [k, v] of Object.entries(spec.Prompts)) {
            const prompt = Prompt.FromDefinitionSpec(k, v)
            this.prompts.set(k, prompt)
        }
    }

    static FromDefinitionSpec(name: string, spec: IState) {
        const state = new State(name)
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
            Comment: this.comment,
            End: this.end,
            Prompts: prompts
        }

        if (this.next) def.Next = this.next.name
        return def
    }

    addNext(next: State) {
        this.end = false
        this.next = next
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
