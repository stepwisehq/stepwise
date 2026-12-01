import { describe, expect, it, vi } from 'vitest'
import { z } from 'zod'
import { schema } from 'prosemirror-schema-basic'
import { EditorState, TextSelection, type Transaction } from 'prosemirror-state'
import { history, undo } from 'prosemirror-history'
import type { RootStore } from '@/stores/Root'
import { createAssistantTools } from './assistantTools'

const context = () => ({ abortSignal: new AbortController().signal })

function setup() {
    const original = schema.node('doc', null, [
        schema.node('heading', { level: 2 }, schema.text('Old heading')),
        schema.node('paragraph', null, schema.text('Keep this paragraph.')),
    ])
    let state = EditorState.create({ doc: original, selection: TextSelection.create(original, 5), plugins: [history()] })
    const dispatch = vi.fn((tr: Transaction) => { state = state.apply(tr) })
    const editor = {
        doc: { id: 'doc-a', orgId: 1 }, isEditable: true,
        tipTap: { get state() { return state }, isDestroyed: false, view: { dispatch } },
    }
    const root = {
        orgCtx: { orgId: 1 }, auth: { user: {} }, app: { screen: 'page' },
        workspaceCtx: {
            editor, mode: 'Write', view: 'Page', activeDoc: { id: 'doc-a' },
            activePage: { id: 'page-a', name: 'Guide', workspaceId: 10 }, activeWorkspaceId: 10,
        },
    }
    const tools = createAssistantTools(root as unknown as RootStore, 1)
    const read = () => tools.editorContext.execute({}, context())
    const replace = async (contextId: string, from: number, to: number, text: string, executionContext = context()) =>
        tools.replaceDocumentText.execute(tools.replaceDocumentText.parameters.parse({ contextId, from, to, text }), executionContext)
    return { root, editor, original, dispatch, read, replace, tools }
}

