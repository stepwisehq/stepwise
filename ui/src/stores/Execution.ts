import { StepWise } from "@/client"
import { makeAutoObservable } from "mobx"


export class ExecutionStore {
    executions: Execution[] = []
    executionsById: Record<number, Execution> = {}

    constructor(readonly sw: StepWise) {
        makeAutoObservable(this)
    }


}

export class Execution {
    constructor() {
        makeAutoObservable(this)
    }
}