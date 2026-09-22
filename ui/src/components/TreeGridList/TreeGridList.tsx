import { CSSProperties, ReactNode, useContext } from 'react'
import {
    Collection,
    DragAndDropContext,
    Key,
    Tree,
    TreeItem,
    TreeItemContent,
    TreeItemContentRenderProps,
    TreeProps,
} from 'react-aria-components'

import { cn } from '@/util/cn'
import './TreeGridList.css'

export interface ListItem<T> {
    name: string
    id: string | number
    children?: T[]
}

export interface TreeGridListProps<T extends ListItem<T>>
    extends Omit<TreeProps<T>, 'children' | 'items' | 'defaultItems'> {
    initialList: T[]
    children: (item: T, renderProps: TreeItemContentRenderProps) => ReactNode
}

export function TreeGridList<T extends ListItem<T>>({
    initialList,
    children,
    className,
    ...props
}: TreeGridListProps<T>) {
    const renderItem = (item: T): ReactNode => (
        <TreeItem
            id={item.id}
            textValue={item.name}
            className={({isSelected, isFocusVisible}) => cn(
                'sw-TreeItem relative rounded outline-hidden',
                'data-[level]:pl-[calc((attr(data-level_number)-1)*1.25rem)]',
                isSelected && 'border border-gray-300 bg-surface shadow-center before:absolute before:inset-y-2 before:left-1 before:w-1 before:rounded-full before:bg-pink-500',
                isFocusVisible && 'ring-2 ring-focus',
            )}
        >
            <TreeItemContent>
                {renderProps => <>
                    {children(item, renderProps)}
                    <DropSubtreeBoundary itemKey={item.id}/>
                </>}
            </TreeItemContent>
            {item.children && item.children.length > 0 &&
                <Collection items={item.children}>{renderItem}</Collection>}
        </TreeItem>
    )

    return <Tree
        {...props}
        items={initialList}
        className={renderProps => cn(
            'sw-Tree min-h-0 text-content outline-hidden',
            typeof className === 'function' ? className({...renderProps, defaultClassName: undefined}) : className,
        )}
    >
        {renderItem}
    </Tree>
}

function DropSubtreeBoundary({itemKey}: {itemKey: Key}) {
    const {dropState} = useContext(DragAndDropContext)
    const target = dropState?.target
    if (!dropState || target?.type !== 'item' || target.dropPosition !== 'on') return null

    const targetNode = dropState.collection.getItem(target.key)
    let itemNode = dropState.collection.getItem(itemKey)
    if (!targetNode || !itemNode) return null

    while (itemNode.key !== target.key && itemNode.parentKey != null) {
        itemNode = dropState.collection.getItem(itemNode.parentKey)!
    }
    if (itemNode.key !== target.key) return null

    const nextKey = dropState.collection.getKeyAfter(itemKey)
    const nextNode = nextKey == null ? null : dropState.collection.getItem(nextKey)
    const isEnd = !nextNode || nextNode.level <= targetNode.level

    return <span
        className="sw-DropSubtreeBoundary"
        data-root={itemKey === target.key || undefined}
        data-end={isEnd || undefined}
        style={{'--drop-subtree-level': targetNode.level + 1} as CSSProperties}
    />
}
