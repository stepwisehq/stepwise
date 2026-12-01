import { StepWise } from './gen/sdk.gen'
import { createClient } from './gen/client'
import type { ErrorDto, ValidationErrorDto } from './gen/types.gen'
import { uploadFetch, type UploadOptions } from './upload'

export interface ClientOptions {
  fetch?: typeof fetch
  createXhr?: () => XMLHttpRequest
}

export class ClientError extends Error implements ErrorDto {
  readonly code: string
  readonly errors: ValidationErrorDto[]

  constructor(readonly payload: unknown, readonly status?: number, cause?: unknown) {
    const details = payload && typeof payload === 'object' ? payload as Record<string, unknown> : {}
    const message = details.message ?? details.detail ?? details.title
      ?? (typeof payload === 'string' && payload ? payload : undefined)
      ?? (cause instanceof Error ? cause.message : undefined)
      ?? (status ? `Request failed (${status})` : 'Network request failed')
    super(String(message), { cause })
    this.name = 'ClientError'
    this.code = typeof details.code === 'string' ? details.code : status ? String(status) : 'network'
    this.errors = Array.isArray(details.errors) ? details.errors
      : details.errors && typeof details.errors === 'object'
        ? Object.entries(details.errors).flatMap(([property, messages]) =>
          (Array.isArray(messages) ? messages : [messages]).map(message => ({ property, message: String(message), code: 'validation' })))
        : []
  }
}

export class StepWiseClient extends StepWise {
  xSwOrgId = 0
  onUnauthorized?: () => void
  private unauthorizedNotified = false

  constructor(baseUrl: string, private readonly options: ClientOptions = {}) {
    const fetch = options.fetch ?? globalThis.fetch
    const client = createClient({ baseUrl, credentials: 'include', responseStyle: 'fields', throwOnError: true, fetch })
    super({ client })
    client.interceptors.request.use((request, opts) => {
      request.headers.set('x-sw-org-id', String(this.xSwOrgId))
      if (opts.body instanceof Blob && opts.fetch === fetch) {
        opts.fetch = uploadFetch({}, options.createXhr)
      }
      return request
    })
    client.interceptors.error.use((error, response, request) => {
      if (request?.signal.aborted) return request.signal.reason ?? error
      if (error instanceof Error && error.name === 'AbortError') return error
      if (response?.status === 401 && !this.unauthorizedNotified) {
        this.unauthorizedNotified = true
        this.onUnauthorized?.()
      }
      return new ClientError(error, response?.status, error instanceof Error ? error : undefined)
    })
  }

  resetUnauthorized() {
    this.unauthorizedNotified = false
  }

  uploadOptions(options: UploadOptions = {}) {
    return { signal: options.signal, fetch: uploadFetch(options, this.options.createXhr) }
  }
}
