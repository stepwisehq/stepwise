import { StepWise } from "@/client"
import { makeAutoObservable } from "mobx"


export class DocStore {

    constructor(readonly sw: StepWise) {
        makeAutoObservable(this)
    }

    async publish(doc: IDoc) {
        await this.sw.docPublish(doc.id, doc.orgId)
    }
}

export type DocRef = {
    id: string
    version: number
}

export interface IDoc {
    id: string
    orgId: number
    version: number
    content?: string
}

export class Doc implements IDoc {
    id!: string
    orgId!: number
    version = 0
    content!: string

    constructor(readonly store: DocStore, spec: IDoc) {
        makeAutoObservable(this)

        this.fromSpec(spec)
    }

    fromSpec(spec: IDoc) {
        Object.assign(this, spec)
    }
}