import { makeAutoObservable } from "mobx"

export class OrgCtx {
    orgId?: number
    name?: string

    constructor() {
        makeAutoObservable(this)
    }
}