import { makeAutoObservable } from "mobx"
import { AuthLoginEvt, AuthStore, User } from "./AuthStore";
import { Org, OrgStore } from "./OrgStore";

export class OrgCtx {
    orgId?: number
    org?: Org

    name?: string

    private readonly _orgs: OrgStore

    constructor(
        auth: AuthStore,
        orgs: OrgStore
    ) {
        makeAutoObservable(this)
        this._orgs = orgs
        if (auth.user)
            this.orgId = auth.user.orgId

        auth.onDidLogin(this.handleAuthLogin.bind(this))
    }

    handleAuthLogin(evt: AuthLoginEvt) {
        this.orgId = evt.detail.orgId
        this._orgs.load(this.orgId).then(org => this.org = org)
    }
}
