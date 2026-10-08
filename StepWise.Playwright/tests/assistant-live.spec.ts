import { expect, test } from '../fixtures'

const scenarios = [
    { name: 'heading at the cursor', prompt: 'Change this heading to Recovery procedure.', heading: 'Recovery procedure', paragraph: 'Keep this paragraph.' },
    { name: 'selected text', prompt: 'Replace the selected text with Updated selection.', heading: 'Updated selection', paragraph: 'Keep this paragraph.' },
    { name: 'text elsewhere', prompt: 'Replace the word Keep in the paragraph with Retain. Leave the heading unchanged.', heading: 'Old heading', paragraph: 'Retain this paragraph.' },
    { name: 'a new paragraph at the end', prompt: 'Add a new paragraph at the end saying: Check the logs for errors.', heading: 'Old heading', paragraph: ['Keep this paragraph.', 'Check the logs for errors.'] },
]

for (const scenario of scenarios) {
    test(`live assistant edits ${scenario.name}`, async ({ page, ownedRunbook, knowledgePage }, testInfo) => {
        test.skip(process.env.STEPWISE_ASSISTANT_LIVE !== 'true', 'Opt in with STEPWISE_ASSISTANT_LIVE=true and a running model.')
        test.setTimeout(120_000)
        const requests: unknown[] = []
        page.on('request', request => {
            if (request.method() === 'POST' && new URL(request.url()).pathname === '/api/assistant')
                requests.push(request.postDataJSON() as unknown)
        })
        await knowledgePage.goto(ownedRunbook)
        await knowledgePage.edit(ownedRunbook.runbook)
        const editor = page.locator('.ProseMirror')
        await editor.fill('Old heading')
        await editor.press('Control+Alt+2')
        await editor.press('End')
        await editor.press('Enter')
        await page.keyboard.insertText('Keep this paragraph.')
        await editor.locator('h2').click()
        if (scenario.name === 'selected text') {
            await editor.press('Home')
            await editor.press('Shift+End')
        }
        await page.getByRole('button', { name: 'Assistant', exact: true }).click()
        const panel = page.getByRole('complementary', { name: 'Assistant', exact: true })
        const message = panel.getByRole('textbox', { name: 'Message assistant' })
        await message.fill(scenario.prompt)
        await message.press('Enter')
        try {
            await expect(editor.locator('h2')).toHaveText(scenario.heading, { timeout: 90_000 })
            await expect(editor.locator('p')).toHaveText(scenario.paragraph, { timeout: 90_000 })
            await expect(panel.getByRole('button', { name: 'Stop', exact: true })).toHaveCount(0, { timeout: 20_000 })
        } finally {
            await testInfo.attach('assistant-requests', { body: JSON.stringify(requests, null, 2), contentType: 'application/json' })
            await testInfo.attach('assistant-panel', { body: await panel.innerText(), contentType: 'text/plain' })
        }
    })
}
