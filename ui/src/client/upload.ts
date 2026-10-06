export interface TransferProgressEvent {
  loadedBytes: number
}

export interface UploadOptions {
  signal?: AbortSignal
  onUploadProgress?: (event: TransferProgressEvent) => void
}

export function uploadFetch(
  { onUploadProgress }: UploadOptions = {},
  createXhr: () => XMLHttpRequest = () => new XMLHttpRequest(),
): typeof fetch {
  return async (input) => {
    const request = input as Request
    request.signal.throwIfAborted()
    const body = await request.blob()
    request.signal.throwIfAborted()
    return new Promise<Response>((resolve, reject) => {
      const xhr = createXhr()
      const abort = () => xhr.abort()
      const finish = (complete: () => void) => {
        request.signal.removeEventListener('abort', abort)
        complete()
      }
      xhr.open(request.method, request.url)
      xhr.withCredentials = request.credentials === 'include'
      request.headers.forEach((value, name) => xhr.setRequestHeader(name, value))
      xhr.upload.onprogress = event => onUploadProgress?.({ loadedBytes: event.loaded })
      xhr.onload = () => finish(() => {
        const headers = new Headers()
        for (const line of xhr.getAllResponseHeaders().trim().split(/[\r\n]+/)) {
          const separator = line.indexOf(':')
          if (separator > 0) headers.append(line.slice(0, separator), line.slice(separator + 1).trim())
        }
        resolve(new Response([204, 205, 304].includes(xhr.status) ? null : xhr.responseText, {
          status: xhr.status, statusText: xhr.statusText, headers,
        }))
      })
      xhr.onerror = () => finish(() => reject(new TypeError('Network request failed')))
      xhr.onabort = () => finish(() => reject(request.signal.reason ?? new DOMException('Upload aborted', 'AbortError')))
      request.signal.addEventListener('abort', abort, { once: true })
      if (request.signal.aborted) {
        finish(() => reject(request.signal.reason))
        return
      }
      xhr.send(body)
    })
  }
}
