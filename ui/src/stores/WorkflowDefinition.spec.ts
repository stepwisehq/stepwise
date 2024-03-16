import { StepWiseClient } from '@/client'
import { describe, it } from 'vitest'

import {Workflow} from './WorkflowDefinition'


describe('WorkflowDefinition', () => {
    it('Does something', async () => {
        var client = new StepWiseClient("http://localhost:5000", 0, {allowInsecureConnection: true})

        var workflow = await client.workflowGet(1,'edd8e274-26db-4edb-b654-83845df5b165')
        var execution = await client.executionGet('edd8e274-26db-4edb-b654-83845df5b165')

        const wf = Workflow.FromWorkflowDto(workflow)
        wf.updateFromExecutionDto(execution)
        console.log(wf)

        console.log(wf.toDefinition())
    })
})