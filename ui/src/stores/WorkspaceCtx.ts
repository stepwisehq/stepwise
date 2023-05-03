import { makeAutoObservable } from "mobx";
import { Runbook, RunbookStore } from "./Runbook";
import { WorkflowStore } from "./Workflow";


export enum WorkspaceMode {
    Read = "Read",
    Write = "Write",
    Execute = "Execute"
}

export enum WorkspaceEvent {
    ModeChanged = "ModeChanged"
}

export interface ModeChangedEvt extends CustomEvent<WorkspaceMode> {}

type ModeChangedEvtHandler = (this: any, e: ModeChangedEvt) => void


interface WorkspaceEventTarget extends EventTarget {
    addEventListener(type: WorkspaceEvent.ModeChanged, listener: ModeChangedEvtHandler, options?: AddEventListenerOptions | boolean): void
    removeEventListener(type: WorkspaceEvent.ModeChanged, listener: ModeChangedEvtHandler, options?: AddEventListenerOptions | boolean): void
    addEventListener(type: string, callback: EventListenerOrEventListenerObject | null, options?: AddEventListenerOptions | boolean): void
    removeEventListener(type: string, callback: EventListenerOrEventListenerObject | null, options?: AddEventListenerOptions | boolean): void
}

class WorkspaceEventTarget extends EventTarget {}

export class WorkspaceCtx {
    runbooks: RunbookStore
    workflows: WorkflowStore

    mode: WorkspaceMode = WorkspaceMode.Read
    activeRunbook?: Runbook

    private eventTarget: WorkspaceEventTarget = new WorkspaceEventTarget

    constructor(runbooks: RunbookStore, workflows: WorkflowStore) {
        makeAutoObservable(this)

        this.runbooks = runbooks
        this.workflows = workflows
    }

    setActiveRunbook(runbook: Runbook) {
        this.activeRunbook = runbook
    }

    setMode(mode: WorkspaceMode) {
        this.mode = mode
        this.eventTarget.dispatchEvent(new CustomEvent(WorkspaceEvent.ModeChanged, {detail: mode}))
    }

    async loadActiveRunbook(id: number) {
        const runbook = await this.runbooks.loadById(id)
        this.activeRunbook = runbook
        await this.workflows.load(runbook.orgId, runbook.workflow.id)
    }

    onDidChangeMode(fn: ModeChangedEvtHandler): () => void {
        this.eventTarget.addEventListener(WorkspaceEvent.ModeChanged, fn)
        return () => {
            this.eventTarget.removeEventListener(WorkspaceEvent.ModeChanged, fn)
        }
    }
}