describe('assistant editor tools', () => {
    it('reads the live cursor and containing heading', async () => {
        const { read, editor, dispatch } = setup()
        dispatch(editor.tipTap.state.tr.setSelection(TextSelection.create(editor.tipTap.state.doc, 2, 4)))
        expect(await read()).toMatchObject({
            contextId: expect.any(String), page: { id: 'page-a', name: 'Guide' }, documentId: 'doc-a', editable: true,
            selection: { from: 2, to: 4, anchor: 2, head: 4, empty: false, text: 'ld' },
            cursorAncestors: [0],
            document: { size: 35, nodes: [
                { type: 'heading', attrs: { level: 2 }, from: 0, to: 13, contentFrom: 1, contentTo: 12 },
                { type: 'text', text: 'Old heading', from: 1, to: 12, attrs: {}, marks: [] },
                { type: 'paragraph', attrs: {}, from: 13, to: 35, contentFrom: 14, contentTo: 34 },
                { type: 'text', text: 'Keep this paragraph.', from: 14, to: 34, attrs: {}, marks: [] },
            ] },
        })
    })

    it('renames a heading, preserves structure, and separates the edit from typing in undo history', async () => {
        const { read, replace, editor, dispatch, original } = setup()
        dispatch(editor.tipTap.state.tr.insertText('!', 12))
        const before = editor.tipTap.state.doc
        const { contextId } = await read()
        expect(await replace(contextId, 1, 13, 'New heading')).toMatchObject({ applied: true, previousText: 'Old heading!' })
        expect(editor.tipTap.state.doc.toJSON()).toEqual({
            type: 'doc', content: [
                { type: 'heading', attrs: { level: 2 }, content: [{ type: 'text', text: 'New heading' }] },
                original.child(1).toJSON(),
            ],
        })
        dispatch(editor.tipTap.state.tr.insertText('?', 12))
        expect(undo(editor.tipTap.state, dispatch)).toBe(true)
        expect(editor.tipTap.state.doc.firstChild!.textContent).toBe('New heading')
        expect(undo(editor.tipTap.state, dispatch)).toBe(true)
        expect(editor.tipTap.state.doc.eq(before)).toBe(true)
        expect(undo(editor.tipTap.state, dispatch)).toBe(true)
        expect(editor.tipTap.state.doc.eq(original)).toBe(true)
        await expect(replace(contextId, 1, 12, 'Again')).rejects.toThrow('context changed')
    })

    it('replaces only selected text, treats markup literally, and can delete text', async () => {
        const { read, replace, editor, dispatch } = setup()
        dispatch(editor.tipTap.state.tr.setSelection(TextSelection.create(editor.tipTap.state.doc, 1, 4)))
        await replace((await read()).contextId, 1, 4, '<b>New</b>')
        expect(editor.tipTap.state.doc.firstChild!.textContent).toBe('<b>New</b> heading')
        await replace((await read()).contextId, 1, 19, '')
        expect(editor.tipTap.state.doc.firstChild!.type.name).toBe('heading')
        expect(editor.tipTap.state.doc.firstChild!.textContent).toBe('')
    })

    it('inserts at a cursor and preserves surrounding text and marks', async () => {
        const { read, replace, editor, dispatch } = setup()
        dispatch(editor.tipTap.state.tr.addMark(1, 12, schema.marks.strong.create()))
        await replace((await read()).contextId, 5, 5, 'new ')
        expect(editor.tipTap.state.doc.firstChild!.toJSON()).toEqual({
            type: 'heading', attrs: { level: 2 }, content: [{ type: 'text', marks: [{ type: 'strong' }], text: 'Old new heading' }],
        })
    })

    it('appends text as a new paragraph at the document boundary', async () => {
        const { read, replace, editor, dispatch, original } = setup()
        await replace((await read()).contextId, 35, 35, 'New paragraph.')
        expect(editor.tipTap.state.doc.toJSON()).toEqual({ type: 'doc', content: [
            ...original.toJSON().content,
            { type: 'paragraph', content: [{ type: 'text', text: 'New paragraph.' }] },
        ] })
        expect(undo(editor.tipTap.state, dispatch)).toBe(true)
        expect(editor.tipTap.state.doc.eq(original)).toBe(true)
    })

    it('advertises integer positions in the tool JSON schema', () => {
        const { tools } = setup()
        expect(z.toJSONSchema(tools.replaceDocumentText.parameters)).toMatchObject({
            properties: {
                from: { type: 'integer', minimum: 0 },
                to: { type: 'integer', minimum: 0 },
            },
            required: ['contextId', 'from', 'to', 'text'],
        })
    })

    it('rejects numeric strings for position arguments', () => {
        const { tools } = setup()
        expect(tools.replaceDocumentText.parameters.safeParse({
            contextId: 'context', from: '131', to: '131', text: 'Wrong edit',
        }).success).toBe(false)
    })

    it.each(['document', 'selection', 'editor', 'token'] as const)('rejects stale %s context', async change => {
        const { read, replace, editor, dispatch, root } = setup()
        let { contextId } = await read()
        if (change === 'document') dispatch(editor.tipTap.state.tr.insertText('Updated ', 14))
        if (change === 'selection') dispatch(editor.tipTap.state.tr.setSelection(TextSelection.create(editor.tipTap.state.doc, 14)))
        if (change === 'editor') root.workspaceCtx.editor = { ...editor }
        if (change === 'token') contextId = 'invented'
        const before = editor.tipTap.state.doc
        await expect(replace(contextId, 1, 12, 'Wrong edit')).rejects.toThrow('context changed')
        expect(editor.tipTap.state.doc).toBe(before)
    })

    it.each(['Read', 'Execute'])('rejects edits in %s mode even with an editable editor', async mode => {
        const { read, replace, root, dispatch } = setup()
        const { contextId } = await read()
        root.workspaceCtx.mode = mode
        expect((await read()).editable).toBe(false)
        await expect(replace(contextId, 1, 12, 'Wrong edit')).rejects.toThrow('read-only')
        expect(dispatch).not.toHaveBeenCalled()
    })

    it.each(['screen', 'document', 'destroyed', 'organization', 'view', 'workspace'] as const)('rejects an inactive editor after a %s change', async change => {
        const { read, replace, root, editor, dispatch } = setup()
        const { contextId } = await read()
        if (change === 'screen') root.app.screen = 'home'
        if (change === 'document') root.workspaceCtx.activeDoc.id = 'doc-b'
        if (change === 'destroyed') editor.tipTap.isDestroyed = true
        if (change === 'organization') root.orgCtx.orgId = 2
        if (change === 'view') root.workspaceCtx.view = 'Workflow'
        if (change === 'workspace') root.workspaceCtx.activeWorkspaceId = 11
        await expect(replace(contextId, 1, 12, 'Wrong edit')).rejects.toThrow()
        expect(dispatch).not.toHaveBeenCalled()
    })

    it('edits a range away from the cursor and can delete a complete node', async () => {
        const { read, replace, editor } = setup()
        await replace((await read()).contextId, 19, 23, 'that')
        expect(editor.tipTap.state.doc.child(1).textContent).toBe('Keep that paragraph.')
        await replace((await read()).contextId, 0, 13, '')
        expect(editor.tipTap.state.doc.toJSON()).toEqual({ type: 'doc', content: [
            { type: 'paragraph', content: [{ type: 'text', text: 'Keep that paragraph.' }] },
        ] })
    })

    it('replaces text across block boundaries using normal editor behavior', async () => {
        const { read, replace, editor } = setup()
        await replace((await read()).contextId, 5, 19, 'new ')
        expect(editor.tipTap.state.doc.childCount).toBe(1)
        expect(editor.tipTap.state.doc.firstChild!.textContent).toBe('Old new this paragraph.')
    })

    it.each([[4, 2], [1, 1000]])('rejects invalid range %s to %s', async (from, to) => {
        const { read, replace, dispatch } = setup()
        await expect(replace((await read()).contextId, from, to, 'Wrong edit')).rejects.toThrow('Invalid document range')
        expect(dispatch).not.toHaveBeenCalled()
    })

    it('rejects cancelled edits', async () => {
        const { read, replace, dispatch } = setup()
        const { contextId } = await read()
        const controller = new AbortController()
        controller.abort()
        await expect(replace(contextId, 1, 12, 'Wrong edit', { abortSignal: controller.signal })).rejects.toThrow()
        expect(dispatch).not.toHaveBeenCalled()
    })
})
