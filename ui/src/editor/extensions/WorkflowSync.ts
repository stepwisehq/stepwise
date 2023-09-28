import { Extension } from "@tiptap/core"
import { ChangeSet } from 'prosemirror-changeset'
import {Node as PNode} from 'prosemirror-model'
import { Step } from "../nodes/step-block/Extension"
import { IWorkflow, WorkflowStore } from "@/stores/Workflow"
import { WorkspaceCtx } from "@/stores/WorkspaceCtx"
import { IStep, IWorkflowDefinition, PromptType, StepType, Workflow } from "@/stores/WorkflowDefinition"
import { transaction } from "mobx"
import { Plugin, PluginKey, SelectionRange, TextSelection } from "prosemirror-state"

export interface WorkflowSyncOpts {
    workspaceCtx: WorkspaceCtx
}

/** Syncs a Workflow with document updates. */
export const WorkflowSync = Extension.create<WorkflowSyncOpts>({
    name: 'WorkflowSync',

    onUpdate() {

        console.log(this.editor.state.doc.toJSON())

        const steps = extractSteps(this.editor.state.doc)
        console.log('State updated found steps: ', steps)


        const workflow = this.options.workspaceCtx.activeRunbook?.workflow
        if (workflow && steps.length > 0) {
            const wfSteps = steps.map(s => {
                return {
                    type: StepType.Prompt,
                    id: s,
                    end: false,
                    prompts: {
                        ack: { type: PromptType.Acknowledgement }
                    }
                } as IStep
            })
            const wfDef = {
                startAt: wfSteps[0].id!.split('-')[0],
                steps: {}
            } as IWorkflowDefinition

            wfSteps.forEach(s => wfDef.steps[s.id!.split('-')[0]] = s)
            wfSteps.at(-1)!.end = true
            for (let i = 0; i < wfSteps.length -1; i++) {
                wfSteps[i].next = wfSteps[i+1]!.id!.split('-')[0]
            }

            workflow.updateFromDefinition(wfDef)
        }
    },

    onTransaction: ({transaction}) => {
        let changeset = ChangeSet.create(transaction.before)
        changeset = changeset.addSteps(transaction.doc, transaction.mapping.maps, ["a"])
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

    addProseMirrorPlugins: () => ([
        new Plugin({
            key: new PluginKey('WorkflowSync'),
            appendTransaction(transactions, oldState, newState) {
                if (!transactions.some(t => t.docChanged)) return null
                const steps = extractSteps(newState.doc)
                console.log('Append TX Found', steps)
                let tr = newState.tr
                steps.forEach(s => {
                    if (! (s in tr.doc.attrs)) {
                        console.log('Setting doc attrs', newState.doc.nodeAt(0))
                        tr = tr.setNodeAttribute(0, "foo", s)
                    }
                })
                return tr
            }
        })
    ])
})


function extractSteps(node: PNode) {
    const steps: string[] = []
    node.nodesBetween(0, node.content.size -1, (node) => {
        if (node.type.name == Step.name) {
            console.log('Doc updated found step:', node.attrs.id)
            steps.push(node.attrs.id)
        }
        // We want to only visit top-level nodes
        return false
    })
    return steps
}