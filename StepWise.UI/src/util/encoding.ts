export const blobToBase64 = (blob: Blob): Promise<string | ArrayBuffer | null> => {
    const reader = new FileReader()
    reader.readAsDataURL(blob)
    return new Promise( (res, rej) => {
        reader.onloadend = () => res(reader.result)
        reader.onerror = (ev) => rej(ev)
    })
}