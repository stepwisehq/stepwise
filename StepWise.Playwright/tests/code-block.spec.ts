import type { Page } from '@playwright/test'
import { expect, test } from '../fixtures'
import { StepWiseApi } from '../api'
import { KnowledgePage } from '../pages/KnowledgePage'
import { ignoreHTTPSErrors, uiOrigin } from '../settings'

interface EditorWindow extends Window {
    editor: {
        commands: { insertContent: (content: unknown) => boolean, focus: () => boolean, setTextSelection: (range: { from: number, to: number }) => boolean }
        state: { doc: { content: { size: number } } }
        getJSON: () => unknown
    }
}

const documentJSON = (page: Page) => page.evaluate(() => (window as unknown as EditorWindow).editor.getJSON())

test('Mermaid previews stay local, follow collaborative edits, and preserve source through publication', async ({ browser, page, ownedRunbook, knowledgePage }) => {
    const peerContext = await browser.newContext({ baseURL: uiOrigin, ignoreHTTPSErrors, permissions: ['clipboard-read', 'clipboard-write'] })
    try {
        const peerApi = new StepWiseApi(peerContext.request, uiOrigin)
        await peerApi.login('Developer')
        const peer = await peerContext.newPage()
        const peerKnowledge = new KnowledgePage(peer)
        await knowledgePage.goto(ownedRunbook)
        await knowledgePage.edit(ownedRunbook.runbook)
        await peerKnowledge.goto(ownedRunbook)
        await peerKnowledge.edit(ownedRunbook.runbook)

        const source = 'flowchart LR\n    A[Start] --> B[Finish]'
        expect(await page.evaluate(source => (window as unknown as EditorWindow).editor.commands.insertContent({
            type: 'codeBlock',
            attrs: { language: 'mermaid' },
            content: [{ type: 'text', text: source }],
        }), source)).toBe(true)
        const block = page.locator('.sw-code-block')
        const peerBlock = peer.locator('.sw-code-block')
        await expect(peerBlock.locator('pre > code')).toHaveText(source)
        const original = await documentJSON(page)

        await block.getByRole('tab', { name: 'Preview', exact: true }).click()
        const preview = block.locator('.sw-code-block-preview')
        await expect(preview.locator('svg')).toBeVisible()
        await expect(preview).toContainText('Finish')
        expect(await documentJSON(page)).toEqual(original)
        expect(await documentJSON(peer)).toEqual(original)
        await expect(peerBlock.getByRole('tab', { name: 'Code', exact: true })).toHaveAttribute('aria-selected', 'true')

        const updatedSource = 'flowchart LR\n    A[Start] --> B[Updated remotely]'
        const replacePeerSource = async (source: string) => {
            await peer.evaluate(async source => {
                const editor = (window as unknown as EditorWindow).editor
                editor.commands.focus()
                editor.commands.setTextSelection({ from: 1, to: editor.state.doc.content.size - 1 })
                await navigator.clipboard.writeText(source)
            }, source)
            await peer.keyboard.press('ControlOrMeta+V')
            await expect(peerBlock.locator('pre > code')).toHaveText(source)
        }
        await replacePeerSource(updatedSource)
        await expect(preview).toContainText(/Updated\s*remotely/)
        await replacePeerSource('this is not a Mermaid diagram')
        await expect(preview.getByRole('alert')).toBeVisible()
        await replacePeerSource(updatedSource)
        await expect(preview.locator('svg')).toBeVisible()
        await expect(preview).toContainText(/Updated\s*remotely/)
        await expect(preview.getByRole('alert')).toHaveCount(0)
        await expect.poll(() => documentJSON(page)).toEqual(await documentJSON(peer))

        const expected = await documentJSON(page)
        const publication = await knowledgePage.publish(ownedRunbook.runbook)
        expect(publication.doc.version).toBeGreaterThan(0)
        await page.reload()
        await expect(block.locator('pre > code')).toHaveText(updatedSource)
        await expect.poll(() => documentJSON(page)).toEqual(expected)
        await block.getByRole('tab', { name: 'Preview', exact: true }).click()
        await expect(preview.locator('svg')).toBeVisible()
        await expect(preview).toContainText(/Updated\s*remotely/)
    } finally {
        await peerContext.close()
    }
})
