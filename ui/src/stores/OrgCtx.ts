import { makeAutoObservable } from "mobx"
import { AuthLoginEvt, AuthStore, User } from "./AuthStore";

export class OrgCtx {
    orgId?: number
    name?: string

    constructor(auth: AuthStore) {
        makeAutoObservable(this)

        if (auth.user)
            this.orgId = auth.user.orgId

        auth.onDidLogin(this.handleAuthLogin.bind(this))
    }

    handleAuthLogin(evt: AuthLoginEvt) {
        this.orgId = evt.detail.orgId
    }
}
