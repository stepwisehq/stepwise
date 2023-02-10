import { makeAutoObservable, observable } from "mobx"

import { Stepwise } from "../client/stepwise.js"


export class RunbookStore {
    runbooks: Runbook[] = observable([])

    constructor(readonly sw: Stepwise) {
        makeAutoObservable(this)
    }

    async create(name: string) {
        const runbook = await this.sw.runbookCreate({
            body: {
                name
            }
        })

        this.add(runbook)
    }

    add(...runbooks: IRunbook[]) {
        this.runbooks = runbooks.map(r => new Runbook(this, r))
    }

    async load() {
        const runbooks = await this.sw.runbookList()
        this.add(...runbooks)
    }
}


export interface IRunbook {
    id: number
    name?: string
}

export class Runbook {
    id!: number
    name!: string

    constructor(readonly store: RunbookStore, spec: IRunbook) {
        makeAutoObservable(this)

        this.fromSpec(spec)
    }

    fromSpec(spec: IRunbook) {
        this.id = spec.id
        this.name = spec.name!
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