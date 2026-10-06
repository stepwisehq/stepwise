import type { Meta, StoryObj } from '@storybook/react'
import { expect, userEvent, waitFor, within } from 'storybook/test'
import { runInAction } from 'mobx'
import { Designer } from '.'
import { RootContext, WorkspaceContext } from '@/contexts'
import { RootStore } from '@/stores/Root'
import { WorkspaceMode } from '@/stores/WorkspaceCtx'
import { StepType, Workflow, type IWorkflowDefinition } from '@/stores/WorkflowDefinition'
import { createMemoryRouter } from 'react-router-dom'
import { StoryClient } from '@/stories/StoryClient'

function createDefinition(): IWorkflowDefinition {
    return {
        startAt: 'Start',
        steps: {
            Start: {
                type: StepType.Input,
                key: 'Start',
                name: 'Start',
                next: 'Step2',
                comment: 'First step',
                end: false,
            },
            Step2: {
                type: StepType.Input,
                key: 'Step2',
                name: 'Step2',
                comment: 'Final step',
                end: true,
            },
        },
    }
}

function createWorkflow(definition = createDefinition()) {
    return Workflow.FromDefinition('Foo', 0, { id: 'abcd', revision: 0 }, definition)
}

const rootStore = new RootStore(StoryClient, createMemoryRouter([{}]))
rootStore.workspaceCtx.setMode(WorkspaceMode.Write)

const meta = {
    title: 'Widgets/Designer',
    component: Designer,
    tags: ['autodocs'],
    parameters: { layout: 'fullscreen' },
    args: { workflow: createWorkflow() },
    beforeEach: ({ args }) => { args.workflow = createWorkflow() },
    decorators: [
        (Story) => (
            <RootContext.Provider value={rootStore}>
                <WorkspaceContext.Provider value={rootStore.workspaceCtx}>
                    <div className="h-screen w-screen overflow-hidden"><Story /></div>
                </WorkspaceContext.Provider>
            </RootContext.Provider>
        ),
    ],
    argTypes: { workflow: { table: { disable: true } } },
} satisfies Meta<typeof Designer>

export default meta
type Story = StoryObj<typeof meta>

async function expectGraph(canvasElement: HTMLElement, labels: string[], edgeCount: number) {
    const canvas = within(canvasElement)
    await waitFor(async () => {
        await expect(canvasElement.querySelectorAll('.react-flow__node')).toHaveLength(labels.length)
        await expect(canvasElement.querySelectorAll('.react-flow__edge')).toHaveLength(edgeCount)
        for (const label of labels) await expect(canvas.getByText(label, { exact: true })).toBeVisible()
    })
}

export const Default: Story = {
    play: async ({ canvasElement }) => {
        await expectGraph(canvasElement, ['Start', 'Step2'], 1)
    },
}

export const ObservableLabel: Story = {
    play: async ({ canvasElement, args }) => {
        const workflow: Workflow = args.workflow
        await expectGraph(canvasElement, ['Start', 'Step2'], 1)
        const nodes = Array.from(canvasElement.querySelectorAll('.react-flow__node'), node => node.getAttribute('data-id'))
        const edge = canvasElement.querySelector('.react-flow__edge')

        runInAction(() => { workflow.startAt!.name = 'Renamed start' })

        await expectGraph(canvasElement, ['Renamed start', 'Step2'], 1)
        await expect(Array.from(canvasElement.querySelectorAll('.react-flow__node'), node => node.getAttribute('data-id'))).toEqual(nodes)
        await expect(canvasElement.querySelector('.react-flow__edge')).toBe(edge)
    },
}

export const ExternalDefinitionUpdate: Story = {
    play: async ({ canvasElement, args }) => {
        const workflow: Workflow = args.workflow
        await expectGraph(canvasElement, ['Start', 'Step2'], 1)
        const definition = createDefinition()
        definition.steps.Step2.next = 'Step3'
        definition.steps.Step2.end = false
        definition.steps.Step3 = { type: StepType.Input, key: 'Step3', name: 'Step3', end: true }

        workflow.updateFromDefinition(definition)
        await expectGraph(canvasElement, ['Start', 'Step2', 'Step3'], 2)

        workflow.updateFromDefinition({ startAt: 'Step3', steps: { Step3: definition.steps.Step3 } })
        await expectGraph(canvasElement, ['Step3'], 0)
    },
}

export const Empty: Story = {
    beforeEach: ({ args }) => { args.workflow = createWorkflow({ startAt: '', steps: {} }) },
    play: async ({ canvasElement }) => {
        await expect(within(canvasElement).getByRole('button', { name: 'Fit View' })).toBeVisible()
        await expectGraph(canvasElement, [], 0)
    },
}

export const DeletionDisabled: Story = {
    play: async ({ canvasElement, args }) => {
        const workflow: Workflow = args.workflow
        const definition = workflow.toDefinition()
        await expectGraph(canvasElement, ['Start', 'Step2'], 1)
        const canvas = within(canvasElement)
        const node = canvas.getByText('Start', { exact: true }).closest('.react-flow__node')!
        const edge = canvas.getByRole('group', { name: /^Edge from / })

        for (const element of [node, edge]) {
            await userEvent.click(element)
            await waitFor(() => expect(element).toHaveClass('selected'))
            await userEvent.keyboard('{Backspace}{Delete}')
            await expectGraph(canvasElement, ['Start', 'Step2'], 1)
        }

        await expect(workflow.toDefinition()).toEqual(definition)
        await expect(workflow.selectedStep).toBeNull()
        await expect(canvas.queryByRole('button', { name: 'Toggle interactivity' })).not.toBeInTheDocument()
    },
}
