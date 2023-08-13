import type { Meta, StoryObj } from '@storybook/react'

import { Button } from '@/components/Button'
import { Tabs, Item, TabList } from '.'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Tabs',
    component: Button,
    tags: ['autodocs'],
    argTypes: {
        backgroundColor: { control: 'color' },
    },
} satisfies Meta<typeof Button>

export default meta
type Story = StoryObj<typeof meta>;

export const Sizes = {
    render: () => (
    <Tabs aria-label="History of Ancient Rome">
      <TabList>
        <Item key="FoR" title="Founding of Rome">
          Arma virumque cano, Troiae qui primus ab oris.
        </Item>
        <Item key="MaR" title="Monarchy and Republic">
          Senatus Populusque Romanus.
        </Item>
        <Item key="Emp" title="Empire">Alea jacta est.</Item>
      </TabList>
  </Tabs>
    ),
}

export const PickerLayout = {
    render: () => (
    <div style={{maxWidth: '600px'}}>
  <Tabs aria-label="History of Ancient Rome">
    <div className='flex'>
      <div className='flex-grow'>
        <TabList>
          <Item key="FoR" title="Founding of Rome">
            Arma virumque cano, Troiae qui primus ab oris.
          </Item>
          <Item key="MaR" title="Monarchy and Republic">
            Senatus Populusque Romanus.
          </Item>
          <Item key="Emp" title="Empire">Alea jacta est.</Item>
        </TabList>
      </div>
      <div className='flex flex-grow flex-row-reverse items-center'>
        <Button>Action</Button>
      </div>
    </div>
  </Tabs>
  </div>
    ),
}