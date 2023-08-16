import type { Meta, StoryObj } from '@storybook/react'

import { Tab, Tabs, TabList, TabPanel } from './Tabs'
import { Icon } from '../Icon'
import { IconBook } from '@tabler/icons-react'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/AriaTabs',
    component: Tabs,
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
} satisfies Meta<typeof Tabs>

export default meta
type Story = StoryObj<typeof meta>;

export const Default: Story = {
    args: {
        variant: 'primary',
        size: 'md',
        orientation: 'horizontal'
    },
    render: (args) => (
    <Tabs aria-label="History of Ancient Rome" orientation={args.orientation} variant={args.variant}>
      <TabList variant={args.variant}>
        <Tab variant={args.variant} size={args.size} id="FoR">Founding of Rome {args.variant}</Tab>
        <Tab variant={args.variant} size={args.size} id="MaR">Monarchy and Republic</Tab>
        <Tab variant={args.variant} size={args.size} id="Emp">Empire</Tab>
      </TabList>
      <TabPanel variant={args.variant}  id="FoR">Arma virumque cano, Troiae qui primus ab oris.</TabPanel>
      <TabPanel variant={args.variant}  id="MaR">Senatus Populusque Romanus.</TabPanel>
      <TabPanel variant={args.variant}  id="Emp">Alea jacta est.</TabPanel>
  </Tabs>
    ),
}




export const JustTabs = {
    render: () => (
        <Tabs aria-label="History of Ancient Rome">
            <TabList>
                <Tab id="FoR"><Icon icon={IconBook} />Founding of Rome</Tab>
                {/* <Tab id="FoR">Founding of Rome</Tab> */}
                <Tab id="MaR">Monarchy and Republic</Tab>
                <Tab id="Emp">Empire</Tab>
            </TabList>
            <TabPanel id="FoR">Arma virumque cano, Troiae qui primus ab oris.</TabPanel>
            <TabPanel id="MaR">Senatus Populusque Romanus.</TabPanel>
            <TabPanel id="Emp">Alea jacta est.</TabPanel>
      </Tabs>
    ),
}