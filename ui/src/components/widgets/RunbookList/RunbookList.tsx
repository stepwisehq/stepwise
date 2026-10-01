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
    IconFileText,
    IconGripVertical,
    IconListCheck,
} from '@tabler/icons-react'

import { OrgContext, RootContext, WorkspaceContext } from '../../../contexts.js'
import { SwButton } from '@/components/Button'
import { SwIcon } from '@/components/Icon/Icon'
import { TreeGridList } from '@/components/TreeGridList/TreeGridList'
import { Page, PageMoveOp } from '@/stores/Runbook'
import { useDocStore } from '@/stores/DocStore.js'
import { PageItemMenu } from './RunbookItemMenu.js'

interface PageListItem {
    id: string
    name: string
    page: Page
    children: PageListItem[]
}

export function getPageDropOperation(
    sourcePage: Page,
    targetPage: Page,
    dropPosition: DropPosition,
): 'move' | 'cancel' {
    if (sourcePage === targetPage) return 'cancel'
    if (targetPage.ancestors.includes(sourcePage)) return 'cancel'

    const targetDepth = targetPage.depth + (dropPosition === 'on' ? 1 : 0)
    if (sourcePage.subTreeDepth + targetDepth > 2) return 'cancel'

    if (dropPosition === 'before' && targetPage.prevousSibling === sourcePage) return 'cancel'
    if (dropPosition === 'after' && targetPage.nextSibling === sourcePage) return 'cancel'
    if (dropPosition === 'on' && sourcePage.parent === targetPage) return 'cancel'

    return 'move'
}

const operationForPosition = (position: DropPosition) =>
    position === 'on'
        ? PageMoveOp.InsertInto
        : position === 'before'
            ? PageMoveOp.InsertBefore
            : PageMoveOp.InsertAfter

export const PageList = observer(() => {
    const orgCtx = useContext(OrgContext)!
    const workspaceCtx = useContext(WorkspaceContext)!
    const rootStore = useContext(RootContext)!
    const pages = rootStore.pages
    const navigate = useNavigate()

    useEffect(() => {
        if (orgCtx.orgId) pages.load(orgCtx.orgId)
    }, [orgCtx.orgId, pages])

    const toItem = (page: Page): PageListItem => ({
        id: page.id,
        name: page.name,
        page,
        children: page.children.map(toItem),
    })

    const listItems = pages.pageRoots.map(toItem)
    const [expandedKeys, setExpandedKeys] = useState<Set<Key>>(new Set())
    const initializedExpansion = useRef(false)
    const draggedKey = useRef<Key>()

    useEffect(() => {
        if (initializedExpansion.current || pages.pages.length === 0) return
        setExpandedKeys(new Set(pages.pages.filter(page => page.children.length > 0).map(page => page.id)))
        initializedExpansion.current = true
    }, [pages.pages.length])

    const movePage = (
        keys: Set<Key>,
        targetKey: Key,
        position: DropPosition,
    ) => {
        const sourceKey = keys.values().next().value
        const sourcePage = sourceKey === undefined ? undefined : pages.byId.get(sourceKey.toString())
        const targetPage = pages.byId.get(targetKey.toString())
        if (!sourcePage || !targetPage) return
        if (getPageDropOperation(sourcePage, targetPage, position) === 'cancel') return

        return pages.movePage(sourcePage, targetPage, operationForPosition(position))
    }

    const {dragAndDropHooks} = useDragAndDrop<PageListItem>({
        onDragStart: event => {
            draggedKey.current = [...event.keys][0]
        },
        onDragEnd: () => {
            draggedKey.current = undefined
        },
        getItems: keys => [...keys].flatMap(key => {
            const page = pages.byId.get(key.toString())
            if (!page) return []

            return [{
                [Page.MimeType]: JSON.stringify(page.toSpec()),
                [`${Page.MimeType}/id/${key}`]: key.toString(),
                'text/plain': page.name,
            }]
        }),
        acceptedDragTypes: [Page.MimeType],
        onMove: event => movePage(event.keys, event.target.key, event.target.dropPosition),
        getDropOperation(target, types) {
            if (target.type !== 'item') return 'cancel'
            if (!types.has(Page.MimeType)) return 'cancel'

            const sourcePage = draggedKey.current && pages.byId.get(draggedKey.current.toString())
            const targetPage = pages.byId.get(target.key.toString())
            if (!sourcePage || !targetPage) return 'cancel'

            return getPageDropOperation(sourcePage, targetPage, target.dropPosition)
        },
        renderDragPreview: items => <DragPreview items={items}/>,
    })

    const selectedKeys = workspaceCtx.activePage ? new Set([workspaceCtx.activePage.id]) : new Set<Key>()

    return <div className="sw-scroller h-full">
        <TreeGridList
            aria-label="Pages"
            selectionMode="single"
            selectedKeys={selectedKeys}
            expandedKeys={expandedKeys}
            onExpandedChange={keys => setExpandedKeys(new Set(keys))}
            initialList={listItems}
            dragAndDropHooks={dragAndDropHooks}
            onSelectionChange={keys => {
                if (keys === 'all' || keys.size === 0) return
                const key = keys.values().next().value
                const page = key === undefined ? null : pages.byId.get(key.toString()) ?? null
                workspaceCtx.setActivePage(page)
                if (page) navigate(`/${page.orgId}/${page.workspaceId}/${page.id}`)
            }}
        >
            {(item, renderProps) => <PageTreeRow item={item} renderProps={renderProps}/>}
        </TreeGridList>
    </div>
}) as React.FunctionComponent
PageList.displayName = 'PageList'

const PageTreeRow = observer(({
    item,
    renderProps,
}: {
    item: PageListItem
    renderProps: TreeItemContentRenderProps
}) => {
    const [menuOpen, setMenuOpen] = useState(false)
    const docs = useDocStore()
    const workspaceCtx = useContext(WorkspaceContext)!

    useEffect(() => {
        if (!renderProps.isHovered) return
        const timer = setTimeout(() => docs.preLoad(item.page.doc), 300)
        return () => clearTimeout(timer)
    }, [docs, item.page.doc, renderProps.isHovered])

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
        <SwIcon icon={item.page.isRunbook ? IconListCheck : IconFileText} size={16}/>
        <span className="min-w-0 flex-1 truncate px-2 text-sm" title={item.name}>{item.name}</span>
        <PageItemMenu
            isHidden={!displayMenu}
            isOpen={menuOpen}
            onOpenChange={setMenuOpen}
            page={item.page}
            workspace={workspaceCtx}
        />
    </div>
})

export const DragPreview = ({items}: {items: DragItem[]}) =>
    <div className="flex max-w-[150px] items-center overflow-hidden rounded bg-purple-500 p-2 text-white">
        <span className="truncate text-sm">{items[0]['text/plain']}</span>
        <span className="ml-4 min-w-5 rounded bg-white text-center text-black">{items.length}</span>
    </div>
