import { FileUploader } from "@/components/FileUploader/FileUploader"
import { StepWiseUpload, UploadStore } from "@/stores/Upload"
import { useWorkflowStore } from "@/stores/Workflow"
import { AbstractStep } from "@/stores/WorkflowDefinition"
import { observer } from "mobx-react-lite"
import { useState } from "react"


export interface ActiveStepProps {
    step: AbstractStep
}

export const ActiveStep = observer(({step}: ActiveStepProps) => {
    const [uploads] = useState(new UploadStore())
    const workflows = useWorkflowStore()

    const {workflow} = step

    return <>
        <div className="w-full h-96">
            <FileUploader uploader={uploads}
                onDrop={async (e) => {
                    console.log(e)
                    for (const item of e.items) {
                        if (item.kind === 'directory') {
                            for await (const entry of item.getEntries()) {
                                console.log(entry)
                            }
                        } else if (item.kind === 'file') {
                            console.log("Drop", item)
                            await uploads.upload(new StepWiseUpload(await item.getFile()!, async ({file, fileInfo, onProgress}) => {
                                const resp = await workflows.createStepAttachment(
                                    step,
                                    file,
                                    {onDownloadProgress: (evt) => {
                                        console.log("Progress", evt)
                                        onProgress(evt)
                                    }}
                                )
                            }))
                        }
                    }}
                }
            />
        </div>
    </>
})