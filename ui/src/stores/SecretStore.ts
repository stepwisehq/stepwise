import { StepWiseClient } from "@/client"
import { action, observable } from "mobx"
import { createUseStore } from "./util"


interface ISecretSpec {
    name: string
    value?: string
}


export class SecretStore {
    @observable accessor secrets: Array<Secret> = []

    constructor(readonly sw: StepWiseClient) {}

    async list() {
        const remoteSecrets = await this.sw.secretListInOrg()
        const secrets = remoteSecrets.map(s => new Secret(s))
        this.add(...secrets)
    }

    @action add(...secrets: Secret[]) {
        for (const secret of secrets) {
            if (!this.secrets.find(s => s.name = secret.name)) this.secrets.push(secret)
        }
    }

    @action remove(secret: ISecretSpec) {
        const found = this.secrets.find(s => s.name == secret.name)
        if (found) this.secrets.splice(this.secrets.indexOf(found), 1)
    }

    async delete(secret: Secret) {
        await this.sw.secretDeleteInOrg(secret.name)
        this.remove(secret)
    }

    async create(name: string, value: string) {
        await this.sw.secretCreateInOrg({
            name: name,
            value: value
        })
    }

}
export const [SecretCtx, useSecretStore] = createUseStore(SecretStore)

export class Secret {
    name: string
    value?: string

    constructor(spec: ISecretSpec) {
        this.name = spec.name
        this.value = spec.value
    }
}