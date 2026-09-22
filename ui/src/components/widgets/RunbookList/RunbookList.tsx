import { useContext, useEffect, useRef, useState } from 'react'
import { observer } from 'mobx-react-lite'
import { useNavigate } from 'react-router-dom'
import {
    DropPosition,
    Key,
    TreeItemContentRenderProps,
    useDragAndDrop,
} from 'react-aria-components'
import { DragItem } from 'react-aria'
import {
    IconChevronRight,
    IconGripVertical,
} from '@tabler/icons-react'

import { OrgContext, RootContext, WorkspaceContext } from '../../../contexts.js'
import { SwButton } from '@/components/Button'
import { SwIcon } from '@/components/Icon/Icon'
import { TreeGridList } from '@/components/TreeGridList/TreeGridList'
import { Runbook, RunbookMoveOp } from '@/stores/Runbook'
import { useDocStore } from '@/stores/DocStore.js'
import { RunbookItemMenu } from './RunbookItemMenu.js'

interface RunbookListItem {
    id: string
    name: string
    runbook: Runbook
    children: RunbookListItem[]
}

export function getRunbookDropOperation(
    sourceRunbook: Runbook,
    targetRunbook: Runbook,
    dropPosition: DropPosition,
): 'move' | 'cancel' {
    if (sourceRunbook === targetRunbook) return 'cancel'
    if (targetRunbook.ancestors.includes(sourceRunbook)) return 'cancel'

    const targetDepth = targetRunbook.depth + (dropPosition === 'on' ? 1 : 0)
    if (sourceRunbook.subTreeDepth + targetDepth > 2) return 'cancel'

    if (dropPosition === 'before' && targetRunbook.prevousSibling === sourceRunbook) return 'cancel'
    if (dropPosition === 'after' && targetRunbook.nextSibling === sourceRunbook) return 'cancel'
    if (dropPosition === 'on' && sourceRunbook.parent === targetRunbook) return 'cancel'

    return 'move'
}

const operationForPosition = (position: DropPosition) =>
    position === 'on'
        ? RunbookMoveOp.InsertInto
        : position === 'before'
            ? RunbookMoveOp.InsertBefore
            : RunbookMoveOp.InsertAfter

