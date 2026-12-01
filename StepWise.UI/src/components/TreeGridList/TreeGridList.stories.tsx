import type { Meta, StoryObj } from '@storybook/react'

import { TreeGridList } from './TreeGridList'
import { SwButton } from '../Button/Button'
import { IconChevronRight, IconDragDrop } from '@tabler/icons-react'
import { useDragAndDrop } from 'react-aria-components'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Collections/TreeGridList',
    component: TreeGridList,
    tags: ['autodocs'],
} satisfies Meta<typeof TreeGridList>

export default meta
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
            <TreeGridList aria-label="Favorite pokemon" selectionMode="single" dragAndDropHooks={dnd}
                initialList={[
                    {name: "Pokemon Show", id: "Pokemon Show", children: [
                        {name: "Ash", id: "Ash", children: [
                            {name: "Pikachu", id: "Pikachu", children: []},
                            {name: "Butterfree", id: "Butterfree", children: []},
                        ]},
                        {name: "Tream Rocket", id: "Charizard", children: [
                            {name: "Meowth", id: "Meowth", children: []},
                        ]},
                    ]}
                ]}
            >
                {(item, {hasChildItems}) => (<>
                    {hasChildItems && <SwButton
                        aria-label={`Toggle ${item.name}`}
                        variant="icon"
                        slot="chevron"
                    >
                        <IconChevronRight size={16}/>
                    </SwButton>}
                    <SwButton aria-label={`Drag ${item.name}`} variant="icon" slot="drag">
                        <IconDragDrop size={20}/>
                    </SwButton>
                    {item.name}
                </>)}
            </TreeGridList>
        </>
        )
    }
}
