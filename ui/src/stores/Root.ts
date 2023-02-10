import { Stepwise } from "../client/stepwise.js";
import { RunbookStore } from "./Runbook.js";


export class RootStore {
    runbooks: RunbookStore

    constructor(readonly sw: Stepwise) {
        this.runbooks = new RunbookStore(this.sw)
    }
}