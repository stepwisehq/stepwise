import { observer } from "mobx-react-lite"
import { useRef } from "react"
import { useDrop } from "react-aria"
import { Icon } from "../Icon"
import { IconFileCheck, IconFileUpload, IconFileX, IconX } from "@tabler/icons-react"
import { AriaButton } from "../AriaButton/AriaButton"
import { IUpload, UploadStatus, UploadStore, createMockUpload } from "@/stores/Upload"

const UploadEntry = observer(({upload}: {upload: IUpload<any>}) => {
    const {status, fileInfo: {name}} = upload
    let icon
    if (status == UploadStatus.Aborted) icon = IconFileX
    else if (status == UploadStatus.Succeeded) icon = IconFileCheck
    else icon = IconFileUpload

    return (
    <div className="flex flex-col items-center w-28 text-sm relative pt-2">
        <div className="absolute top-0 right-0"><AriaButton isQuiet onPress={upload.abort.bind(upload)}><Icon icon={IconX}/></AriaButton></div>
        <Icon icon={icon} size={64} stroke={1}/>
        <div>{Math.floor(upload.progress * 100)}%</div>
        <div className="break-words w-full text-center">{name}</div>
    </div>)
})

export interface FileUploaderProps {
    uploader: UploadStore
}

export const FileUploader = observer(({uploader}: FileUploaderProps) => {
    let ref = useRef(null)
    const {dropProps} = useDrop({
        ref,
        async onDrop(e) {
            console.log(e)
            for (const item of e.items) {
                if (item.kind === 'directory') {
                    for await (const entry of item.getEntries()) {
                        console.log(entry)
                    }
                } else if (item.kind === 'file') {
                    uploader.upload(createMockUpload(await item.getFile()!))
                }
            }
        }})

    return (
        <div ref={ref} className="flex w-96 h-96 bg-green-500" {...dropProps}>
            {uploader.uploads.map(u =>
                <UploadEntry key={u.key} upload={u}/>
            )}
        </div>
    )
})

