import {GridList as AriaGridlist, GridListProps as AriaGridListProps, Item as AriaItem, Selection, useDragAndDrop} from 'react-aria-components'
import './TreeGridList.css'
import { AriaButton } from '../AriaButton/AriaButton'
import { IconDots, IconDragDrop } from '@tabler/icons-react'
import { createContext, useContext, useEffect, useState } from 'react'
import { observer, useLocalObservable } from 'mobx-react-lite'

export interface GridListProps<T> extends AriaGridListProps<T> {}

export const GridList = <T extends object,>(props: GridListProps<T>) => (<AriaGridlist {...props} />)

export const Item = AriaItem



export  interface ListItem {
    name: string
    id: string
    children?: ListItem[]
}

export interface DndListProps extends GridListProps<any> {
    initialList: Array<ListItem>
    nested?: boolean
    isExpanded?: boolean
}

interface TreeCtx {
    selectedKeys: Selection
}

const TreeContext = createContext<TreeCtx | null>(null)

export const DndTreeGridList = observer((props: DndListProps) => {
    const treeCtx = useLocalObservable(() => ({selectedKeys: new Set(props.selectedKeys)}))

    return <TreeContext.Provider value={treeCtx}>
        <DndGridList {...props} selectedKeys={treeCtx.selectedKeys} />
    </TreeContext.Provider>
})

export const DndGridList = observer((props: DndListProps) => {
    const { isExpanded = false, nested = false } = props
    const [expanded, setExpanded] = useState(isExpanded)

    const treeCtx = useContext(TreeContext)!

    console.log(props['aria-label'], treeCtx.selectedKeys)

    const { dragAndDropHooks: dnd } = useDragAndDrop({
        getItems: (keys) => {
            console.log(keys)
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

    return <GridList
        {...props}
        dragAndDropHooks={dnd}
        items={props.initialList}
        selectedKeys={treeCtx.selectedKeys}
        onSelectionChange={props.onSelectionChange || ((keys) => {treeCtx.selectedKeys = keys})}
    >
        {(item) =>
            <Item>
                { ({isSelected, isPressed}) => <>
                <div className='sw-gridlist__ItemControls flex' data-selected={isSelected} data-pressed={isPressed}>
                    <AriaButton slot="drag">
                    <IconDragDrop size={20}/></AriaButton>{item.name}
                </div>
                {item.children && <div className="pl-6">
                    <DndGridList
                        {...props}
                        initialList={item.children}
                        aria-label={item.name}
                        onSelectionChange={(s) => {
                            treeCtx.selectedKeys = s
                        }}
                        nested
                    />
                </div>}
                </>}
            </Item>}
        </GridList>
})