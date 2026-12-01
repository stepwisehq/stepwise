import { forwardRef, useEffect, useMemo, useRef, useState } from 'react'
import { HttpAgent } from '@ag-ui/client'
import { useAgUiRuntime } from '@assistant-ui/react-ag-ui'
import {
    AssistantRuntimeProvider, ComposerPrimitive, MessagePrimitive, ThreadPrimitive,
    useAui, useAssistantTool, type ToolCallMessagePartComponent,
} from '@assistant-ui/react'
import { MarkdownTextPrimitive } from '@assistant-ui/react-markdown'
import { IconPlus, IconSend, IconSquare, IconX } from '@tabler/icons-react'
import { SwButton, type SwButtonProps } from '@/components/Button'
import { Icon } from '@/components/Icon'
import { fieldStyles } from '@/components/TextField/Input'
import { useRootStore } from '@/hooks/useStores'
import { createAssistantTools } from './assistantTools'
import './AssistantPanel.css'

export function AssistantPanel({ orgId, open, onClose }: { orgId: number, open: boolean, onClose: () => void }) {
    const root = useRootStore()
    const [error, setError] = useState<string | null>(null)
    const agent = useMemo(() => new HttpAgent({
        url: '/api/assistant',
        headers: { 'x-sw-org-id': String(orgId) },
        fetch: async (url, options) => {
            setError(null)
            const response = await fetch(url, { ...options, credentials: 'same-origin' })
            if (response.status === 401) root.sw.onUnauthorized?.()
            if (!response.ok) throw new Error(response.status === 403
                ? 'You do not have access to this organization.'
                : 'The assistant is unavailable. Please try again.')
            return response
        },
    }), [orgId, root])
    const runtime = useAgUiRuntime({
        agent,
        onError: () => setError('The assistant could not finish. Try again or start a new chat.'),
    })

    return <AssistantRuntimeProvider runtime={runtime}>
        <StoreTools orgId={orgId} />
        <AssistantThread open={open} onClose={onClose} error={error} onNewChat={() => setError(null)} />
    </AssistantRuntimeProvider>
}

export function AssistantThread({ open, onClose, error, onNewChat }: {
    open: boolean, onClose: () => void, error?: string | null, onNewChat?: () => void,
}) {
    const aui = useAui()
    const input = useRef<HTMLTextAreaElement>(null)

    useEffect(() => { if (open) input.current?.focus() }, [open])

    return <aside id="assistant-panel" className="assistant-panel" aria-label="Assistant" hidden={!open}>
        <header className="flex items-center gap-2 border-b border-control-border px-4 py-3">
            <strong className="flex-1">Assistant</strong>
            <SwButton variant="link" onPress={() => {
                aui.thread().cancelRun()
                aui.thread().reset()
                onNewChat?.()
                input.current?.focus()
            }}><Icon icon={IconPlus} />New chat</SwButton>
            <SwButton variant="icon" aria-label="Close assistant" onPress={onClose}><Icon icon={IconX} /></SwButton>
        </header>
        <ThreadPrimitive.Root className="assistant-thread">
            <ThreadPrimitive.Viewport className="assistant-messages sw-scroller--slim">
                <ThreadPrimitive.Empty>
                    <div className="assistant-welcome">
                        <h2>How can I help?</h2>
                        <p>Find answers in published pages, navigate, or make text edits in your document.</p>
                        <ThreadPrimitive.Suggestion prompt="What page am I looking at?" send asChild>
                            <AssistantActionButton appearance="outline">What am I looking at?</AssistantActionButton>
                        </ThreadPrimitive.Suggestion>
                    </div>
                </ThreadPrimitive.Empty>
                <ThreadPrimitive.Messages components={{ UserMessage, AssistantMessage }} />
            </ThreadPrimitive.Viewport>
            {error && <p role="alert" className="assistant-error">{error}</p>}
            <ComposerPrimitive.Root className="assistant-composer">
                <ComposerPrimitive.Input ref={input} aria-label="Message assistant" placeholder="Ask about your pages…" rows={2}
                    className={fieldStyles({ className: 'sw-scroller--slim min-w-0 flex-1 resize-none border-0 bg-transparent px-1 focus-visible:outline-none focus-visible:ring-0' })} />
                <ThreadPrimitive.If running={false}>
                    <ComposerPrimitive.Send asChild>
                        <AssistantActionButton variant="primary"><Icon icon={IconSend} />Send</AssistantActionButton>
                    </ComposerPrimitive.Send>
                </ThreadPrimitive.If>
                <ThreadPrimitive.If running>
                    <ComposerPrimitive.Cancel asChild>
                        <AssistantActionButton variant="secondary"><Icon icon={IconSquare} />Stop</AssistantActionButton>
                    </ComposerPrimitive.Cancel>
                </ThreadPrimitive.If>
            </ComposerPrimitive.Root>
            <p className="assistant-note">Experimental edits use Edit mode and can be undone in the document. Chat clears when you reload.</p>
        </ThreadPrimitive.Root>
    </aside>
}

// assistant-ui supplies native disabled props; React Aria owns the interaction state.
const AssistantActionButton = forwardRef<HTMLButtonElement, SwButtonProps & { disabled?: boolean }>(
    ({ disabled, isDisabled, ...props }, ref) => <SwButton {...props} ref={ref} isDisabled={disabled || isDisabled} />,
)

function StoreTools({ orgId }: { orgId: number }) {
    const root = useRootStore()
    const tools = useMemo(() => createAssistantTools(root, orgId), [root, orgId])
    useAssistantTool(tools.context)
    useAssistantTool(tools.editorContext)
    useAssistantTool(tools.replaceDocumentText)
    useAssistantTool(tools.openPage)
    useAssistantTool(tools.openWorkspace)
    return null
}

function UserMessage() {
    return <MessagePrimitive.Root className="assistant-message assistant-user">
        <MessagePrimitive.Parts />
    </MessagePrimitive.Root>
}

function AssistantMessage() {
    return <MessagePrimitive.Root className="assistant-message">
        <MessagePrimitive.Parts components={{ Text: MarkdownText, tools: { Fallback: ToolStatus } }} />
        <MessagePrimitive.Error><p role="alert" className="assistant-error">The response could not be completed. Please try again.</p></MessagePrimitive.Error>
    </MessagePrimitive.Root>
}

function MarkdownText() {
    return <MarkdownTextPrimitive />
}

const toolLabels: Record<string, string> = {
    search_pages: 'Search pages', get_page: 'Read page', get_app_context: 'Read app context',
    open_page: 'Open page', open_workspace: 'Switch workspace',
    get_editor_context: 'Read cursor and selection', replace_document_text: 'Edit document text',
}

const ToolStatus: ToolCallMessagePartComponent = ({ toolName, status, isError }) =>
    <div className="assistant-tool" role="status">
        {toolLabels[toolName] ?? toolName} · {isError ? 'Failed' : status.type === 'complete' ? 'Done' : status.type === 'incomplete' ? 'Stopped' : 'Working…'}
    </div>
