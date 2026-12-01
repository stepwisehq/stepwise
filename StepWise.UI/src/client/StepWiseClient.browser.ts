import { StepWiseClient } from './index'
import type { PageDto } from './index'
import { AuthStore } from '../stores/AuthStore'

export async function inspectClient({orgId, runbook}: {orgId: number, runbook: Pick<PageDto, 'id' | 'docId' | 'workflowRef'>}) {
    const sw = new StepWiseClient(location.origin)
    sw.xSwOrgId = orgId + 1000
    const route = await sw.pageGet({ orgId, pageId: runbook.id })
    const ambient = route.request.headers.get("x-sw-org-id")
    sw.xSwOrgId = orgId
    const material = await sw.docMaterialGet({ docId: runbook.docId })
    const wireMaterial = await fetch(material.request.clone()).then(response => response.json() as Promise<unknown>)
    const definition = {
        startAt: "wait",
        steps: { wait: { id: crypto.randomUUID(), key: "wait", name: "Upload check", type: "Input", end: true, inputs: {} } },
    }
    await sw.workflowUpdate({ orgId, workflowId: runbook.workflowRef!.id, workflowCreateDto: { name: "Upload check", definition: JSON.stringify(definition) } })
    const { data: execution } = await sw.executionCreate({ orgId, id: runbook.workflowRef!.id })
    const stepId = execution.steps.wait.id
    const bytes = new Uint8Array([0, 1, 2, 127, 128, 255])
    const parameters = { orgId, body: new File([bytes], "binary.dat", { type: "application/octet-stream" }), "Content-Type": "application/octet-stream", "x-sw-filename": `browser-${crypto.randomUUID()}.dat` }
    const progress: number[] = []
    const options = sw.uploadOptions({ onUploadProgress: event => progress.push(event.loadedBytes) })
    const results = [
        await sw.fileCreateInOrg(parameters, options),
        await sw.docAttachmentCreate({ ...parameters, docId: runbook.docId }, options),
        await sw.executionAttachmentCreate({ ...parameters, executionId: execution.id }, options),
        await sw.executionStepAttachmentCreate({ ...parameters, executionId: execution.id, stepId }, options),
    ]
    const uploads = []
    for (const result of results) {
        const data = result.data
        const file = "file" in data ? data.file : data
        const response = await fetch(file.url)
        uploads.push({
            bytes: Array.from(new Uint8Array(await response.arrayBuffer())),
            mediaType: response.headers.get("content-type"),
            length: response.headers.get("content-length"),
            name: file.name, size: file.size, status: result.response.status,
            requestLength: result.request.headers.get("content-length"),
            date: "createdAt" in data ? data.createdAt instanceof Date : null,
            url: new URL(file.url).pathname,
        })
    }
    const cancelled = new AbortController()
    cancelled.abort()
    let cancellation = ""
    try { await sw.fileCreateInOrg(parameters, sw.uploadOptions({ signal: cancelled.signal })) }
    catch (error) { cancellation = (error as Error).name }
    const inFlight = new AbortController()
    let inFlightCancellation = ''
    try {
        await sw.fileCreateInOrg({...parameters, body: new Blob([new Uint8Array(8 * 1024 * 1024)])}, sw.uploadOptions({
            signal: inFlight.signal,
            onUploadProgress: () => inFlight.abort(),
        }))
    } catch (error) { inFlightCancellation = (error as Error).name }
    await sw.executionStop({ orgId, executionId: execution.id })
    return {
        ambient, routeOrg: route.data.orgId,
        opaqueEqual: JSON.stringify(material.data) === JSON.stringify(wireMaterial),
        executionDate: execution.createdAt instanceof Date,
        uploads, progress, cancellation, inFlightCancellation, expectedName: parameters["x-sw-filename"],
    }
}

let sessionCheck: { sw: StepWiseClient, store: AuthStore, requests: string[] }

export function prepareSessionCheck() {
    const requests: string[] = []
    const sw = new StepWiseClient(location.origin, { fetch: input => {
        const request = input as Request
        requests.push(new URL(request.url).pathname)
        return fetch(input)
    } })
    const store = new AuthStore(sw)
    store.init()
    sessionCheck = { sw, store, requests }
    return store.user !== null
}

export async function inspectExpiredSession(orgId: number) {
    const { sw, store, requests } = sessionCheck
    const events: string[] = []
    store.onDidLogout(event => events.push(event.detail.returnUrl ?? ""))
    const results = await Promise.allSettled([sw.orgGetById({ orgId }), sw.orgGetById({ orgId })])
    return { events, requests, user: store.user, rejected: results.filter(result => result.status === "rejected").length }
}
