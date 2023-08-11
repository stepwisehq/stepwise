import {GridList as AriaGridlist, GridListProps as AriaGridListProps, Item as AriaItem, GridListRenderProps, ItemRenderProps, Selection, useDragAndDrop} from 'react-aria-components'
import './TreeGridList.css'
import { createContext, memo, ReactNode, useCallback, useContext, useEffect, useState } from 'react'
import { observer, useLocalObservable } from 'mobx-react-lite'
import { runInAction } from 'mobx'

export interface GridListProps<T> extends AriaGridListProps<T> {}

export const GridList = <T extends object,>(props: GridListProps<T>) => (<AriaGridlist {...props} />)

const Item = memo(AriaItem)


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
        runInAction(() => treeCtx.selectedKeys = new Set(props.selectedKeys))
    }, [props.selectedKeys])

    const onSelectionChange = useCallback((keys: Selection) => {
        if (!props.selectedKeys)
            runInAction(() => treeCtx.selectedKeys = keys)
        props.onSelectionChange?.(keys)
    }, [props.onSelectionChange])

    return <TreeContext.Provider value={treeCtx}>
        <DndGridList {...props} onSelectionChange={onSelectionChange} />
    </TreeContext.Provider>
})

export const DndGridList = observer((props: TreeListProps<any>) => {
    const { isExpanded = false, nested = false, children } = props
    const [expanded, setExpanded] = useState(isExpanded)

    const treeCtx = useContext(TreeContext)!

    return <GridList
        {...props}
        className="sw-TreeGridList"
        items={props.initialList}
        selectedKeys={treeCtx.selectedKeys}
    >
        {(item) =>
            <Item textValue={item.name}>
                { (itemProps) => <ItemInner item={item} props={props} renderProps={itemProps} children={children} /> }
            </Item>}
        </GridList>
})

interface ItemInnerProps {
    props: TreeListProps<any>
    item: any
    children: (item: any, renderProps: ItemRenderProps) => ReactNode
    renderProps: ItemRenderProps
}

export const ItemInner = memo(({item, props, renderProps, children}: ItemInnerProps) => {
    return <>
        <div className='sw-gridlist__ItemControls flex' data-selected={renderProps.isSelected} data-pressed={renderProps.isPressed}>
            {children(item, renderProps)}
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
</>
})