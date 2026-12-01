import { describe, expect, it, vi } from 'vitest'
import { StepWiseClient, ClientError } from './StepWiseClient'
import { StepWise } from './gen/sdk.gen'
import { uploadFetch } from './upload'

const origin = 'https://stepwise.test'
const timestamp = '2026-10-05T12:34:56Z'
const json = (data: unknown, status = 200) => new Response(JSON.stringify(data), {
  status, headers: { 'Content-Type': 'application/json' },
})
const requestFrom = (input: Parameters<typeof fetch>[0]) => input as Request

class TestXhr {
  method = ''
  url = ''
  headers = new Headers()
  withCredentials = false
  upload = { onprogress: undefined as ((event: { loaded: number }) => void) | undefined }
  status = 200
  statusText = 'OK'
  responseText = '{}'
  body?: Blob
  onload?: () => void
  onerror?: () => void
  onabort?: () => void
  open(method: string, url: string) { this.method = method; this.url = url }
  setRequestHeader(name: string, value: string) { this.headers.set(name, value) }
  getAllResponseHeaders() { return 'Content-Type: application/json\r\nX-Test: response\r\n' }
  send(body: Blob) { this.body = body }
  abort() { this.onabort?.() }
}
const xhrFactory = (requests: TestXhr[]) => () => {
  const xhr = new TestXhr()
  requests.push(xhr)
  return xhr as unknown as XMLHttpRequest
}
const sent = async (requests: TestXhr[], count = 1) => {
  await vi.waitFor(() => expect(requests.filter(request => request.body)).toHaveLength(count))
}

