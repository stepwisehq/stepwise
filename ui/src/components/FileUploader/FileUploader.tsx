import { observer } from "mobx-react-lite"
import { useEffect, useRef, useState } from "react"
import { DropOptions, mergeProps, useDrop, useFocus, useHover } from "react-aria"
import { Icon } from "../Icon"
import { IconFileCheck, IconFileUpload, IconFileX, IconX } from "@tabler/icons-react"
import { SwButton } from "../Button/Button"
import { IUpload, UploadStatus, UploadStore, createMockUpload } from "@/stores/Upload"
import clsx from "clsx"


export enum MediaType {
    Image = "image/*",
    Png = "image/png",
    Jpeg = "image/jpeg",
    Gif = "image/gif",
    Webp = "image/webp",
    Svg = "image/svg+xml",
    Video = "video/*",
    Mp4 = "video/mp4",
    Webm = "video/webm",
    Audio = "audio/*",
    Mp3 = "audio/mpeg",
    Ogg = "audio/ogg",
    Text = "text/*",
    Plain = "text/plain",
    Html = "text/html",
    Markdown = "text/markdown",
    Pdf = "application/pdf",
    Json = "application/json",
    Zip = "application/zip",
    Tar = "application/x-tar",
    Gzip = "application/gzip",
}

export const ImageTypes = [MediaType.Png, MediaType.Jpeg, MediaType.Gif, MediaType.Webp, MediaType.Svg]

const UploadEntry = observer(({upload}: {upload: IUpload<any>}) => {
    const {status, fileInfo: {name}} = upload
    console.log("Status", status)
    let icon
    const isAbortable = [UploadStatus.Created, UploadStatus.Uploading].includes(status)
    if ([UploadStatus.Aborted, UploadStatus.Failed].includes(status)) icon = IconFileX
    else if (status == UploadStatus.Succeeded) icon = IconFileCheck
    else icon = IconFileUpload

    console.log

    return (
    <div className="flex flex-col items-center min-w-[90px] shink grow basis-[min-content] text-sm relative">
        {isAbortable && <div className="absolute top-0 right-0">
            <SwButton isQuiet onPress={upload.abort.bind(upload)}><Icon icon={IconX}/></SwButton>
        </div>}
        <Icon icon={icon} size={64} stroke={1}/>
        <div>{Math.floor(upload.progress * 100)}%</div>
        <div className="break-words w-full text-center">{name}</div>
    </div>)
})

export interface FileUploaderProps extends Omit<DropOptions, 'ref'> {
    uploader: UploadStore,
    mediaTypes?: MediaType[]
}

export const FileUploader = observer(({uploader, mediaTypes = [], ...otherProps}: FileUploaderProps) => {
    let ref = useRef<HTMLDivElement>(null)
    const [rejected, setRejected] = useState(false)
    const [dragOver, setDragOver] = useState(false)
    const [hasFocus, setHasFocus] = useState(false)
    const {focusProps} = useFocus({
        onFocusChange: (focused) => setHasFocus(focused)
    })

    useEffect(() => {
        ref.current!.addEventListener("paste", (ev) => {
            navigator.clipboard.read().then(async (items) => {
                for (const item of items) {

                }
            })
            console.log("Paste", ev)
        })
    }, [])

    const {dropProps, isDropTarget} = useDrop({
        ref,
        getDropOperation: (types) => {
            if (mediaTypes.some(t => types.has(t))) {
                setRejected(false); return 'copy'
            } else {
                setRejected(true); return 'cancel'
            }
        },
        ...otherProps,
    })

    const customDragProps = {
        onDragOver: () => setDragOver(true),
        onDragLeave: () => setDragOver(false)
    }

    const props = mergeProps(customDragProps, dropProps, focusProps)

    return (
        <div
            ref={ref}
            tabIndex={0}
            className={clsx(
                "p-2 flex w-full min-h-[100px] border-dashed rounded border-2 overflow-hidden flex-wrap gap-2 outline-none",
                rejected && dragOver ? "border-red-500" :
                isDropTarget ? "border-blue-500" :
                hasFocus ? "border-orange-500" : "border-slate-800",
            )}
            {...props}

        >
            {uploader.uploads.map(u =>
                <UploadEntry key={u.key} upload={u}/>
            )}
        </div>
    )
})

