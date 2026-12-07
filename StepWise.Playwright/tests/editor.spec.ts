import type { Page } from '@playwright/test'
import { expect, test } from '../fixtures'
import { StepWiseApi } from '../api'
import { KnowledgePage } from '../pages/KnowledgePage'
import { ignoreHTTPSErrors, uiOrigin } from '../settings'

interface EditorWindow extends Window {
    editor: {
        commands: {
            insertContent: (content: string) => boolean
            addColumnAfter: () => boolean
            setCellAttribute: (name: string, value: string) => boolean
        }
        getJSON: () => unknown
    }
}

const documentJSON = (page: Page) => page.evaluate(() => (window as unknown as EditorWindow).editor.getJSON())

test('editor schema attributes and table commands persist through collaboration and publication', async ({ page, ownedRunbook, knowledgePage }) => {
    await knowledgePage.goto(ownedRunbook)
    await knowledgePage.edit(ownedRunbook.runbook)
    const editor = page.locator('.ProseMirror')

    const inserted = await page.evaluate(() => (window as unknown as EditorWindow).editor.commands.insertContent(`
        <p>Schema <a href="https://example.com/guide" title="Reference title">reference</a></p>
        <ol start="3" type="A"><li><p>Numbered item</p></li></ol>
        <table><tbody>
            <tr><th style="text-align: center"><p>Heading</p></th></tr>
            <tr><td style="text-align: right"><p>Cell</p></td></tr>
        </tbody></table>
    `.replace(/>\s+</g, '><').trim()))
    expect(inserted).toBe(true)
    await expect(editor.getByRole('link', { name: 'reference' })).toHaveAttribute('title', 'Reference title')
    await expect(editor.locator('ol')).toHaveAttribute('type', 'A')
    await expect(editor.locator('th')).toHaveCSS('text-align', 'center')
    await expect(editor.locator('td')).toHaveCSS('text-align', 'right')

    await editor.locator('td').click()
    expect(await page.evaluate(() => (window as unknown as EditorWindow).editor.commands.addColumnAfter())).toBe(true)
    await expect(editor.locator('td')).toHaveCount(2)
    expect(await page.evaluate(() => (window as unknown as EditorWindow).editor.commands.setCellAttribute('align', 'left'))).toBe(true)
    await expect(editor.locator('td').first()).toHaveCSS('text-align', 'left')
    const expected = await documentJSON(page)
    const publication = await knowledgePage.publish(ownedRunbook.runbook)
    expect(publication.doc.version).toBeGreaterThan(0)
    await page.reload()
    await expect(editor.getByRole('link', { name: 'reference' })).toHaveAttribute('title', 'Reference title')
    await expect.poll(() => documentJSON(page)).toEqual(expected)
    await expect(page.getByRole('alert').filter({ hasText: 'Changes could not be saved' })).toHaveCount(0)
})

test('two editors converge on concurrent changes', async ({ browser, page, ownedRunbook, knowledgePage }) => {
    const peerContext = await browser.newContext({ baseURL: uiOrigin, ignoreHTTPSErrors })
    try {
        const peerApi = new StepWiseApi(peerContext.request, uiOrigin)
        await peerApi.login('Developer')
        const peer = await peerContext.newPage()
        const peerKnowledge = new KnowledgePage(peer)
        await knowledgePage.goto(ownedRunbook)
        await knowledgePage.edit(ownedRunbook.runbook)
        await peerKnowledge.goto(ownedRunbook)
        await peerKnowledge.edit(ownedRunbook.runbook)

        const editor = page.locator('.ProseMirror')
        const peerEditor = peer.locator('.ProseMirror')
        await editor.fill('Shared content')
        await expect(peerEditor).toHaveText('Shared content')
        await editor.press('End')
        await peerEditor.press('Home')
        await Promise.all([
            editor.pressSequentially(' first'),
            peerEditor.pressSequentially('second '),
        ])
        await expect(editor).toHaveText('second Shared content first')
        await expect(peerEditor).toHaveText('second Shared content first')
        await expect.poll(() => documentJSON(peer)).toEqual(await documentJSON(page))
    } finally {
        await peerContext.close()
    }
})
