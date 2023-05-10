import type { Meta, StoryObj } from '@storybook/react'

import { Button } from '@/components/Button'
import { Tab, Tabs, TabList, TabPanels, TabPanel } from './Tabs';
import { Icon } from '../Icon';
import { IconBook } from '@tabler/icons-react';

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
  title: 'Components/AriaTabs',
  component: Button,
  tags: ['autodocs'],
  argTypes: {
    backgroundColor: { control: 'color' },
  },
} satisfies Meta<typeof Button>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default = {
  render: () => (
    <Tabs aria-label="History of Ancient Rome">
      <TabList>
        <Tab id="FoR">Founding of Rome</Tab>
        <Tab id="MaR">Monarchy and Republic</Tab>
        <Tab id="Emp">Empire</Tab>
      </TabList>

      <TabPanels>
        <TabPanel id="FoR">Arma virumque cano, Troiae qui primus ab oris.</TabPanel>
        <TabPanel id="MaR">Senatus Populusque Romanus.</TabPanel>
        <TabPanel id="Emp">Alea jacta est.</TabPanel>
      </TabPanels>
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
            <TabPanels>
                <TabPanel id="FoR">Arma virumque cano, Troiae qui primus ab oris.</TabPanel>
                <TabPanel id="MaR">Senatus Populusque Romanus.</TabPanel>
                <TabPanel id="Emp">Alea jacta est.</TabPanel>
            </TabPanels>
      </Tabs>
    ),
}