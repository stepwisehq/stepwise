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
