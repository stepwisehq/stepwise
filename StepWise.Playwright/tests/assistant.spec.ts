import { randomUUID } from 'node:crypto'
import { expect, test } from '../fixtures'

test('workspace navigation and mode changes preserve main content and the assistant', async ({ page, api, ownedRunbook }) => {
    const { session, workspace, runbook } = ownedRunbook
    const target = await api.createWorkspace(session, `Assistant destination ${randomUUID()}`)
    let runs = 0

    await page.route('**/api/assistant', async route => {
        if (route.request().method() === 'GET') {
            await route.fulfill({ json: { enabled: true } })
            return
        }

        const { threadId, runId } = route.request().postDataJSON() as { threadId: string, runId: string }
        const events = ++runs === 1 ? [
            { type: 'TOOL_CALL_START', toolCallId: 'navigate', toolCallName: 'open_workspace' },
            { type: 'TOOL_CALL_ARGS', toolCallId: 'navigate', delta: JSON.stringify({ workspaceId: target.id }) },
            { type: 'TOOL_CALL_END', toolCallId: 'navigate' },
        ] : [
            { type: 'TEXT_MESSAGE_START', messageId: 'answer', role: 'assistant' },
            { type: 'TEXT_MESSAGE_CONTENT', messageId: 'answer', delta: 'Workspace opened.' },
            { type: 'TEXT_MESSAGE_END', messageId: 'answer' },
        ]
        await route.fulfill({
            contentType: 'text/event-stream',
            body: [
                { type: 'RUN_STARTED', threadId, runId },
                ...events,
                { type: 'RUN_FINISHED', threadId, runId },
            ].map(event => `data: ${JSON.stringify(event)}\n\n`).join(''),
        })
    })

    const pagePath = `/${session.orgId}/${workspace.id}/${runbook.id}`
    await page.goto(pagePath)
    const toggle = page.getByRole('button', { name: 'Assistant', exact: true })
    await expect(toggle).toHaveAttribute('aria-expanded', 'false')
    await toggle.click()
    await expect(toggle).toHaveAttribute('aria-expanded', 'true')
    const panel = page.getByRole('complementary', { name: 'Assistant', exact: true })
    const message = panel.getByRole('textbox', { name: 'Message assistant' })
    // Retain the DOM node to catch unmount/remount, even when the replacement looks identical.
    const content = await page.getByRole('main').evaluateHandle(element => element)
    const frame = await content.evaluateHandle(element => element.parentElement!)

    await message.fill('Switch workspace.')
    await panel.getByRole('button', { name: 'Send', exact: true }).click()
    await expect(page).toHaveURL(`/${session.orgId}/${target.id}`)
    await expect(panel.getByText('Workspace opened.', { exact: true })).toBeVisible()
    expect(runs).toBe(2)
    expect(await frame.evaluate(element => element.isConnected)).toBe(true)
    expect(await content.evaluate(element => element.isConnected)).toBe(true)

    await message.fill('Keep this draft')
    await panel.getByRole('button', { name: 'Close assistant' }).click()
    await expect(toggle).toHaveAttribute('aria-expanded', 'false')
    await page.goBack()
    await expect(page).toHaveURL(pagePath)
    await page.getByRole('button', { name: 'Edit', exact: true }).click()
    await expect(page.locator('.ProseMirror')).toHaveAttribute('contenteditable', 'true')
    expect(await content.evaluate(element => element.isConnected)).toBe(true)
    await toggle.click()
    await expect(message).toHaveValue('Keep this draft')
    await expect(panel.getByText('Workspace opened.', { exact: true })).toBeVisible()
    await panel.getByRole('button', { name: 'Close assistant' }).click()
    await page.getByRole('button', { name: 'Exit', exact: true }).click()
    await expect(page.locator('.ProseMirror')).toHaveAttribute('contenteditable', 'false')
    expect(await content.evaluate(element => element.isConnected)).toBe(true)
    await page.goForward()
    await expect(page).toHaveURL(`/${session.orgId}/${target.id}`)
    await toggle.click()
    await expect(message).toHaveValue('Keep this draft')
    await expect(panel.getByText('Workspace opened.', { exact: true })).toBeVisible()
    expect(await frame.evaluate(element => element.isConnected)).toBe(true)
    expect(await content.evaluate(element => element.isConnected)).toBe(true)

    await panel.getByRole('button', { name: 'New chat', exact: true }).click()
    await expect(panel.getByText('Workspace opened.', { exact: true })).toHaveCount(0)
})

