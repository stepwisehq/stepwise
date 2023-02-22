import { StepWise } from "@/client"
import { makeAutoObservable } from "mobx"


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

    constructor(readonly sw: StepWise) {
        makeAutoObservable(this)

        this.workflows.push(new Workflow(this, Sample))
    }
}


export class Workflow {
    id!: number
    name!: string
    steps: WorkflowStep[] = []
    stepsById: Map<number, WorkflowStep> = new Map

    selectedStep?: WorkflowStep

    constructor(readonly store: WorkflowStore, readonly spec: IWorkflow) {
        makeAutoObservable(this)

        this.fromSpec(spec)
    }

    fromSpec(spec: IWorkflow) {
        this.id = spec.id
        this.name = spec.name

        spec.steps.forEach(s => {
            const step = new WorkflowStep(this, s)
            this.steps.push(step)
            this.stepsById.set(step.id, step)
        })
    }

    setSelectedStep(step: WorkflowStep) {
        this.selectedStep = step
    }
}


export class WorkflowStep {
    id!: number
    name!: string

    constructor(readonly workflow: Workflow, readonly spec: IWorkflowStep) {
        makeAutoObservable(this)

        this.fromSpec(spec)
    }

    fromSpec(spec: IWorkflowStep) {
        this.id = spec.id
        this.name = spec.name!
    }

    setSelected() {
        console.log('Set selected')
        this.workflow.setSelectedStep(this)
    }
}