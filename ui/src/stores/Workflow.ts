import { StepWise, WorkflowDto, WorkflowRef } from "@/client"
import { makeAutoObservable, toJS } from "mobx"
import { Workflow } from "./WorkflowDefinition"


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

    constructor(readonly sw: StepWise) {
        makeAutoObservable(this)
    }

    async save(workflow: Workflow) {
        const dto = workflow.toWorkflowDto()
        await this.sw.workflowUpdate(1, dto.id, dto)
    }

    add(workflow: Workflow) {
        const key = this.refToKey(workflow.ref!)
        if (this.workflowsByRef.has(key)) return
        this.workflowsByRef.set(this.refToKey(workflow.ref!), workflow)
    }

    async load(org: number, id: string, revision?: number) {
        const workflowDto = await this.sw.workflowGet(org, id)

        const workflow = Workflow.FromWorkflowDto(workflowDto)
        console.log("Workflow", toJS(workflow))
        this.add(workflow)
    }

    refToKey(ref: WorkflowRef) {
        return `${ref.id}-${ref.revision}`
    }
}


// export class Workflow {
//     id!: number
//     name!: string
//     steps: WorkflowStep[] = []
//     stepsById: Map<number, WorkflowStep> = new Map

//     selectedStep?: WorkflowStep

//     constructor(readonly store: WorkflowStore, readonly spec: IWorkflow) {
//         makeAutoObservable(this)

//         this.fromSpec(spec)
//     }

//     fromSpec(spec: IWorkflow) {
//         this.id = spec.id
//         this.name = spec.name

//         spec.steps.forEach(s => {
//             const step = new WorkflowStep(this, s)
//             this.steps.push(step)
//             this.stepsById.set(step.id, step)
//         })
//     }

//     setSelectedStep(step: WorkflowStep) {
//         this.selectedStep = step
//     }
// }


// export class WorkflowStep {
//     id!: number
//     name!: string

//     constructor(readonly workflow: Workflow, readonly spec: IWorkflowStep) {
//         makeAutoObservable(this)

//         this.fromSpec(spec)
//     }

//     fromSpec(spec: IWorkflowStep) {
//         this.id = spec.id
//         this.name = spec.name!
//     }

//     setSelected() {
//         console.log('Set selected')
//         this.workflow.setSelectedStep(this)
//     }
// }