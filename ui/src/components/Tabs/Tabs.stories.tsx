import type { Meta, StoryObj } from '@storybook/react'

import { SwTab, SwTabs, SwTabList, SwTabPanel } from './Tabs'
import { Icon } from '../Icon'
import { IconBook } from '@tabler/icons-react'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/AriaTabs',
    component: SwTabs,
    tags: ['autodocs'],
    argTypes: {
        variant: {
            options: ['primary', 'secondary', 'compact'],
            control: { type: 'radio' },
        },
        size: {
            options: ['xs', 'sm','md','lg'],
            control: { type: 'radio' },
        },
        orientation: {
            options: ['horizontal', 'vertical'],
            control: { type: 'radio' },
        },
    },
} satisfies Meta<typeof SwTabs>

export default meta
type Story = StoryObj<typeof meta>;

export const Default: Story = {
    args: {
        variant: 'primary',
        size: 'md',
        orientation: 'horizontal'
    },
    render: (args) => (
    <SwTabs aria-label="History of Ancient Rome" orientation={args.orientation} variant={args.variant}>
      <SwTabList variant={args.variant}>
        <SwTab variant={args.variant} size={args.size} id="FoR">Founding of Rome {args.variant}</SwTab>
        <SwTab variant={args.variant} size={args.size} id="MaR">Monarchy and Republic</SwTab>
        <SwTab variant={args.variant} size={args.size} id="Emp">Empire</SwTab>
      </SwTabList>
      <SwTabPanel variant={args.variant}  id="FoR">Arma virumque cano, Troiae qui primus ab oris.</SwTabPanel>
      <SwTabPanel variant={args.variant}  id="MaR">Senatus Populusque Romanus.</SwTabPanel>
      <SwTabPanel variant={args.variant}  id="Emp">Alea jacta est.</SwTabPanel>
  </SwTabs>
    ),
}




export const JustTabs = {
    render: () => (
        <SwTabs aria-label="History of Ancient Rome">
            <SwTabList>
                <SwTab id="FoR"><Icon icon={IconBook} />Founding of Rome</SwTab>
                {/* <Tab id="FoR">Founding of Rome</Tab> */}
                <SwTab id="MaR">Monarchy and Republic</SwTab>
                <SwTab id="Emp">Empire</SwTab>
            </SwTabList>
            <SwTabPanel id="FoR">Arma virumque cano, Troiae qui primus ab oris.</SwTabPanel>
            <SwTabPanel id="MaR">Senatus Populusque Romanus.</SwTabPanel>
            <SwTabPanel id="Emp">Alea jacta est.</SwTabPanel>
      </SwTabs>
    ),
}