import { makeAutoObservable } from "mobx"

export class OrgCtx {
    orgId?: number
    name?: string

    constructor() {
        makeAutoObservable(this)

        const swCookie = document.cookie
            .split("; ")
            .find((row) => row.startsWith("stepwise_auth="))
                ?.split("=")[1];

        if (!swCookie) return

        const swAuth = JSON.parse(atob(swCookie!))

        this.orgId = swAuth.org

        console.log(this.orgId)
    }
}