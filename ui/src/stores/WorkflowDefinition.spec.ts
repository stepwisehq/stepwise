import { StepWise } from '@/client'
import { describe, it } from 'vitest'

import {Workflow, IWorkflowDefinition} from './WorkflowDefinition'


describe('WorkflowDefinition', () => {
    it('Does something', async () => {
        var client = new StepWise("http://localhost:5000", {allowInsecureConnection: true})

        var workflow = await client.workflowGet(1,'edd8e274-26db-4edb-b654-83845df5b165');
        var execution = await client.executionGet(1, 11)

        var definition = JSON.parse(workflow.definition) as IWorkflowDefinition

        const wf = Workflow.FromDefinitionSpec(definition)
        wf.updateFromExecutionDto(execution)
        console.log(wf)
    })
})