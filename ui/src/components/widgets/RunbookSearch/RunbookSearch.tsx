import { useContext } from 'react'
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
import { useNavigate } from 'react-router-dom'

import { OrgContext, useWorkspaceCtx } from '@/contexts'
import { useRunbookCtx } from '@/stores/Runbook'
import { SwButton } from '../..'
import { SwIcon } from '../../Icon/Icon'
import { SwPopover } from '../../Popover/Popover'
import { SwInput } from '../../TextField/Input'
import '@/components/Select/Select.css'

type RunbookSearchProps = Omit<ComboBoxProps<SearchResult>, 'children'>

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
}

export function RunbookSearchBar(props: RunbookSearchProps) {
    return <DialogTrigger>
        <SwButton
            aria-label="Search runbooks"
            className="h-8 w-full max-w-none justify-start border-gray-300 bg-white text-content dark:border-gray-900"
        >
            <SwIcon icon={IconSearch}/>
            <span className="truncate text-content-muted">Search runbooks</span>
        </SwButton>
        <SwPopover
            offset={4}
            className="box-border w-[var(--trigger-width)] max-w-[calc(100vw-2rem)] p-2"
        >
            <Dialog aria-label="Search runbooks" className="outline-hidden">
                <RunbookSearch {...props}/>
            </Dialog>
        </SwPopover>
    </DialogTrigger>
}

export function RunbookSearch(props: RunbookSearchProps) {
    const orgCtx = useContext(OrgContext)
    const workspaceCtx = useWorkspaceCtx()
    const runbooks = useRunbookCtx()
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

            const results = await runbooks.search(orgCtx!.orgId!, query, signal)

            return {
                items: results.map(result => ({
                    id: result.runbookId,
                    orgId: result.orgId,
                    workspaceId: result.workspaceId,
                    name: result.name,
                    preview: result.text,
                })),
            }
        },
    })

    return <RunbookSearchComboBox
        key={workspaceCtx.activeRunbook?.id}
        {...props}
        items={list.items}
        inputValue={list.filterText}
        onInputChange={list.setFilterText}
        isLoading={list.loadingState === 'loading' || list.loadingState === 'filtering'}
        onSelectionChange={key => {
            if (!key) return
            const runbook = list.getItem(key)
            if (!runbook) return

            workspaceCtx.loadActiveRunbook(runbook.id)
            list.setFilterText('')
            navigate(`/${runbook.orgId}/${runbook.workspaceId}/${runbook.id}`)
        }}
    />
}

export function RunbookSearchComboBox(props: Omit<SwComboBoxProps<SearchResult>, 'children'>) {
    return <SwComboBox {...props}>
        {item => <ListBoxItem
            id={item.id}
            textValue={item.name}
            className={({isFocused}) => `my-item cursor-pointer ${isFocused ? 'focused' : ''}`}
        >
            <div className="text-lg">{item.name}</div>
            <div className="text-sm">
                {parse(DOMPurify.sanitize(item.preview, {ALLOWED_TAGS: ['b']}))}
            </div>
        </ListBoxItem>}
    </SwComboBox>
}

export function SwComboBox<T extends object>({
    label = 'Search runbooks',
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
                        {isLoading ? 'Searching…' : 'No runbooks found'}
                    </div>
                )}
            >
                {children}
            </ListBox>
        </SwPopover>
    </AriaComboBox>
}
