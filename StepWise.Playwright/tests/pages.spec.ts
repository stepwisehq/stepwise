import { expect, test } from "../fixtures"

test("runbook rename persists through reload and the API", async ({ api, ownedRunbook, knowledgePage }) => {
  const renamed = `Renamed ${crypto.randomUUID()}`

  await test.step("rename the owned runbook through the UI", async () => {
    await knowledgePage.goto(ownedRunbook)
    await expect(knowledgePage.row(ownedRunbook.runbook.name)).toBeVisible()

    const response = await knowledgePage.rename(ownedRunbook, renamed)
    expect(response.ok()).toBeTruthy()
  })

  await test.step("reload and verify both the UI and API persisted the name", async () => {
    await knowledgePage.reload()
    await expect(knowledgePage.row(renamed)).toBeVisible()

    const persisted = await api.getPage(ownedRunbook.session, ownedRunbook.runbook.id)
    expect(persisted.name).toBe(renamed)
  })
})

test("document and runbook publishing keep capabilities and execution revisions separate", async ({ api, ownedRunbook, page, knowledgePage }) => {
  const documentText = `Knowledge browser acceptance document ${crypto.randomUUID()}`
  const createPath = `/api/v1/orgs/${ownedRunbook.session.orgId}/${ownedRunbook.workspace.id}/pages`

  await knowledgePage.goto(ownedRunbook)
  await expect(knowledgePage.row(ownedRunbook.runbook.name)).toBeVisible()

  const createDocument = page.waitForResponse(response =>
    response.request().method() === "POST" && new URL(response.url()).pathname === createPath)
  await page.getByRole("button", { name: "Create knowledge item" }).click()
  await page.getByRole("menuitem", { name: "New document" }).click()
  const documentResponse = await createDocument
  expect(documentResponse.ok()).toBeTruthy()
  const documentId = ((await documentResponse.json()) as { id: string }).id

  await expect(page.getByRole("button", { name: "Create Step" })).toHaveCount(0)
  await expect(page.getByRole("tab", { name: "Workflow" })).toHaveCount(0)
  await expect(page.getByRole("button", { name: "Run" })).toHaveCount(0)

  const editor = page.locator(".ProseMirror")
  await editor.fill(documentText)
  const publishDocument = page.waitForResponse(response =>
    response.request().method() === "POST" && new URL(response.url()).pathname.endsWith(`/pages/${documentId}/publish`))
  await page.getByRole("button", { name: "Publish" }).click()
  expect((await publishDocument).ok()).toBeTruthy()
  await expect(editor).toContainText(documentText)

  await page.getByRole("button", { name: "Search pages" }).click()
  await page.getByPlaceholder("Search by title and content").fill(documentText)
  const documentResult = page.getByRole("option").filter({ hasText: documentText })
  await expect(documentResult).toContainText("Document")
  await documentResult.click()

  const documentRow = page.locator('[role="row"][aria-selected="true"]')
  await expect(documentRow).toContainText("Untitled Document")
  await documentRow.hover()
  await documentRow.getByRole("button", { name: "Page actions for Untitled Document" }).click()
  const createChildRunbook = page.waitForResponse(response =>
    response.request().method() === "POST" && new URL(response.url()).pathname === createPath)
  await page.getByRole("menuitem", { name: "New child runbook" }).click()
  const childRunbookResponse = await createChildRunbook
  expect(childRunbookResponse.ok()).toBeTruthy()
  expect(childRunbookResponse.request().postDataJSON()).toMatchObject({ parentId: documentId, isRunbook: true })
  const childRunbookId = ((await childRunbookResponse.json()) as { id: string }).id
  await expect(page.getByRole("button", { name: "Create Step from selection" })).toBeVisible()
  await page.getByRole("button", { name: "Exit" }).click()

  await knowledgePage.row(ownedRunbook.runbook.name).click()
  await page.getByRole("button", { name: "Edit" }).click()
  await editor.fill("Runbook browser acceptance step")
  await editor.press("Control+a")
  await page.getByRole("button", { name: "Create Step from selection" }).click()

  const publishRunbook = page.waitForResponse(response =>
    response.request().method() === "POST" && new URL(response.url()).pathname.endsWith(`/pages/${ownedRunbook.runbook.id}/publish`))
  await page.getByRole("button", { name: "Publish" }).click()
  expect((await publishRunbook).ok()).toBeTruthy()
  await expect(page.getByRole("tab", { name: "Workflow" })).toBeVisible()

  const executeRunbook = page.waitForResponse(response =>
    response.request().method() === "POST" && new URL(response.url()).pathname.endsWith(`/pages/${ownedRunbook.runbook.id}/execute`))
  await page.getByRole("button", { name: "Run", exact: true }).click()
  const executionResponse = await executeRunbook
  expect(executionResponse.ok()).toBeTruthy()
  const executionId = ((await executionResponse.json()) as { id: string }).id
  await expect(page).toHaveURL(new RegExp(`/runbook-execution/${executionId}$`))
  await page.reload()
  await expect(page).toHaveURL(new RegExp(`/${ownedRunbook.workspace.id}/runbook-execution/${executionId}$`))
  await expect(editor).toContainText("Runbook browser acceptance step")

  await page.getByRole("button", { name: "Exit Execution" }).click()
  await page.getByRole("button", { name: "Edit" }).click()
  await expect(editor).toHaveAttribute("contenteditable", "true")
  await editor.click()
  await editor.press("End")
  await editor.press("Enter")
  await editor.type("Draft change after execution")
  await expect(editor).toContainText("Draft change after execution")
  const republishRunbook = page.waitForResponse(response =>
    response.request().method() === "POST" && new URL(response.url()).pathname.endsWith(`/pages/${ownedRunbook.runbook.id}/publish`))
  await page.getByRole("button", { name: "Publish" }).click()
  expect((await republishRunbook).ok()).toBeTruthy()

  await page.getByRole("tab", { name: /Activity/ }).click()
  await page.getByText(`#${executionId.substring(0, 6)}`, { exact: true }).click()
  await expect(page).toHaveURL(new RegExp(`/runbook-execution/${executionId}$`))
  await expect(editor).toContainText("Runbook browser acceptance step")
  await expect(editor).not.toContainText("Draft change after execution")

  await api.deletePage(ownedRunbook.session, childRunbookId)
  await api.deletePage(ownedRunbook.session, documentId)
})
