import { Extension } from "@tiptap/core"
import { ChangeSet } from 'prosemirror-changeset'
import {Node as PNode} from 'prosemirror-model'
import { Step } from "../nodes/step-block/Extension"
import { IWorkflow, WorkflowChange, WorkflowStore } from "@/stores/Workflow"
import { WorkspaceCtx } from "@/stores/WorkspaceCtx"
import { IStep, IWorkflowDefinition, PromptType, StepType, Workflow, WorkflowChangedEvt } from "@/stores/WorkflowDefinition"
import { transaction } from "mobx"
import { EditorState, Plugin, PluginKey, SelectionRange, TextSelection } from "prosemirror-state"

export interface WorkflowSyncOpts {
    workspaceCtx: WorkspaceCtx
}

/** Syncs a Workflow with document updates. */
export const WorkflowSync = Extension.create<WorkflowSyncOpts>({
    name: 'WorkflowSync',

    onCreate() {
        this.options.workspaceCtx.workflows.onDidChange(({detail}) => {
            const tr = writeWorkflowChangeTransaction(this.editor.state, detail)
            this.editor.view.dispatch(tr)
        })
    },

    addOptions: () => ({
        workspaceCtx: null! as WorkspaceCtx
    }),

    onUpdate() {
        const doc = this.editor.state.doc
        const steps = extractSteps(doc)
        console.log('Append TX Found', steps)

        const workflow = this.options.workspaceCtx.activeRunbook?.workflow
        if (!workflow) return
        syncStepsToWorkflow(workflow, steps)
    },

    onTransaction: ({transaction}) => {
        let changeset = ChangeSet.create(transaction.before)
        changeset = changeset.addSteps(transaction.doc, transaction.mapping.maps, ["a"])
        console.log("On Transaction", transaction)
        console.log(changeset)
        changeset.changes.forEach(change => {
            const doc = transaction.before
            const _fromA = doc.resolve(change.fromA)
            const _toA = doc.resolve(change.toA)
            const selection = new SelectionRange(_fromA, _toA)

            // console.log(transaction.before.nodeAt(change.fromA))
            // transaction.before.nodesBetween(change.fromA, change.toA, (node, pos, parent, index) => {
            //     console.log(node, pos, parent, index)
            // })
        })
    },

    addProseMirrorPlugins() {
        const workspaceCtx = this.options.workspaceCtx
        
        return [
            new Plugin({
                key: new PluginKey('WorkflowSync'),
                appendTransaction(transactions, oldState, newState) {
                    if (!transactions.some(t => t.docChanged)) return null
                    // const steps = extractSteps(newState.doc)
                    // console.log('Append TX Found', steps)
                    // console.log(newState.doc)
                    // let tr = newState.tr

                    // const workflow = workspaceCtx.activeRunbook?.workflow
                    // if (!workflow) return
                    // syncStepsToWorkflow(workflow, steps)

                    // steps.forEach(s => {
                    //     const stepNode = newState.doc.nodeAt(s.pos)
                    //     if (!stepNode || stepNode.attrs['id'] !== s.id) return

                    //     const step = workflow.stepsById.get(s.id)
                    //     if (!step) return

                    //     console.log('Setting step data', stepNode)

                        // tr.setNodeAttribute(s.pos, 'step', JSON.stringify(step.toDefinition()))

                        // if (! (s in tr.doc.attrs)) {
                        //     console.log('Setting doc attrs', newState.doc.nodeAt(0))
                        //     tr = tr.setNodeAttribute(0, "foo", s)
                        // }
                    // })
                    // return tr
                    return null
                }
            })
        ]
    }
})


type NodeStep = {
    id: string
    pos: number
    step: IStep
}

function extractSteps(node: PNode) {
    const nodeSteps: NodeStep[] = []
    const steps: [string, number][] = []
    node.nodesBetween(0, node.content.size -1, (node, pos) => {
        if (node.type.name == Step.name) {
            console.log('Doc updated found step:', node.attrs.id)

            const nodeStep = { id: node.attrs.id, pos, step: node.attrs.step }
            nodeSteps.push(nodeStep)
            steps.push([node.attrs.id, pos])
        }
        // We want to only visit top-level nodes
        return false
    })
    return nodeSteps
}

function syncStepsToWorkflow(workflow: Workflow, steps: NodeStep[]) {
    if (steps.length == 0) {
        workflow.clear()
        return
    }

    const wfSteps = steps.map(s => s.step)
    const wfDef = {
        startAt: wfSteps[0].name,
        steps: {}
    } as IWorkflowDefinition

    wfSteps.forEach(s => wfDef.steps[s.name] = s)
    wfSteps.at(-1)!.end = true
    wfSteps.at(-1)!.next = undefined
    for (let i = 0; i < wfSteps.length -1; i++) {
        wfSteps[i].next = wfSteps[i+1].name
    }

    console.log('Updating wf', wfDef)
    workflow.updateFromDefinition(wfDef)
    console.log(workflow)
}

function writeWorkflowChangeTransaction(node: EditorState, change: WorkflowChange) {
    console.log('Writing changes')
    let tr = node.tr
    const steps = extractSteps(node.doc)
    change.steps.forEach(s => {
        const nodeStep = steps.find(n => n.id == s.id)
        if (!nodeStep) return
        tr = tr.setNodeAttribute(nodeStep.pos, 'step', s.toDefinition())
    })
    return tr
}