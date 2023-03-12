import { makeAutoObservable } from "mobx"

export class OrgCtx {
    orgId?: number

    constructor() {
        makeAutoObservable(this)
    }
}