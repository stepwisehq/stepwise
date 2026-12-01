import { readFile } from "node:fs/promises"
import { expect, test } from "../fixtures"
import { organizationHeaders } from "../api"

test("task list exposes the native schema as the existing JSON string contract", async ({ authenticatedPage: page, session }) => {
    const response = await page.request.get(`/api/v1/orgs/${session.orgId}/tasks`, {
        headers: organizationHeaders(session.orgId),
    })
    expect(response.ok()).toBeTruthy()
    const tasks = await response.json() as { name: string, propSchema: string }[]
    const task = tasks.find(value => value.name === "HttpReq")
    expect(task).toBeDefined()
    expect(typeof task?.propSchema).toBe("string")
    const expected: unknown = JSON.parse(await readFile(new URL("../../StepWise.UI/src/components/SchemaForm/fixtures/http-request.json", import.meta.url), "utf8"))
    const actual: unknown = JSON.parse(task!.propSchema)
    expect(actual).toEqual(expected)
})
