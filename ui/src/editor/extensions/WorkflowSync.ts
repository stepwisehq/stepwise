import { Extension } from "@tiptap/core"
import {Node as PNode} from 'prosemirror-model'
import { Step } from "../nodes/step-block/Extension"
import { IWorkflow, WorkflowStore } from "@/stores/Workflow"
import { WorkspaceCtx } from "@/stores/WorkspaceCtx"
import { IStep, IWorkflowDefinition, PromptType, StepType, Workflow } from "@/stores/WorkflowDefinition"
import { transaction } from "mobx"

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
        console.log(transaction)
    }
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