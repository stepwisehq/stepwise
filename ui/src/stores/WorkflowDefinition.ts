import { ExecutionDto } from "@/client"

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
    Status?: StateStatus,
    Next?: string,
    End: boolean
}

export class Task implements IState {
    Type = StateType.Task
    Status?: StateStatus
    End = false
}

export class Workflow {
    StartAt!: string
    States: Map<string, State> = new Map<string, State>()
    Ref?: {
        Id: string
        Revision: number
    }

    static FromDefinitionSpec(spec: IWorkflowDefinition) {
        var wf = new Workflow
        // wf.Ref = {
        //     Id = spec.i
        // }
        wf.StartAt = spec.StartAt

        for (const [k, v] of Object.entries(spec.States)) {
            const state = State.FromDefinitionSpec(k, v)
            wf.States.set(k, state)
        }

        for (const [k, v] of Object.entries(spec.States)) {
            const state = wf.States.get(k)
            if (!state) throw new Error(`State ${k} not found.`)
            if (!v.Next) continue
            const next = wf.States.get(v.Next)
            if (!next) throw new Error(`Unable to find next state ${v.Next}`)
            state.Next = next
        }

        return wf
    }

    updateFromExecutionDto(dto: ExecutionDto) {
        for (const [k, v] of Object.entries(dto.states!)) {
            const state = this.States.get(k)
            if (!state) continue
            state.Status = v.status as StateStatus
        }

    }
}

export class State {
    Type!: StateType
    Status?: StateStatus
    Name!: string
    Next!: State
    End: boolean = false

    static FromDefinitionSpec(name: string, spec: IState) {
        const state = new State
        state.Type = spec.Type
        state.Name = name
        state.Status = spec.Status
        state.End = spec.End

        return state
    }

}

export enum PromptType {
    Confirm = "Confirm",
    Bool = "Bool",
    Text = "Text"
}

export class Prompt {
    Type!: PromptType
}
