import { RoutePath } from '@/routePaths'
import { useContext, useState } from 'react'
import DOMPurify from 'dompurify'
import parse from 'html-react-parser'
import {
    ComboBox as AriaComboBox,
    ComboBoxProps,
    Dialog,
    DialogTrigger,
    Label,
    ListBox,
    ListBoxItem,
    Text,
} from 'react-aria-components'
import { useAsyncList } from 'react-stately'
import { IconSearch } from '@tabler/icons-react'
import { useNavigate } from '@tanstack/react-router'

import { OrgContext, useWorkspaceCtx } from '@/contexts'
import { usePageCtx } from '@/stores/Page'
import { SwButton } from '../..'
import { SwIcon } from '../../Icon/Icon'
import { SwPopover } from '../../Popover/Popover'
import { SwInput } from '../../TextField/Input'
import '@/components/Select/Select.css'

interface PageSearchProps extends Omit<ComboBoxProps<SearchResult>, 'children'> {
    onPageSelected?: () => void
}

interface SwComboBoxProps<T extends object>
    extends Omit<ComboBoxProps<T>, 'children'> {
    label?: string
    description?: string | null
    errorMessage?: string | null
    isLoading?: boolean
    children: (item: T) => React.ReactNode
}

export interface SearchResult {
    id: string
    orgId: number
    workspaceId: number
    name: string
    preview: string
    isRunbook: boolean
    similarity?: number | null
}

export function PageSearchBar(props: PageSearchProps) {
    const [isOpen, setIsOpen] = useState(false)

    return <DialogTrigger isOpen={isOpen} onOpenChange={setIsOpen}>
        <SwButton
            aria-label="Search pages"
            className="h-8 w-full max-w-none justify-start border-control-border bg-surface text-content"
        >
            <SwIcon icon={IconSearch}/>
            <span className="truncate text-content-muted">Search pages</span>
        </SwButton>
        <SwPopover
            offset={4}
            className="box-border w-[var(--trigger-width)] max-w-[calc(100vw-2rem)] p-2"
        >
            <Dialog aria-label="Search pages" className="outline-hidden">
                <PageSearch {...props} onPageSelected={() => setIsOpen(false)}/>
            </Dialog>
        </SwPopover>
    </DialogTrigger>
}

export function PageSearch({onPageSelected, ...props}: PageSearchProps) {
    const orgCtx = useContext(OrgContext)
    const workspaceCtx = useWorkspaceCtx()
    const pages = usePageCtx()
    const navigate = useNavigate()

    const list = useAsyncList<SearchResult>({
        async load({filterText, signal}) {
            if (signal.aborted) return {items: []}
            const query = filterText ?? ''

            await new Promise<void>(resolve => {
                const finish = () => {
                    clearTimeout(timer)
                    signal.removeEventListener('abort', finish)
                    resolve()
                }
                const timer = setTimeout(finish, 250)
                signal.addEventListener('abort', finish, {once: true})
            })
            if (signal.aborted || !query.trim()) return {items: []}

            const results = await pages.search(orgCtx!.orgId!, query, signal)

            return {
                items: results.map(result => ({
                    id: result.pageId,
                    orgId: result.orgId,
                    workspaceId: result.workspaceId,
                    name: result.name,
                    preview: result.text,
                    isRunbook: result.isRunbook,
                    similarity: result.similarity,
                })),
            }
        },
    })

    return <PageSearchComboBox
        key={workspaceCtx.activePage?.id}
        {...props}
        items={list.items}
        inputValue={list.filterText}
        onInputChange={list.setFilterText}
        isLoading={list.loadingState === 'loading' || list.loadingState === 'filtering'}
        onSelectionChange={key => {
            if (!key) return
            const page = list.getItem(key)
            if (!page) return

            workspaceCtx.loadActivePage(page.id)
            list.setFilterText('')
            navigate({to: RoutePath.EditPage, params: {org: String(page.orgId), workspace: String(page.workspaceId), page: page.id}})
            onPageSelected?.()
        }}
    />
}

export function PageSearchComboBox(props: Omit<SwComboBoxProps<SearchResult>, 'children'>) {
    return <SwComboBox {...props}>
        {item => <ListBoxItem
            id={item.id}
            textValue={item.name}
            className={({isFocused}) => `my-item cursor-pointer ${isFocused ? 'focused' : ''}`}
        >
            <div className="flex items-center gap-2 text-lg">
                <span>{item.name}</span>
                <span className="text-xs text-content-muted">{item.isRunbook ? 'Runbook' : 'Document'}</span>
                {item.similarity != null && <span className="ml-auto text-xs tabular-nums text-content-muted">
                    {Math.round(item.similarity * 100)}% match
                </span>}
            </div>
            <div className="text-sm">
                {parse(DOMPurify.sanitize(item.preview, {ALLOWED_TAGS: ['b']}))}
            </div>
        </ListBoxItem>}
    </SwComboBox>
}

export function SwComboBox<T extends object>({
    label = 'Search pages',
    description,
    errorMessage,
    children,
    isLoading = false,
    items,
    defaultItems,
    autoFocus = true,
    ...comboBoxProps
}: SwComboBoxProps<T>) {
    return <AriaComboBox
        {...comboBoxProps}
        items={items}
        defaultItems={defaultItems}
        autoFocus={autoFocus}
        allowsEmptyCollection
        className="w-full"
    >
        <Label className="sr-only">{label}</Label>
        <SwInput placeholder="Search by title and content"/>
        {description && <Text slot="description">{description}</Text>}
        {errorMessage && <Text slot="errorMessage">{errorMessage}</Text>}
        <SwPopover isNonModal className="box-border w-[var(--trigger-width)] p-2">
            <ListBox
                className="max-h-80 overflow-y-auto"
                renderEmptyState={() => (
                    <div className="p-2 text-sm text-content-muted" role="status">
                        {isLoading ? 'Searching…' : 'No pages found'}
                    </div>
                )}
            >
                {children}
            </ListBox>
        </SwPopover>
    </AriaComboBox>
}
