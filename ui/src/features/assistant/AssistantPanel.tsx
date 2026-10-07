import { useEffect, useMemo, useRef, useState } from 'react'
import { HttpAgent } from '@ag-ui/client'
import { useAgUiRuntime } from '@assistant-ui/react-ag-ui'
import {
    AssistantRuntimeProvider, ComposerPrimitive, MessagePrimitive, ThreadPrimitive,
    useAssistantTool, type ToolCallMessagePartComponent,
} from '@assistant-ui/react'
import { MarkdownTextPrimitive } from '@assistant-ui/react-markdown'
import { useRootStore } from '@/hooks/useStores'
import { createAssistantTools } from './assistantTools'
import './AssistantPanel.css'

export function AssistantPanel({ orgId, open, onClose }: { orgId: number, open: boolean, onClose: () => void }) {
    const root = useRootStore()
    const [error, setError] = useState<string | null>(null)
    const input = useRef<HTMLTextAreaElement>(null)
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

    useEffect(() => { if (open) input.current?.focus() }, [open])

    return <AssistantRuntimeProvider runtime={runtime}>
        <StoreTools orgId={orgId} />
        <aside id="assistant-panel" className="assistant-panel" aria-label="Assistant" hidden={!open}>
            <header className="assistant-header">
                <strong>Assistant</strong>
                <button type="button" onClick={async () => {
                    await runtime.thread.cancelRun()
                    runtime.thread.reset()
                    setError(null)
                }}>New chat</button>
                <button type="button" aria-label="Close assistant" onClick={onClose}>×</button>
            </header>
            <ThreadPrimitive.Root className="assistant-thread">
                <ThreadPrimitive.Viewport className="assistant-messages">
                    <ThreadPrimitive.Empty>
                        <div className="assistant-welcome">
                            <h2>How can I help?</h2>
                            <p>Find answers in your published pages or ask me to take you somewhere.</p>
                            <ThreadPrimitive.Suggestion prompt="What page am I looking at?" send>What am I looking at?</ThreadPrimitive.Suggestion>
                        </div>
                    </ThreadPrimitive.Empty>
                    <ThreadPrimitive.Messages components={{ UserMessage, AssistantMessage }} />
                </ThreadPrimitive.Viewport>
                {error && <p role="alert" className="assistant-error">{error}</p>}
                <ComposerPrimitive.Root className="assistant-composer">
                    <ComposerPrimitive.Input ref={input} aria-label="Message assistant" placeholder="Ask about your pages…" rows={2} />
                    <ThreadPrimitive.If running={false}><ComposerPrimitive.Send>Send</ComposerPrimitive.Send></ThreadPrimitive.If>
                    <ThreadPrimitive.If running><ComposerPrimitive.Cancel>Stop</ComposerPrimitive.Cancel></ThreadPrimitive.If>
                </ComposerPrimitive.Root>
                <p className="assistant-note">Answers use published pages. Chat clears when you reload.</p>
            </ThreadPrimitive.Root>
        </aside>
    </AssistantRuntimeProvider>
}

function StoreTools({ orgId }: { orgId: number }) {
    const root = useRootStore()
    const tools = useMemo(() => createAssistantTools(root, orgId), [root, orgId])
    useAssistantTool(tools.context)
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
}

const ToolStatus: ToolCallMessagePartComponent = ({ toolName, status, isError }) =>
    <div className="assistant-tool" role="status">
        {toolLabels[toolName] ?? toolName} · {isError ? 'Failed' : status.type === 'complete' ? 'Done' : status.type === 'incomplete' ? 'Stopped' : 'Working…'}
    </div>