describe('StepWiseClient', () => {
  it('inherits flat methods and preserves the recorded route, ambient header, cookies and Date behavior', async () => {
    const pageId = '00000000-0000-0000-0000-000000000001'
    const payload = { id: pageId, currentPublication: { publishedAt: timestamp } }
    let request: Request | undefined
    const fetch: typeof globalThis.fetch = async input => { request = requestFrom(input); return json(payload) }
    const candidate = new StepWiseClient(origin, { fetch })
    candidate.xSwOrgId = 7
    expect(candidate.pageGet).toBe(StepWise.prototype.pageGet)
    const result = await candidate.pageGet({ orgId: 3, pageId })
    expect(request!.url).toBe(`${origin}/api/v1/orgs/3/pages/${pageId}`)
    expect(request!.headers.get('x-sw-org-id')).toBe('7')
    expect(request!.credentials).toBe('include')
    expect(result.data.currentPublication!.publishedAt).toEqual(new Date(timestamp))
    expect(result.response.status).toBe(200)
    expect(result.request).toBe(request)
  })

  it('reads the selected org at dispatch and keeps clients independent', async () => {
    const requests: Request[] = []
    const fetch: typeof globalThis.fetch = async input => { requests.push(requestFrom(input)); return json({}) }
    const first = new StepWiseClient(origin, { fetch })
    const second = new StepWiseClient(origin, { fetch })
    await first.authGet()
    first.xSwOrgId = 9
    await first.pageGet({ orgId: 2, pageId: 'a/b' })
    await second.authGet()
    expect(requests.map(request => request.headers.get('x-sw-org-id'))).toEqual(['0', '9', '0'])
    expect(requests[1].url).toContain('/orgs/2/pages/a%2Fb')
  })

  it('serializes DTO bodies, false and zero query values, and fields for string and empty responses', async () => {
    const requests: Request[] = []
    const replies = [json({}), json([]), json('confirmed'), new Response(null, { status: 204 })]
    const client = new StepWiseClient(origin, { fetch: async input => { requests.push(requestFrom(input)); return replies.shift()! } })
    await client.authLogin({ authLoginDto: { userName: 'a', password: 'b', rememberMe: false } })
    expect(await requests[0].json()).toEqual({ userName: 'a', password: 'b', rememberMe: false })
    await client.docMaterialGet({ docId: 'doc', version: 0 })
    expect(new URL(requests[1].url).searchParams.get('version')).toBe('0')
    expect((await client.authEmailConfirm({ userId: 'a', code: 'b' })).data).toBe('confirmed')
    expect((await client.authLogout()).response.status).toBe(204)
  })

  it('transforms dates through nested DTOs, arrays and dictionaries, preserving null, missing and opaque values', async () => {
    const opaque = { createdAt: timestamp, nested: [timestamp] }
    const payload = { createdAt: timestamp, finishedAt: null, steps: {
      a: { startedAt: timestamp, finishedAt: null, review: { reviewedAt: timestamp }, inputs: { x: { value: opaque } } },
      b: { submittedAt: timestamp, inputs: {} },
    } }
    const client = new StepWiseClient(origin, { fetch: async () => json(payload) })
    const result = await client.executionGet({ id: 'execution' })
    expect(result.data.createdAt).toEqual(new Date(timestamp))
    expect(result.data.finishedAt).toBeNull()
    expect(result.data.steps.a.review!.reviewedAt).toEqual(new Date(timestamp))
    expect(result.data.steps.a.startedAt).toEqual(new Date(timestamp))
    expect(result.data.steps.b.finishedAt).toBeUndefined()
    expect(result.data.steps.a.inputs.x.value).toEqual(opaque)
    const pages = new StepWiseClient(origin, { fetch: async () => json([{ currentPublication: { publishedAt: timestamp } }]) })
    expect((await pages.pageListByOrg({ orgId: 1 })).data[0].currentPublication!.publishedAt).toEqual(new Date(timestamp))
    const docs = new StepWiseClient(origin, { fetch: async () => json({ baseDoc: opaque, commits: [{ steps: [opaque] }] }) })
    expect((await docs.docMaterialGet({ docId: 'doc', version: 0 })).data).toEqual({ baseDoc: opaque, commits: [{ steps: [opaque] }] })
    const responses = new StepWiseClient(origin, { fetch: async input => {
      expect((await requestFrom(input).json()).values.a.value).toEqual(opaque)
      return new Response(null, { status: 204 })
    } })
    await responses.executionResponseBulkCreate({ orgId: 1, executionId: 'exec', bulkResponseCreateDto: { step: 'a', values: { a: { type: 'Doc', value: opaque } } } })
  })

  it.each([
    [{ message: 'Invalid', code: 'validation', errors: [{ property: 'name', message: 'Required', code: 'required' }] }, 'Invalid', 'validation'],
    [{ title: 'Problem', detail: 'Details', extra: timestamp }, 'Details', '400'],
    ['text failure', 'text failure', '400'],
    ['', 'Request failed (400)', '400'],
  ])('normalizes HTTP failures while retaining the original payload %j', async (payload, message, code) => {
    const response = typeof payload === 'string' ? new Response(payload, { status: 400 }) : json(payload, 400)
    const client = new StepWiseClient(origin, { fetch: async () => response })
    await expect(client.authGet()).rejects.toMatchObject({ status: 400, message, code, payload })
  })

  it('maps ProblemDetails validation fields and preserves absent required dates', async () => {
    const error = new StepWiseClient(origin, { fetch: async () => json({ title: 'Validation', errors: { name: ['Required'] } }, 400) })
    await expect(error.authGet()).rejects.toMatchObject({ errors: [{ property: 'name', message: 'Required', code: 'validation' }] })
    const client = new StepWiseClient(origin, { fetch: async () => json({ createdAt: null, steps: { a: { review: {} } } }) })
    const {data} = await client.executionGet({ id: 'exec' })
    expect(data.createdAt).toBeNull()
    expect(data.steps.a.review!.reviewedAt).toBeUndefined()
  })

  it('normalizes network errors, preserves cancellation, and emits one unauthorized callback without logout HTTP requests', async () => {
    const cause = new TypeError('offline')
    const client = new StepWiseClient(origin, { fetch: async () => { throw cause } })
    await expect(client.authGet()).rejects.toMatchObject({ name: 'ClientError', cause })
    const cancelled = new DOMException('Cancelled', 'AbortError')
    const aborted = new StepWiseClient(origin, { fetch: async () => { throw cancelled } })
    await expect(aborted.authGet()).rejects.toBe(cancelled)
    const fetch = vi.fn(async () => json({}, 401))
    const unauthorized = new StepWiseClient(origin, { fetch })
    unauthorized.onUnauthorized = vi.fn()
    await Promise.allSettled([unauthorized.authGet(), unauthorized.authGet()])
    expect(unauthorized.onUnauthorized).toHaveBeenCalledTimes(1)
    expect(fetch).toHaveBeenCalledTimes(2)
    unauthorized.resetUnauthorized()
    await expect(unauthorized.authGet()).rejects.toBeInstanceOf(ClientError)
    expect(unauthorized.onUnauthorized).toHaveBeenCalledTimes(2)
  })

  it('sends all four binary operations through one XHR adapter with generated parsing and Date transforms', async () => {
    const requests: TestXhr[] = []
    const client = new StepWiseClient(origin, { createXhr: xhrFactory(requests) })
    const parameters = { orgId: 2, 'Content-Type': 'image/png', 'x-sw-filename': 'image.png', body: new Blob(['raw bytes']) }
    const operations = [
      () => client.fileCreateInOrg(parameters),
      () => client.docAttachmentCreate({ ...parameters, docId: 'doc' }),
      () => client.executionAttachmentCreate({ ...parameters, executionId: 'exec' }),
      () => client.executionStepAttachmentCreate({ ...parameters, executionId: 'exec', stepId: 'step' }),
    ]
    for (const [index, operation] of operations.entries()) {
      const promise = operation()
      await sent(requests, index + 1)
      const xhr = requests[index]
      expect(xhr.withCredentials).toBe(true)
      expect(xhr.method).toBe('POST')
      expect(xhr.headers.get('Content-Type')).toBe('image/png')
      expect(xhr.headers.get('x-sw-filename')).toBe('image.png')
      expect(xhr.headers.has('Content-Length')).toBe(false)
      expect(await xhr.body!.text()).toBe('raw bytes')
      xhr.responseText = JSON.stringify({ createdAt: timestamp, updatedAt: timestamp })
      xhr.onload!()
      const result = await promise
      expect(result.response.headers.get('X-Test')).toBe('response')
      if (index >= 2) expect(result.data).toMatchObject({ createdAt: new Date(timestamp), updatedAt: new Date(timestamp) })
    }
  })

  it('isolates concurrent upload progress, cancels in flight and before send, and shares error normalization', async () => {
    const requests: TestXhr[] = []
    const client = new StepWiseClient(origin, { createXhr: xhrFactory(requests) })
    const parameters = { orgId: 1, 'Content-Type': 'text/plain', 'x-sw-filename': 'a.txt', body: new Blob(['a']) }
    const firstProgress = vi.fn(), secondProgress = vi.fn()
    const abort = new AbortController()
    const first = client.fileCreateInOrg(parameters, client.uploadOptions({ signal: abort.signal, onUploadProgress: firstProgress }))
    const firstFailure = expect(first).rejects.toMatchObject({ name: 'AbortError' })
    const second = client.fileCreateInOrg(parameters, client.uploadOptions({ onUploadProgress: secondProgress }))
    await sent(requests, 2)
    requests[0].upload.onprogress!({ loaded: 1 })
    requests[1].upload.onprogress!({ loaded: 2 })
    expect(firstProgress).toHaveBeenCalledWith({ loadedBytes: 1 })
    expect(secondProgress).toHaveBeenCalledWith({ loadedBytes: 2 })
    abort.abort()
    await firstFailure
    requests[1].status = 403
    requests[1].responseText = JSON.stringify({ message: 'Denied', code: 'forbidden', errors: [] })
    const secondFailure = expect(second).rejects.toMatchObject({ status: 403, message: 'Denied' })
    requests[1].onload!()
    await secondFailure
    await expect(client.fileCreateInOrg(parameters, client.uploadOptions({ signal: abort.signal }))).rejects.toMatchObject({ name: 'AbortError' })
    expect(requests).toHaveLength(2)
  })

  it('preserves XHR network failures and empty successes as Fetch responses', async () => {
    const requests: TestXhr[] = []
    const fetch = uploadFetch({}, xhrFactory(requests))
    const request = () => new Request(origin, { method: 'POST', body: 'raw' })
    const failed = fetch(request())
    const failure = expect(failed).rejects.toBeInstanceOf(TypeError)
    await sent(requests)
    requests[0].onerror!()
    await failure
    const success = fetch(request())
    await sent(requests, 2)
    requests[1].status = 204
    requests[1].onload!()
    expect((await success).status).toBe(204)
  })
})
