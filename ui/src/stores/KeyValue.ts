import { ErrorDto, KeyValueType, KnownKeyValueType, StepWiseClient } from "@/client"
import { action, observable, runInAction } from "mobx"
import { createUseStore } from "./util"
import { RestError } from "@azure/core-rest-pipeline"


interface ISecretSpec {
    type: KnownKeyValueType
    name: string
    value?: string
    keyId?: string
}


export class KeyValueStore {
    @observable accessor keyValues: Array<KeyValue> = []

    constructor(readonly sw: StepWiseClient) {}

    get variables() {
        return this.keyValues.filter(s => s.type == KnownKeyValueType.Variable)
    }

    get secrets() {
        return this.keyValues.filter(s => s.type == KnownKeyValueType.Secret)
    }

    async list() {
        const remoteSecrets = await this.sw.keyValueList()
        const secrets = remoteSecrets.map(s => new KeyValue(s))
        this.add(...secrets)
    }

    @action
    add(...secrets: KeyValue[]) {
        for (const secret of secrets) {
            if (!this.keyValues.find(s => s.key == secret.key)) this.keyValues.push(secret)
        }
    }

    @action
    remove(secret: ISecretSpec) {
        const found = this.keyValues.find(s => s.name == secret.name)
        if (found) this.keyValues.splice(this.keyValues.indexOf(found), 1)
    }

    async delete(kv: {name: string, type: KnownKeyValueType}) {
        await this.sw.keyValueDelete({name: kv.name, type: kv.type})
        this.remove(kv)
    }

    async create(name: string, value: string, type: KnownKeyValueType) {
        try {
            await this.sw.keyValueCreate({
                type,
                name,
                value
            })
            const secret = new KeyValue({name, value, type})
            this.add(secret)
        } catch(e) {
            const ex = e as RestError
            throw ex.details as ErrorDto
        }
    }
}
export const [KeyValueCtx, useKeyValueStore] = createUseStore(KeyValueStore)

export class KeyValue {
    type: KnownKeyValueType
    name: string
    value?: string
    keyId?: string

    key: string

    constructor(spec: ISecretSpec) {
        this.type = spec.type
        this.name = spec.name
        this.value = spec.value
        this.keyId = spec.keyId
        this.key = `${this.name}-${this.type}`
    }
}