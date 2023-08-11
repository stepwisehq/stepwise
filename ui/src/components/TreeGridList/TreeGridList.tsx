import {GridList as AriaGridlist, GridListProps as AriaGridListProps, Item as AriaItem, GridListRenderProps, ItemRenderProps, Selection, useDragAndDrop} from 'react-aria-components'
import './TreeGridList.css'
import { createContext, ReactNode, useCallback, useContext, useEffect, useState } from 'react'
import { observer, useLocalObservable } from 'mobx-react-lite'

export interface GridListProps<T> extends AriaGridListProps<T> {}

export const GridList = <T extends object,>(props: GridListProps<T>) => (<AriaGridlist {...props} />)

export const Item = AriaItem


export  interface ListItem<T> {
    name: string
    id: string | number
    children?: ListItem<T>[]
}

export interface TreeListProps<T extends ListItem<T>> extends Omit<GridListProps<T>, "children"> {
    initialList: Array<ListItem<T>>
    nested?: boolean
    isExpanded?: boolean
    children: (item: T, renderProps: ItemRenderProps) => ReactNode
}

interface TreeCtx {
    selectedKeys: Selection
}

const TreeContext = createContext<TreeCtx | null>(null)

export const DndTreeGridList = observer((props: TreeListProps<any>) => {
    const treeCtx = useLocalObservable(() => ({selectedKeys: new Set(props.selectedKeys)})) as TreeCtx

    useEffect(() => {
        treeCtx.selectedKeys = new Set(props.selectedKeys)
    }, [props.selectedKeys])

    const onSelectionChange = useCallback((keys: Selection) => {
        console.log("Keys", keys)
        if (!props.selectedKeys)
            treeCtx.selectedKeys = keys
        props.onSelectionChange?.(keys)
    }, [props.onSelectionChange])

    return <TreeContext.Provider value={treeCtx}>
        <DndGridList {...props} selectedKeys={treeCtx.selectedKeys} onSelectionChange={onSelectionChange} />
    </TreeContext.Provider>
})

export const DndGridList = observer((props: TreeListProps<any>) => {
    const { isExpanded = false, nested = false, children } = props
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
        className="sw-TreeGridList"
        dragAndDropHooks={dnd}
        items={props.initialList}
        selectedKeys={treeCtx.selectedKeys}
    >
        {(item) =>
            <Item>
                { (itemProps) => <>
                    <div className='sw-gridlist__ItemControls flex' data-selected={itemProps.isSelected} data-pressed={itemProps.isPressed}>
                        {children(item, itemProps)}
                    </div>
                    {item.children?.length > 0 && <div className="pl-6">
                        <DndGridList
                            {...props}
                            initialList={item.children}
                            aria-label={item.name}
                            nested
                        >
                            {children}
                        </DndGridList>
                    </div>}
                </>}
            </Item>}
        </GridList>
})