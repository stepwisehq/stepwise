import { makeAutoObservable } from "mobx"
import { StepWiseClient } from "@/client"

export class ExecutionStore {
    executions: Execution[] = []
    byId: Record<number, Execution> = {}

    constructor(readonly sw: StepWiseClient) {
        makeAutoObservable(this)
    }
}

export class Execution {
    constructor() {
        makeAutoObservable(this)
    }
}