test('assistant range edits retain the editor cursor, collaborate, and support undo', async ({ page, ownedRunbook, knowledgePage }) => {
    const { runbook } = ownedRunbook
    let runs = 0
    const toolResults: object[] = []
    await page.route('**/api/assistant', async route => {
        if (route.request().method() === 'GET') {
            await route.fulfill({ json: { enabled: true } })
            return
        }
        const { threadId, runId, messages } = route.request().postDataJSON() as {
            threadId: string, runId: string, messages: { role: string, content: string }[],
        }
        const toolResult = messages.findLast(message => message.role === 'tool')
        if (toolResult) toolResults.push(JSON.parse(toolResult.content) as object)
        const callId = `edit-${++runs}`
        let toolName = 'get_editor_context'
        let args: object = {}
        if (runs === 2) {
            const result = JSON.parse(toolResult!.content) as {
                contextId: string, selection: { empty: boolean }, cursorAncestors: number[],
                document: { nodes: { type: string, from: number, contentFrom?: number, contentTo?: number }[] },
            }
            const heading = result.document.nodes.find(node => node.type === 'heading')!
            toolName = 'replace_document_text'
            args = { contextId: result.contextId, from: heading.contentFrom, to: heading.contentTo, text: 'New heading' }
        }
        const events = runs < 3 ? [
            { type: 'TOOL_CALL_START', toolCallId: callId, toolCallName: toolName },
            { type: 'TOOL_CALL_ARGS', toolCallId: callId, delta: JSON.stringify(args) },
            { type: 'TOOL_CALL_END', toolCallId: callId },
        ] : [
            { type: 'TEXT_MESSAGE_START', messageId: 'edited', role: 'assistant' },
            { type: 'TEXT_MESSAGE_CONTENT', messageId: 'edited', delta: 'Updated the text.' },
            { type: 'TEXT_MESSAGE_END', messageId: 'edited' },
        ]
        await route.fulfill({
            contentType: 'text/event-stream',
            body: [{ type: 'RUN_STARTED', threadId, runId }, ...events, { type: 'RUN_FINISHED', threadId, runId }]
                .map(event => `data: ${JSON.stringify(event)}\n\n`).join(''),
        })
    })

    await knowledgePage.goto(ownedRunbook)
    await knowledgePage.edit(runbook)
    const editor = page.locator('.ProseMirror')
    await editor.fill('Old heading')
    await editor.press('Control+Alt+2')
    await expect(editor.locator('h2')).toHaveText('Old heading')
    await editor.press('End')
    await editor.press('Enter')
    await page.keyboard.insertText('Keep this paragraph.')
    await editor.locator('h2').click()

    await page.getByRole('button', { name: 'Assistant', exact: true }).click()
    const panel = page.getByRole('complementary', { name: 'Assistant', exact: true })
    const message = panel.getByRole('textbox', { name: 'Message assistant' })
    await message.fill('Change this heading to New heading.')
    await message.press('Enter')
    await expect(panel.getByText('Updated the text.', { exact: true })).toBeVisible()
    await expect(editor.locator('h2')).toHaveText('New heading')
    await expect(editor.locator('p')).toHaveText('Keep this paragraph.')
    await expect(message).toBeFocused()
    expect(runs).toBe(3)
    expect(toolResults).toMatchObject([
        { selection: { empty: true }, cursorAncestors: [0] },
        { applied: true, previousText: 'Old heading', text: 'New heading' },
    ])

    await editor.click()
    await editor.press('Control+z')
    await expect(editor.locator('h2')).toHaveText('Old heading')
    await editor.press('Control+y')
    await expect(editor.locator('h2')).toHaveText('New heading')
    await panel.getByRole('button', { name: 'Close assistant' }).click()
    await knowledgePage.publish(runbook)
    await page.reload()
    await expect(editor.locator('h2')).toHaveText('New heading')
    await expect(editor.locator('p')).toHaveText('Keep this paragraph.')
})
