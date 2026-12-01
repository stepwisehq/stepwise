import { expect, it } from 'vitest'
import { StepWiseUpload, UploadStatus } from './Upload'

it('keeps a cancelled upload Aborted when its rejected request completes', async () => {
    const upload = new StepWiseUpload(new File(['bytes'], 'attachment.txt'), ({ abortSignal }) => new Promise((_, reject) => {
        abortSignal.addEventListener('abort', () => reject(abortSignal.reason), { once: true })
    }))
    const executing = upload.execute()
    const failure = expect(executing).rejects.toMatchObject({ name: 'AbortError' })
    upload.abort()
    await failure
    expect(upload.status).toBe(UploadStatus.Aborted)
})

it('keeps successful data and per-file byte progress', async () => {
    const upload = new StepWiseUpload(new File(['bytes'], 'attachment.txt'), async ({ onProgress }) => {
        onProgress({ loadedBytes: 3 })
        return { id: 'attachment' }
    })
    expect(await upload.execute()).toEqual({ id: 'attachment' })
    expect(upload.status).toBe(UploadStatus.Succeeded)
    expect(upload.progressBytes).toBe(3)
    expect(upload.progress).toBe(3 / 5)
})
