import { makeAutoObservable } from "mobx"


export class RunbookStore {

}


export interface IRunbook {
    steps: IStep[]
}

export class Runbook {
    steps: Step[] = []

    constructor(spec: IRunbook) {
        makeAutoObservable(this)

        this.fromSpec(spec)
    }

    fromSpec(spec: IRunbook) {
        spec.steps.forEach(s => {
            this.steps.push(new Step(s))
        })
    }
}


export interface IStep {
    label: string
    description: string
    symbol: string
    selected: boolean
}

export class Step {
    label!: string
    description?: string
    symbol!: string

    selected: boolean = false

    constructor(spec: IStep) {
        makeAutoObservable(this)

        this.fromSpec(spec)
    }

    fromSpec(spec: IStep) {
        Object.assign(this, spec)

    }
}