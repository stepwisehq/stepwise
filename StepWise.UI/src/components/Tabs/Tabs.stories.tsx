import type { Meta, StoryObj } from '@storybook/react'
import { fn } from 'storybook/test'

import { SwTab, SwTabs, SwTabList, SwTabPanel, SwTabStacked } from './Tabs'
import { Icon } from '../Icon'
import { IconBook } from '@tabler/icons-react'
import { SwText } from '../Text/Text'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Tabs',
    component: SwTabs,
    tags: ['autodocs'],
    args: { onSelectionChange: fn() },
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
type Story = StoryObj<typeof meta>

export const Default: Story = {
    args: {
        variant: 'primary',
        size: 'md',
        orientation: 'horizontal'
    },
    render: (args) => (
    <SwTabs aria-label="History of Ancient Rome" orientation={args.orientation} variant={args.variant}>
      <SwTabList variant={args.variant}>
        <SwTab variant={args.variant} size={args.size} id="FoR">Founding of Rome</SwTab>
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
                <SwTab id="FoR">
                    <Icon icon={IconBook} />
                    <SwText>Founding of Rome</SwText>
                </SwTab>
                {/* <Tab id="FoR">Founding of Rome</Tab> */}
                <SwTab id="MaR"><SwText>Monarchy and Republic</SwText></SwTab>
                <SwTab id="Emp"><SwText>Empire</SwText></SwTab>
            </SwTabList>
            <SwTabPanel id="FoR">Arma virumque cano, Troiae qui primus ab oris.</SwTabPanel>
            <SwTabPanel id="MaR">Senatus Populusque Romanus.</SwTabPanel>
            <SwTabPanel id="Emp">Alea jacta est.</SwTabPanel>
      </SwTabs>
    ),
}

export const StackedTabs: Story = {
    args: {
        variant: 'primary',
        size: 'md',
        orientation: 'horizontal'
    },
    render: (args) => (
        <SwTabs aria-label="History of Ancient Rome" {...args}>
            <SwTabList {...args}>
                <SwTabStacked id="FoR">
                    <SwText className=''>Average Execution</SwText>
                    <SwText className=''>11m 03s</SwText>
                </SwTabStacked>
                {/* <Tab id="FoR">Founding of Rome</Tab> */}
                <SwTabStacked id="MaR">
                    <SwText>Total This Month</SwText>
                    <SwText>12k</SwText>
                </SwTabStacked>
                <SwTabStacked id="Emp">
                    <SwText>Runbooks Create</SwText>
                    <SwText>35</SwText>
                </SwTabStacked>
            </SwTabList>
            <SwTabPanel id="FoR">Arma virumque cano, Troiae qui primus ab oris.</SwTabPanel>
            <SwTabPanel id="MaR">Senatus Populusque Romanus.</SwTabPanel>
            <SwTabPanel id="Emp">Alea jacta est.</SwTabPanel>
      </SwTabs>
    ),
}