export const RunbookList = observer(() => {
    const orgCtx = useContext(OrgContext)!
    const workspaceCtx = useContext(WorkspaceContext)!
    const rootStore = useContext(RootContext)!
    const runbooks = rootStore.runbooks
    const navigate = useNavigate()

    useEffect(() => {
        if (orgCtx.orgId) runbooks.load(orgCtx.orgId)
    }, [orgCtx.orgId, runbooks])

    const toItem = (runbook: Runbook): RunbookListItem => ({
        id: runbook.id,
        name: runbook.name,
        runbook,
        children: runbook.children.map(toItem),
    })

    const listItems = runbooks.runbookRoots.map(toItem)
    const [expandedKeys, setExpandedKeys] = useState<Set<Key>>(new Set())
    const initializedExpansion = useRef(false)
    const draggedKey = useRef<Key>()

    useEffect(() => {
        if (initializedExpansion.current || runbooks.runbooks.length === 0) return
        setExpandedKeys(new Set(runbooks.runbooks.filter(runbook => runbook.children.length > 0).map(runbook => runbook.id)))
        initializedExpansion.current = true
    }, [runbooks.runbooks.length])

    const moveRunbook = (
        keys: Set<Key>,
        targetKey: Key,
        position: DropPosition,
    ) => {
        const sourceKey = keys.values().next().value
        const sourceRunbook = sourceKey === undefined ? undefined : runbooks.byId.get(sourceKey.toString())
        const targetRunbook = runbooks.byId.get(targetKey.toString())
        if (!sourceRunbook || !targetRunbook) return
        if (getRunbookDropOperation(sourceRunbook, targetRunbook, position) === 'cancel') return

        return runbooks.moveRunbook(sourceRunbook, targetRunbook, operationForPosition(position))
    }

    const {dragAndDropHooks} = useDragAndDrop<RunbookListItem>({
        onDragStart: event => {
            draggedKey.current = [...event.keys][0]
        },
        onDragEnd: () => {
            draggedKey.current = undefined
        },
        getItems: keys => [...keys].flatMap(key => {
            const runbook = runbooks.byId.get(key.toString())
            if (!runbook) return []

            return [{
                [Runbook.MimeType]: JSON.stringify(runbook.toSpec()),
                [`${Runbook.MimeType}/id/${key}`]: key.toString(),
                'text/plain': runbook.name,
            }]
        }),
        acceptedDragTypes: [Runbook.MimeType],
        onMove: event => moveRunbook(event.keys, event.target.key, event.target.dropPosition),
        getDropOperation(target, types) {
            if (target.type !== 'item') return 'cancel'
            if (!types.has(Runbook.MimeType)) return 'cancel'

            const sourceRunbook = draggedKey.current && runbooks.byId.get(draggedKey.current.toString())
            const targetRunbook = runbooks.byId.get(target.key.toString())
            if (!sourceRunbook || !targetRunbook) return 'cancel'

            return getRunbookDropOperation(sourceRunbook, targetRunbook, target.dropPosition)
        },
        renderDragPreview: items => <DragPreview items={items}/>,
    })

    const selectedKeys = workspaceCtx.activeRunbook ? new Set([workspaceCtx.activeRunbook.id]) : new Set<Key>()

    return <div className="sw-scroller h-full">
        <TreeGridList
            aria-label="Runbooks"
            selectionMode="single"
            selectedKeys={selectedKeys}
            expandedKeys={expandedKeys}
            onExpandedChange={keys => setExpandedKeys(new Set(keys))}
            initialList={listItems}
            dragAndDropHooks={dragAndDropHooks}
            onSelectionChange={keys => {
                if (keys === 'all' || keys.size === 0) return
                const key = keys.values().next().value
                const runbook = key === undefined ? null : runbooks.byId.get(key.toString()) ?? null
                workspaceCtx.setActiveRunbook(runbook)
                if (runbook) navigate(`/${runbook.orgId}/${runbook.workspaceId}/${runbook.id}`)
            }}
        >
            {(item, renderProps) => <RunbookTreeRow item={item} renderProps={renderProps}/>}
        </TreeGridList>
    </div>
}) as React.FunctionComponent
RunbookList.displayName = 'RunbookList'

const RunbookTreeRow = observer(({
    item,
    renderProps,
}: {
    item: RunbookListItem
    renderProps: TreeItemContentRenderProps
}) => {
    const [menuOpen, setMenuOpen] = useState(false)
    const docs = useDocStore()
    const workspaceCtx = useContext(WorkspaceContext)!

    useEffect(() => {
        if (!renderProps.isHovered) return
        const timer = setTimeout(() => docs.preLoad(item.runbook.doc), 300)
        return () => clearTimeout(timer)
    }, [docs, item.runbook.doc, renderProps.isHovered])

    const displayMenu = renderProps.isHovered || menuOpen

    return <div className="flex min-h-10 w-full items-center rounded px-1 hover:bg-zinc-200 dark:hover:bg-zinc-700">
        {renderProps.hasChildItems
            ? <SwButton
                aria-label={renderProps.isExpanded ? `Collapse ${item.name}` : `Expand ${item.name}`}
                variant="icon"
                slot="chevron"
            >
                <SwIcon
                    icon={IconChevronRight}
                    className={renderProps.isExpanded ? 'rotate-90' : ''}
                />
            </SwButton>
            : <span className="w-6"/>}
        <SwButton aria-label={`Drag ${item.name}`} variant="icon" slot="drag">
            <SwIcon icon={IconGripVertical} size={15}/>
        </SwButton>
        <span className="min-w-0 flex-1 truncate px-2 text-sm" title={item.name}>{item.name}</span>
        <RunbookItemMenu
            isHidden={!displayMenu}
            isOpen={menuOpen}
            onOpenChange={setMenuOpen}
            runbook={item.runbook}
            workspace={workspaceCtx}
        />
    </div>
})

export const DragPreview = ({items}: {items: DragItem[]}) =>
    <div className="flex max-w-[150px] items-center overflow-hidden rounded bg-purple-500 p-2 text-white">
        <span className="truncate text-sm">{items[0]['text/plain']}</span>
        <span className="ml-4 min-w-5 rounded bg-white text-center text-black">{items.length}</span>
    </div>
