import { makeAutoObservable } from "mobx"


export class DocStore {

    constructor() {
        makeAutoObservable(this)
    }
}

export interface IDoc {
    id: number
    orgId: number
    version: number
    content?: string
}

export class Doc implements IDoc {
    id!: number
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