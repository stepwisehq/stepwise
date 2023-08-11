import type { Meta, StoryObj } from '@storybook/react'

import { DndGridList, TreeListProps, DndTreeGridList } from './TreeGridList'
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

export const Tree = {
    render: () => {
        const { dragAndDropHooks: dnd } = useDragAndDrop({
            getItems: (keys) => {
                return [...keys].map(k => ({
                    "custom": k as string,
                    "text/plain": k as string
                }))
            },
            acceptedDragTypes: ['custom'],
            onItemDrop: (e) => {},
            onInsert: (e) => {},
            onReorder(e) {
                if (e.target.dropPosition === 'before') {
                //   list.moveBefore(e.target.key, e.keys);
                } else if (e.target.dropPosition === 'after') {
                //   list.moveAfter(e.target.key, e.keys);
                }
            },
            getDropOperation: (target, types, allowedOps) => {
                console.log(target, types, allowedOps)
                return 'move'
            },
            shouldAcceptItemDrop(target, types) {
                return true
            },
            renderDragPreview: (items) => (
                <div className="rounded bg-blue-500 text-white p-2">
                    {items[0]['text/plain']}
                    <span className="bg-white ml-4 text-black min-w-[20px]">{items.length}</span>
                </div>
            )
        })

        return(<>
            <DndTreeGridList aria-label="Favorite pokemon" selectionMode="single" dragAndDropHooks={dnd}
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