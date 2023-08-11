import type { Meta, StoryObj } from '@storybook/react'

import { DndGridList, TreeListProps, DndTreeGridList, Item } from './TreeGridList'
import { AriaButton } from '../AriaButton/AriaButton'
import { Icon } from '../Icon'
import { IconDots, IconDragDrop, IconInfoCircle } from '@tabler/icons-react'
import { Popover } from '../Popover/Popover'
import { Menu, MenuItem, MenuTrigger } from '../Menu/Menu'
import { memo } from 'react'
import { useDragAndDrop } from 'react-aria-components'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
  title: 'Components/Collections/TreeGridList',
  component: DndGridList,
  tags: ['autodocs'],
} satisfies Meta<typeof DndGridList>

export default meta;
type Story = StoryObj<typeof meta>


const GridItem = memo(Item)


export const Tree = {
    render: () => {
        return(<>
            <DndTreeGridList aria-label="Favorite pokemon" selectionMode="single"
                initialList={[
                    {name: "Pokemon Show", id: "Pokemon Show", children: [
                        {name: "Ash", id: "Ash", children: [
                            {name: "Pikachu", id: "Pikachu"},
                            {name: "Butterfree", id: "Butterfree"},
                        ]},
                        {name: "Tream Rocket", id: "Charizard", children: [
                            {name: "Meowth", id: "Meowth"},
                        ]},
                    ]}
                ]}
            >
                {(item, {}) => (<>
                    <AriaButton slot="drag">
                    <IconDragDrop size={20}/></AriaButton>{item.name}
                </>)}
            </DndTreeGridList>
            </>
        )
    }
}