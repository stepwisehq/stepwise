import { makeAutoObservable } from "mobx";
import { Runbook, RunbookStore } from "./Runbook";
import { StepWise } from "@/client";


export class AuthStore {
    user?: User

    constructor(readonly sw: StepWise) {
        makeAutoObservable(this)
    }

    async login(userName: string, password: string) {
        const user = await this.sw.authLogin({userName, password})

        if (this.user)
            this.user.fromSpec(user)
        else
            this.user = new User(this, user)
    }

    async logout() {
        return await this.sw.authLogout()
    }
}


export interface IUser {
    userName: string
    orgId: number
}

export class User implements IUser {
    private _store: AuthStore

    userName!: string
    orgId!: number

    constructor(store: AuthStore, spec: IUser) {
        this._store = store
        this.fromSpec(spec)
    }

    fromSpec(spec: IUser) {
        Object.assign(this, spec)
    }

    async logout() {return await this._store.logout()}
}