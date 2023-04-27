import { makeAutoObservable, observable } from "mobx"

import { StepWise } from "../client/stepWise.js"
import { IDoc } from "./DocStore.js"
import { WorkflowRef } from "@/client/index.js"


export class RunbookStore {
    runbooks: Runbook[] = []

    runbooksById: Map<number, Runbook> = new Map

    selectedRunbook?: Runbook

    constructor(readonly sw: StepWise) {
        makeAutoObservable(this)
    }

    async create(org: number, workspace: number, name: string) {
        const runbook = await this.sw.runbookCreate(org, workspace, {
            name
        })

        this.add(runbook)
    }

    add(...runbooks: IRunbook[]) {
        runbooks.forEach(r => {
            if (this.runbooksById.has(r.id)) return

            const runbook = new Runbook(this, r)
            this.runbooksById.set(r.id, runbook)
            this.runbooks.push(runbook)
        })
    }

    setSelected(runbook: Runbook) {
        this.selectedRunbook = runbook
    }

    async load(org: number) {
        const runbooks = await this.sw.runbookListByOrg(org)
        this.add(...runbooks)
    }

    async loadById(id: number) {
        const runbookDto = await this.sw.runbookGet(id)
        this.add(runbookDto)
        return this.runbooksById.get(runbookDto.id)!
    }
}


export interface IRunbook {
    id: number
    orgId: number
    name?: string
    docId: number
    workflow: WorkflowRef
}

export class Runbook {
    id!: number
    orgId!: number
    name!: string
    docId!: number
    doc!: IDoc
    workflow!: WorkflowRef

    constructor(readonly store: RunbookStore, spec: IRunbook) {
        makeAutoObservable(this)

        this.fromSpec(spec)
    }

    fromSpec(spec: IRunbook) {
        this.id = spec.id
        this.orgId = spec.orgId
        this.name = spec.name!
        this.docId = spec.docId
        this.doc = {id: this.docId, version: 0}
        this.workflow = { id: spec.workflow.id, revision: spec.workflow.revision }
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