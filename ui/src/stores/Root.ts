import { StepWise } from "../client/stepWise.js";
import { RunbookStore } from "./Runbook.js";


export class RootStore {
    runbooks: RunbookStore

    constructor(readonly sw: StepWise) {
        this.runbooks = new RunbookStore(this.sw)
    }
}