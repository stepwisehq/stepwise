import { ExecutionDto, WorkflowDto } from '@/client'
import { describe, expect, it } from 'vitest'
import { autorun, runInAction } from 'mobx'

import { ExecutionStatus, IWorkflowDefinition, StepStatus, StepType, Workflow } from './WorkflowDefinition'

describe('WorkflowDefinition', () => {
    it('Name_WhenChanged_NotifiesObservers', () => {
        const workflow = new Workflow('Original', 1, { id: 'workflow-id', revision: 1 })
        const names: string[] = []
        const dispose = autorun(() => names.push(workflow.name))

        try {
            runInAction(() => { workflow.name = 'Updated' })
            expect(names).toEqual(['Original', 'Updated'])
        } finally {
            dispose()
        }
    })

    it('FromWorkflowDto_WhenExecutionIsRunning_UpdatesWorkflowState', () => {
        const definition: IWorkflowDefinition = {
            startAt: 'collect-input',
            steps: {
                'collect-input': {
                    id: 'input-step',
                    key: 'collect-input',
                    name: 'Collect input',
                    type: StepType.Input,
                    inputs: {},
                    next: 'send-request',
                    end: false,
                },
                'send-request': {
                    id: 'task-step',
                    key: 'send-request',
                    name: 'Send request',
                    type: StepType.Task,
                    task: 'HttpReq',
                    parameters: { url: 'https://example.com' },
                    end: true,
                },
            },
        }
        const workflowDto: WorkflowDto = {
            ref: { id: 'workflow-id', revision: 3 },
            orgId: 1,
            name: 'Example workflow',
            definition: JSON.stringify(definition),
        }
        const executionDto: ExecutionDto = {
            orgId: 1,
            id: 'execution-id',
            status: ExecutionStatus.Running,
            author: { orgId: 1, id: 'author-id', userName: 'author@example.com' },
            workflow: workflowDto.ref,
            currentStep: 'send-request',
            steps: {
                'collect-input': {
                    id: 'executed-input-step',
                    key: 'collect-input',
                    name: 'Collect input',
                    type: StepType.Input,
                    orgId: 1,
                    status: StepStatus.Succeeded,
                    error: '',
                    errorCause: '',
                    inputs: {},
                    end: false,
                },
                'send-request': {
                    id: 'executed-task-step',
                    key: 'send-request',
                    name: 'Send request',
                    type: StepType.Task,
                    orgId: 1,
                    status: StepStatus.Running,
                    error: '',
                    errorCause: '',
                    inputs: {},
                    end: true,
                },
            },
            breakPoints: [],
            createdAt: new Date('2026-09-10T12:00:00Z'),
            startedAt: new Date('2026-09-10T12:01:00Z'),
        }

        const workflow = Workflow.FromWorkflowDto(workflowDto)
        workflow.updateFromExecutionDto(executionDto)

        expect(workflow.stepList.map(step => step.key)).toEqual(['collect-input', 'send-request'])
        expect(workflow.selectedStep?.key).toBe('send-request')
        expect(workflow.state).toMatchObject({
            executionId: 'execution-id',
            status: ExecutionStatus.Running,
            author: { id: 'author-id', userName: 'author@example.com' },
        })
        expect(workflow.steps.get('collect-input')?.state).toMatchObject({
            stepId: 'executed-input-step',
            status: StepStatus.Succeeded,
        })
        expect(JSON.parse(JSON.stringify(workflow.toDefinition()))).toEqual({
            ...definition,
            steps: {
                'collect-input': {
                    ...definition.steps['collect-input'],
                    id: 'executed-input-step',
                },
                'send-request': {
                    ...definition.steps['send-request'],
                    id: 'executed-task-step',
                },
            },
        })
    })
})
