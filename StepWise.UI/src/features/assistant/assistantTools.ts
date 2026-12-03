import { RoutePath } from '@/routePaths'
import { z } from 'zod'
import { nanoid } from 'nanoid'
import type { EditorState } from 'prosemirror-state'
import type { Node } from 'prosemirror-model'
import { closeHistory } from 'prosemirror-history'
import type { RootStore } from '@/stores/Root'

export function createAssistantTools(root: RootStore, orgId: number) {
    const { sw, workspaceCtx: workspace, app } = root
    let editContext: { id: string, editor: NonNullable<typeof workspace.editor>, state: EditorState } | undefined

    function ensureCurrentSession(signal: AbortSignal) {
        signal.throwIfAborted()
        if (root.orgCtx.orgId !== orgId || !root.auth.user)
            throw new Error('The active session changed. Start a new conversation.')
    }

    function getEditor() {
        const editor = workspace.editor
        if (app.screen !== 'page' || workspace.view !== 'Page' || !editor || editor.tipTap.isDestroyed
            || editor.doc.orgId !== orgId || editor.doc.id !== workspace.activeDoc?.id
            || workspace.activePage?.workspaceId !== workspace.activeWorkspaceId)
            throw new Error('No active document editor. Open a page first.')
        return editor
    }

    function describeNode(node: Node, position: number) {
        return {
            type: node.type.name, from: position, to: position + node.nodeSize,
            ...(node.isLeaf ? {} : { contentFrom: position + 1, contentTo: position + node.nodeSize - 1 }),
            attrs: node.attrs,
            ...(node.isText ? { text: node.text, marks: node.marks.map(mark => mark.toJSON()) } : {}),
        }
    }

    return {
        editorContext: {
            toolName: 'get_editor_context',
            description: 'Read the live document cursor/selection and a flat list of document nodes, including unpublished text. The editor remembers the selection while chatting. Nodes include from/to positions; non-leaf nodes also have contentFrom/contentTo for editing their contents while keeping their structure. Call before each edit. Positions are ProseMirror offsets, not plain-text indexes.',
            parameters: z.object({}),
            execute: async (_: Record<string, never>, { abortSignal }: { abortSignal: AbortSignal }) => {
                ensureCurrentSession(abortSignal)
                const editor = getEditor()
                const state = editor.tipTap.state
                editContext = { id: nanoid(), editor, state }
                const { from, to, anchor, head, empty, $head } = state.selection
                const nodes: ReturnType<typeof describeNode>[] = []
                state.doc.descendants((node, position) => { nodes.push(describeNode(node, position)) })
                return {
                    contextId: editContext.id,
                    page: { id: workspace.activePage!.id, name: workspace.activePage!.name },
                    documentId: editor.doc.id,
                    editable: workspace.mode === 'Write' && editor.isEditable,
                    selection: { from, to, anchor, head, empty, text: state.doc.textBetween(from, to, '\n', '\ufffc') },
                    cursorAncestors: Array.from({ length: $head.depth }, (_, index) => $head.before(index + 1)),
                    document: { size: state.doc.content.size, nodes },
                }
            },
        },
        replaceDocumentText: {
            toolName: 'replace_document_text',
            description: 'Insert, replace, or delete plain text at any document range after an explicit user request. Use contextId and ProseMirror positions from get_editor_context. Positions must be JSON integers, not strings. The range is [from, to): equal positions insert, empty text deletes. Use a node’s contentFrom/contentTo to replace its contents while preserving its type and attributes. Insert at document.size to append a new text block, without a leading newline. Text is literal, not Markdown or HTML; newlines do not split existing blocks. Uses normal editor collaboration and undo; does not publish. Read fresh context after every edit because positions change.',
            parameters: z.object({
                contextId: z.string(),
                from: z.number().int().nonnegative(),
                to: z.number().int().nonnegative(),
                text: z.string(),
            }),
            execute: async ({ contextId, from, to, text }: { contextId: string, from: number, to: number, text: string }, { abortSignal }: { abortSignal: AbortSignal }) => {
                ensureCurrentSession(abortSignal)
                const editor = getEditor()
                if (workspace.mode !== 'Write' || !editor.isEditable)
                    throw new Error('The document is read-only. Ask the user to enter Edit mode first.')
                const state = editor.tipTap.state
                if (!editContext || editContext.id !== contextId || editContext.editor !== editor
                    || editContext.state.doc !== state.doc || !editContext.state.selection.eq(state.selection))
                    throw new Error('Editor context changed. Read get_editor_context again before editing.')
                if (to < from || to > state.doc.content.size)
                    throw new Error('Invalid document range. Use positions from get_editor_context.')
                const previousText = state.doc.textBetween(from, to, '\n', '\ufffc')
                editContext = undefined
                editor.tipTap.view.dispatch(closeHistory(state.tr).insertText(text, from, to))
                // Keep subsequent typing in its own undo event too, without moving focus out of chat.
                editor.tipTap.view.dispatch(closeHistory(editor.tipTap.state.tr))
                return { applied: true, documentId: editor.doc.id, previousText, text }
            },
        },
        context: {
            toolName: 'get_app_context',
            description: 'Get the current screen, workspace, page, and available workspaces. Does not read page content.',
            parameters: z.object({}),
            execute: async (_: Record<string, never>, { abortSignal }: { abortSignal: AbortSignal }) => {
                ensureCurrentSession(abortSignal)
                const { data: workspaces } = await sw.workspaceList({ org: orgId }, { signal: abortSignal })
                ensureCurrentSession(abortSignal)
                const page = workspace.activeDoc && workspace.activePage?.workspaceId === workspace.activeWorkspaceId
                    ? workspace.activePage : null
                return {
                    screen: app.screen,
                    workspaceId: workspace.activeWorkspaceId,
                    mode: workspace.mode,
                    page: page ? { id: page.id, name: page.name, isRunbook: page.isRunbook } : null,
                    workspaces: workspaces.map(({ id, name }) => ({ id, name })),
                }
            },
        },
        openPage: {
            toolName: 'open_page',
            description: 'Open an accessible page in reading mode when the user asks to navigate. Use a page ID from search_pages or get_app_context.',
            parameters: z.object({ pageId: z.uuid() }),
            execute: async ({ pageId }: { pageId: string }, { abortSignal }: { abortSignal: AbortSignal }) => {
                ensureCurrentSession(abortSignal)
                const { data } = await sw.pageGet({ orgId, pageId }, { signal: abortSignal })
                ensureCurrentSession(abortSignal)
                const [page] = root.pages.add(data)
                workspace.setActivePage(page)
                app.setScreen('page')
                await app.router.navigate({to: RoutePath.EditPage, params: {org: String(orgId), workspace: String(page.workspaceId), page: page.id}})
                return { opened: true, pageId: page.id, name: page.name }
            },
        },
        openWorkspace: {
            toolName: 'open_workspace',
            description: 'Open an accessible workspace when the user asks to switch workspaces. Use an ID returned by get_app_context.',
            parameters: z.object({ workspaceId: z.number().int().positive() }),
            execute: async ({ workspaceId }: { workspaceId: number }, { abortSignal }: { abortSignal: AbortSignal }) => {
                ensureCurrentSession(abortSignal)
                const { data } = await sw.workspaceList({ org: orgId }, { signal: abortSignal })
                ensureCurrentSession(abortSignal)
                const target = data.find(workspace => workspace.id === workspaceId)
                if (!target) throw new Error('Workspace is unavailable.')
                workspace.setActiveWorkspace(target.id)
                workspace.setActivePage(null)
                app.setScreen('page')
                await app.router.navigate({to: RoutePath.EditPage, params: {org: String(orgId), workspace: String(target.id), page: undefined}})
                return { opened: true, workspaceId: target.id, name: target.name }
            },
        },
    }
}
