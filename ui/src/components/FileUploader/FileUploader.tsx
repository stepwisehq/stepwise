import { observer } from "mobx-react-lite"
import { useEffect, useRef } from "react"
import { DropOptions, useDrop } from "react-aria"
import { Icon } from "../Icon"
import { IconFileCheck, IconFileUpload, IconFileX, IconX } from "@tabler/icons-react"
import { SwButton } from "../Button/Button"
import { IUpload, UploadStatus, UploadStore, createMockUpload } from "@/stores/Upload"
import clsx from "clsx"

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
    uploader: UploadStore
}

export const FileUploader = observer(({uploader, ...otherProps}: FileUploaderProps) => {
    let ref = useRef<HTMLDivElement>(null)

    useEffect(() => {
        ref.current!.addEventListener("paste", (ev) => {
            navigator.clipboard.read().then(async (items) => {
                console.log("Paste navigator items", items)
            })
            console.log("Paste", ev)
        })
    }, [])

    const {dropProps, isDropTarget} = useDrop({
        ref,
        ...otherProps,
        // async onDrop(e) {
        //     console.log(e)
        //     for (const item of e.items) {
        //         if (item.kind === 'directory') {
        //             for await (const entry of item.getEntries()) {
        //                 console.log(entry)
        //             }
        //         } else if (item.kind === 'file') {
        //             uploader.upload(createMockUpload(await item.getFile()!))
        //         }
        //     }
        // }
    })

    return (
        <div ref={ref}
            className={clsx(
                isDropTarget ? "border-blue-500" : "border-slate-600",
                "p-2 flex w-full min-h-[100px] border-dashed border-slate-800 rounded border-2 overflow-hidden flex-wrap gap-2")}
            {...dropProps}
        >
            {uploader.uploads.map(u =>
                <UploadEntry key={u.key} upload={u}/>
            )}
        </div>
    )
})

